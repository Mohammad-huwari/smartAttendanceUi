using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace smartAttendanceUi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly HttpClient _api;
        private static readonly JsonSerializerOptions JsonOpt = new() { PropertyNameCaseInsensitive = true };

        public DashboardController(IHttpClientFactory factory)
        {
            _api = factory.CreateClient("BackendApi");
        }

        // DTOs (توقعات بسيطة مبنية على صفحاتك الحالية)
        public record StudentDto(int StudentID, string? UniversityID, string? FullName, string? Email, string? FaceID, bool? IsActive);
        public record ClassDto(int ClassID, string? CourseCode, int InstructorID, DateTime ClassTime, string? Room, string? MoodleCourseID, string? MoodleInstanceID);
        public record EnrollmentDto(int EnrollmentID, int ClassID, int StudentID);

        public class DashboardVm
        {
            public int StudentsCount { get; set; }
            public int ActiveStudentsCount { get; set; }
            public int InstructorsCount { get; set; }
            public int ClassesCount { get; set; }
            public int EnrollmentsCount { get; set; }

            public List<DayCount> ClassesByDay { get; set; } = new();
            public List<PieSlice> EnrollmentsByClass { get; set; } = new();

            public record DayCount(string Day, int Count);
            public record PieSlice(string Label, int Count);
        }

        public async Task<IActionResult> Index()
        {
            // ملاحظـة: الميثود GetEither<T> تتعامل مع JSON مغلف أو غير مغلف
            var students = await GetEither<List<StudentDto>>("/api/Students");
            var instructors = await GetEither<List<object>>("/api/Instructors");
            var classes = await GetEither<List<ClassDto>>("/api/Classes");
            var enrollments = await GetEither<List<EnrollmentDto>>("/api/ClassEnrollments");

            var vm = new DashboardVm
            {
                StudentsCount = students?.Count ?? 0,
                ActiveStudentsCount = students?.Count(s => s.IsActive == true) ?? 0,
                InstructorsCount = instructors?.Count ?? 0,
                ClassesCount = classes?.Count ?? 0,
                EnrollmentsCount = enrollments?.Count ?? 0,
            };

            // Line chart: عدد الحصص باليوم (من 7 أيام ماضية إلى 7 قادمة)
            if (classes is not null)
            {
                var from = DateTime.Today.AddDays(-6);
                var to = DateTime.Today.AddDays(7);

                var byDay = classes
                    .Where(c => c.ClassTime.Date >= from && c.ClassTime.Date <= to)
                    .GroupBy(c => c.ClassTime.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => new DashboardVm.DayCount(g.Key.ToString("MMM dd"), g.Count()))
                    .ToList();

                // تأكد من وجود أيام حتى لو 0 (تحسين شكل الخط)
                var allDays = Enumerable.Range(0, (to - from).Days + 1)
                                        .Select(i => from.AddDays(i).Date);
                var byDayFilled = allDays
                    .GroupJoin(byDay, d => d.ToString("MMM dd"), x => x.Day, (d, grp) =>
                        grp.FirstOrDefault() ?? new DashboardVm.DayCount(d.ToString("MMM dd"), 0))
                    .ToList();

                vm.ClassesByDay = byDayFilled;
            }

            // Doughnut chart: توزيع التسجيلات على الكلاسات (Top 5 + Others)
            if (enrollments is not null && classes is not null)
            {
                var top = enrollments
                    .GroupBy(e => e.ClassID)
                    .OrderByDescending(g => g.Count())
                    .Take(5)
                    .Select(g =>
                    {
                        var cls = classes.FirstOrDefault(c => c.ClassID == g.Key);
                        var label = cls?.CourseCode ?? $"Class {g.Key}";
                        return new DashboardVm.PieSlice(label, g.Count());
                    })
                    .ToList();

                var others = enrollments.Count - top.Sum(s => s.Count);
                if (others > 0) top.Add(new DashboardVm.PieSlice("Others", others));

                vm.EnrollmentsByClass = top;
            }

            return View(vm);
        }

        // يقرأ JSON مغلف { data: ... } أو غير مغلف
        private async Task<T?> GetEither<T>(string url)
        {
            using var res = await _api.GetAsync(url);
            res.EnsureSuccessStatusCode();
            var json = await res.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("data", out var dataEl))
            {
                return JsonSerializer.Deserialize<T>(dataEl.GetRawText(), JsonOpt);
            }

            return JsonSerializer.Deserialize<T>(json, JsonOpt);
        }
    }
}
