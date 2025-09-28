using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace smartAttendanceUi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class InstructorsController : Controller
    {
        private readonly IHttpClientFactory _factory;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
        private const string BasePath = "api/Instructors"; // حسب البوستمان

        public InstructorsController(IHttpClientFactory factory) => _factory = factory;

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

        // ======== Types that match your backend shape ========
        // { message: string, data: [...] }
        public class ApiListResponse<T>
        {
            public string? Message { get; set; }
            public T? Data { get; set; }
        }
        // { message: string, data: { ... } }
        public class ApiResponse<T>
        {
            public string? Message { get; set; }
            public T? Data { get; set; }
        }

        // أسماء الخصائص مطابقة للباك-إند (Serializer يحولها لـ camelCase => instructorID, fullName, email, password)
        public class InstructorVm
        {
            public int InstructorID { get; set; }
            public string? FullName { get; set; }
            public string? Email { get; set; }

            // مهم: لا نكتب null في الـ JSON (حتى ما نعدّل الباسوورد بالخطأ)
            [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
            public string? Password { get; set; }
        }

        public class ErrorShape { public string? Message { get; set; } }

        // ======== List ========
        // GET: /Admin/Instructors
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var http = CreateClient();
            try
            {
                // نقرأ { message, data: [...] }
                var res = await http.GetFromJsonAsync<ApiListResponse<List<InstructorVm>>>(BasePath, _json, ct);
                var list = res?.Data ?? new List<InstructorVm>();
                return View(list);
            }
            catch (Exception ex)
            {
                TempData["err"] = $"Failed to load instructors. Details: {ex.Message}";
                return View(new List<InstructorVm>());
            }
        }

        // ======== Get One ========
        // GET: /Admin/Instructors/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var http = CreateClient();

            // توقّع شائع: { message, data: { ... } }
            var res = await http.GetFromJsonAsync<ApiResponse<InstructorVm>>($"{BasePath}/{id}", _json, ct);
            var item = res?.Data;

            // fallback بسيط لو السيرفر رجّع الكائن مباشرة
            if (item is null)
                item = await http.GetFromJsonAsync<InstructorVm>($"{BasePath}/{id}", _json, ct);

            if (item is null) return NotFound();
            return View(item);
        }

        // ======== Update ========
        // POST: /Admin/Instructors/Edit/5
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, InstructorVm model, CancellationToken ct)
        {
            if (id != model.InstructorID)
                ModelState.AddModelError(string.Empty, "Route id does not match model id.");

            if (!ModelState.IsValid) return View(model);

            // لو تركت Password فاضية، خلّيها null حتى لا تُرسل
            if (string.IsNullOrWhiteSpace(model.Password))
                model.Password = null;

            var http = CreateClient();
            var resp = await http.PutAsJsonAsync($"{BasePath}/{id}", model, _json, ct);

            if (!resp.IsSuccessStatusCode)
            {
                string msg = "Update failed.";
                try
                {
                    var err = await resp.Content.ReadFromJsonAsync<ErrorShape>(_json, ct);
                    if (!string.IsNullOrWhiteSpace(err?.Message)) msg = err!.Message;
                }
                catch { /* ignore */ }

                ModelState.AddModelError(string.Empty, msg);
                return View(model);
            }

            TempData["ok"] = $"Instructor {id} updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ======== Delete ========
        // POST: /Admin/Instructors/Delete/5
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Delete(int id, CancellationToken ct)
        {
            var http = CreateClient();
            var resp = await http.DeleteAsync($"{BasePath}/{id}", ct);

            if (!resp.IsSuccessStatusCode)
                TempData["err"] = $"Failed to delete instructor {id}.";
            else
                TempData["ok"] = $"Instructor {id} deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
