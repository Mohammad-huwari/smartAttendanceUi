using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace smartAttendanceUi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ClassesController : Controller
    {
        private readonly IHttpClientFactory _factory;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
        private const string BasePath = "api/Classes"; // حسب الـ Postman

        public ClassesController(IHttpClientFactory factory) => _factory = factory;

        private HttpClient CreateClient()
        {
            var client = _factory.CreateClient("BackendApi");
            // Fallback: لو ما عندك Handler يضيف الـ Bearer تلقائيًا
            if (!client.DefaultRequestHeaders.Contains("Authorization") &&
                Request.Cookies.TryGetValue("AccessToken", out var token) &&
                !string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            return client;
        }

        // ===== ViewModels =====
        public class ClassVm
        {
            public int ClassID { get; set; }
            public string? CourseCode { get; set; }
            public int InstructorID { get; set; }
            public DateTime ClassTime { get; set; }
            public string? Room { get; set; }
            public string? MoodleCourseID { get; set; }
            public string? MoodleInstanceID { get; set; }
            public string? RowVersion { get; set; }
        }

        // DTO للإنشاء فقط (بدون ClassID/RowVersion)
        public class CreateClassDto
        {
            public string? CourseCode { get; set; }
            public int InstructorID { get; set; }
            public DateTime ClassTime { get; set; }
            public string? Room { get; set; }
            public string? MoodleCourseID { get; set; }
            public string? MoodleInstanceID { get; set; }
        }

        public class ErrorShape { public string? Message { get; set; } }
        public class ApiResponse<T> { public string? Message { get; set; } public T? Data { get; set; } }

        // ===== List =====
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var http = CreateClient();
            try
            {
                var list = await http.GetFromJsonAsync<List<ClassVm>>(BasePath, _json, ct) ?? new();
                return View(list);
            }
            catch (Exception ex)
            {
                TempData["err"] = $"Failed to load classes. Details: {ex.Message}";
                return View(new List<ClassVm>());
            }
        }

        // ===== Create (GET) =====
        [HttpGet]
        public IActionResult Create()
        {
            // قيم افتراضية بسيطة
            var now = DateTime.Now;
            var model = new ClassVm
            {
                ClassTime = new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0)
            };
            return View(model);
        }

        // ===== Create (POST) =====
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Create(ClassVm model, CancellationToken ct)
        {
            // تحقق بسيط
            if (string.IsNullOrWhiteSpace(model.CourseCode))
                ModelState.AddModelError(nameof(model.CourseCode), "Course code is required.");
            if (model.InstructorID <= 0)
                ModelState.AddModelError(nameof(model.InstructorID), "Valid instructor id is required.");
            if (!ModelState.IsValid) return View(model);

            var http = CreateClient();

            // نحضّر DTO للإرسال (بدون ClassID/RowVersion)
            var dto = new CreateClassDto
            {
                CourseCode = model.CourseCode?.Trim(),
                InstructorID = model.InstructorID,
                ClassTime = model.ClassTime,
                Room = model.Room?.Trim(),
                MoodleCourseID = model.MoodleCourseID?.Trim(),
                MoodleInstanceID = model.MoodleInstanceID?.Trim()
            };

            var resp = await http.PostAsJsonAsync(BasePath, dto, _json, ct);

            if (!resp.IsSuccessStatusCode)
            {
                string msg = "Create failed.";
                try
                {
                    var err = await resp.Content.ReadFromJsonAsync<ErrorShape>(_json, ct);
                    if (!string.IsNullOrWhiteSpace(err?.Message)) msg = err!.Message;
                }
                catch { /* ignore */ }

                ModelState.AddModelError(string.Empty, msg);
                return View(model);
            }

            TempData["ok"] = "Class created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Edit (GET) =====
        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var http = CreateClient();
            var item = await http.GetFromJsonAsync<ClassVm>($"{BasePath}/{id}", _json, ct);
            if (item is null)
            {
                var wrap = await http.GetFromJsonAsync<ApiResponse<ClassVm>>($"{BasePath}/{id}", _json, ct);
                item = wrap?.Data;
            }
            return item is null ? NotFound() : View(item);
        }

        // ===== Edit (POST) =====
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, ClassVm model, CancellationToken ct)
        {
            if (id != model.ClassID)
                ModelState.AddModelError(string.Empty, "Route id does not match model id.");
            if (!ModelState.IsValid) return View(model);

            var http = CreateClient();
            var resp = await http.PutAsJsonAsync($"{BasePath}/{id}", model, _json, ct);

            if (!resp.IsSuccessStatusCode)
            {
                if ((int)resp.StatusCode == 409)
                {
                    ModelState.AddModelError(string.Empty, "Concurrency conflict. The class was modified by another user. Please refresh and try again.");
                }
                else
                {
                    string msg = "Update failed.";
                    try
                    {
                        var err = await resp.Content.ReadFromJsonAsync<ErrorShape>(_json, ct);
                        if (!string.IsNullOrWhiteSpace(err?.Message)) msg = err!.Message;
                    }
                    catch { /* ignore */ }
                    ModelState.AddModelError(string.Empty, msg);
                }
                return View(model);
            }

            TempData["ok"] = $"Class {id} updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Delete =====
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var http = CreateClient();
            var resp = await http.DeleteAsync($"{BasePath}/{id}", ct);

            if (!resp.IsSuccessStatusCode)
                TempData["err"] = $"Failed to delete class {id}.";
            else
                TempData["ok"] = $"Class {id} deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
