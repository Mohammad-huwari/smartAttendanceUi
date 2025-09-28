using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace smartAttendanceUi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class StudentsController : Controller
    {
        private readonly IHttpClientFactory _factory;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
        private const string BasePath = "api/students";

        public StudentsController(IHttpClientFactory factory)
        {
            _factory = factory;
        }

        // مساعد: إنشاء HttpClient جاهز
        private HttpClient CreateClient()
        {
            var client = _factory.CreateClient("BackendApi");

            // Fallback: لو ما عندك BackendAuthHandler، ضيف التوكن من الكوكي هان
            if (!client.DefaultRequestHeaders.Contains("Authorization"))
            {
                if (Request.Cookies.TryGetValue("AccessToken", out var token) && !string.IsNullOrWhiteSpace(token))
                {
                    client.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                }
            }
            return client;
        }

        // GET: /Admin/Students
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var http = CreateClient();
            List<StudentVm> list;
            try
            {
                list = await http.GetFromJsonAsync<List<StudentVm>>(BasePath, _json, ct) ?? new();
            }
            catch
            {
                list = new();
                TempData["err"] = "Failed to load students. Please try again.";
            }
            return View(list);
        }

        // GET: /Admin/Students/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var http = CreateClient();
            var student = await http.GetFromJsonAsync<StudentVm>($"{BasePath}/{id}", _json, ct);
            if (student is null) return NotFound();
            return View(student);
        }

        // POST: /Admin/Students/Edit/5
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, StudentVm model, CancellationToken ct)
        {
            if (id != model.StudentID)
                ModelState.AddModelError(string.Empty, "Route id does not match model id.");

            if (!ModelState.IsValid)
                return View(model);

            var http = CreateClient();
            var resp = await http.PutAsJsonAsync($"{BasePath}/{id}", model, _json, ct);

            if (!resp.IsSuccessStatusCode)
            {
                // نحاول نقرأ رسالة الخطأ (اختياري)
                string msg = "Update failed.";
                try
                {
                    var errObj = await resp.Content.ReadFromJsonAsync<ErrorShape>(_json, ct);
                    if (!string.IsNullOrWhiteSpace(errObj?.Message)) msg = errObj!.Message;
                }
                catch { /* ignore */ }

                ModelState.AddModelError(string.Empty, msg);
                return View(model);
            }

            TempData["ok"] = $"Student {id} updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Students/Delete/5
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var http = CreateClient();
            var resp = await http.DeleteAsync($"{BasePath}/{id}", ct);

            if (!resp.IsSuccessStatusCode)
            {
                TempData["err"] = $"Failed to delete student {id}.";
            }
            else
            {
                TempData["ok"] = $"Student {id} deleted successfully.";
            }
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "student")]
        [HttpGet]
        public async Task<IActionResult> GetMyAbsencesCount(int classId)
        {
            var client = _factory.CreateClient("BackendApi"); // مضاف مسبقًا في Program.cs
            var res = await client.GetAsync($"/api/Students/my/absences-count?classId={classId}");
            var body = await res.Content.ReadAsStringAsync();
            return Content(body, "application/json");
        }

        // === ViewModels ===
        public class StudentVm
        {
            public int StudentID { get; set; }
            public string? UniversityID { get; set; }
            public string? FullName { get; set; }
            public string? Email { get; set; }
            public string? FaceID { get; set; }
            public bool? IsActive { get; set; }
        }

        public class ErrorShape
        {
            public string? Message { get; set; }
        }
    }
}
