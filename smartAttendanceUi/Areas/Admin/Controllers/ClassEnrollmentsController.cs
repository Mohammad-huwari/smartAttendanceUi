using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace smartAttendanceUi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class ClassEnrollmentsController : Controller
    {
        private readonly IHttpClientFactory _factory;
        private static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);
        private const string BasePath = "api/ClassEnrollments"; // حسب الـ Postman

        public ClassEnrollmentsController(IHttpClientFactory factory) => _factory = factory;

        private HttpClient CreateClient()
        {
            var client = _factory.CreateClient("BackendApi");
            // Fallback: لو ما في Handler يضيف البيرر تلقائيًا
            if (!client.DefaultRequestHeaders.Contains("Authorization") &&
                Request.Cookies.TryGetValue("AccessToken", out var token) &&
                !string.IsNullOrWhiteSpace(token))
            {
                client.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            }
            return client;
        }

        // ===== Shapes matching your backend =====
        public class ApiListResponse<T>
        {
            public string? Message { get; set; }
            public T? Data { get; set; }
        }
        public class ApiResponse<T>
        {
            public string? Message { get; set; }
            public T? Data { get; set; }
        }

        public class EnrollmentVm
        {
            public int EnrollmentID { get; set; }
            public int ClassID { get; set; }
            public int StudentID { get; set; }
            public string? RowVersion { get; set; }
        }

        // فقط بهذول للإرسال كما طلبت
        public class CreateEnrollmentDto
        {
            public int ClassID { get; set; }
            public int StudentID { get; set; }
        }
        public class UpdateEnrollmentDto
        {
            public int ClassID { get; set; }
            public int StudentID { get; set; }
        }

        public class ErrorShape { public string? Message { get; set; } }

        // ===== Index (list) =====
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var http = CreateClient();
            try
            {
                var res = await http.GetFromJsonAsync<ApiListResponse<List<EnrollmentVm>>>(BasePath, _json, ct);
                var list = res?.Data ?? new List<EnrollmentVm>();
                return View(list);
            }
            catch (Exception ex)
            {
                TempData["err"] = $"Failed to load enrollments. Details: {ex.Message}";
                return View(new List<EnrollmentVm>());
            }
        }

        // ===== Create (GET) =====
        [HttpGet]
        public IActionResult Create()
        {
            // نموذج بسيط مبدئي
            return View(new EnrollmentVm());
        }

        // ===== Create (POST) =====
        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Create(EnrollmentVm model, CancellationToken ct)
        {
            if (model.ClassID <= 0)
                ModelState.AddModelError(nameof(model.ClassID), "Valid class id is required.");
            if (model.StudentID <= 0)
                ModelState.AddModelError(nameof(model.StudentID), "Valid student id is required.");
            if (!ModelState.IsValid) return View(model);

            var http = CreateClient();
            var dto = new CreateEnrollmentDto { ClassID = model.ClassID, StudentID = model.StudentID };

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

            TempData["ok"] = "Enrollment created successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ===== Edit (GET) =====
        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken ct)
        {
            var http = CreateClient();
            var resp = await http.GetAsync($"{BasePath}/{id}", ct);

            // لو السيرفر فعلاً رجّع 404، ارجع للقائمة برسالة أو اعرض NotFound
            if (!resp.IsSuccessStatusCode)
            {
                TempData["err"] = $"GET {BasePath}/{id} → {(int)resp.StatusCode} {resp.ReasonPhrase}";
                return RedirectToAction(nameof(Index));
                // أو: return NotFound();
            }

            using var s = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(s, cancellationToken: ct);
            var root = doc.RootElement;

            // ==== دوال محليّة داخل نفس الأكشن (ليست Helpers عامة) ====
            bool HasEnrollmentIdProp(JsonElement obj)
            {
                if (obj.ValueKind != JsonValueKind.Object) return false;
                foreach (var p in obj.EnumerateObject())
                    if (string.Equals(p.Name, "enrollmentID", StringComparison.OrdinalIgnoreCase))
                        return true;
                return false;
            }

            EnrollmentVm? TryDeserialize(JsonElement obj)
            {
                try { return obj.Deserialize<EnrollmentVm>(_json); } catch { return null; }
            }

            EnrollmentVm? Find(JsonElement el)
            {
                if (el.ValueKind == JsonValueKind.Object)
                {
                    // لو الكائن نفسه هو الـ enrollment
                    if (HasEnrollmentIdProp(el)) return TryDeserialize(el);

                    // لو فيه data أو أي كائنات داخلية
                    foreach (var p in el.EnumerateObject())
                    {
                        var found = Find(p.Value);
                        if (found is not null) return found;
                    }
                }
                else if (el.ValueKind == JsonValueKind.Array)
                {
                    foreach (var itemEl in el.EnumerateArray())
                    {
                        var found = Find(itemEl);
                        if (found is not null) return found;
                    }
                }
                return null;
            }
            // =========================================================

            var item = Find(root);

            if (item is null || item.EnrollmentID == 0)
            {
                // بدل ما نرمي NotFound ونحيّر المستخدم، رجّع للقائمة برسالة واضحة
                TempData["err"] = "Could not parse enrollment from API response.";
                return RedirectToAction(nameof(Index));
                // أو: return NotFound();
            }

            return View(item);
        }


        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Edit(int id, EnrollmentVm model, CancellationToken ct)
        {
            // Fallback: في حال لم يصل id من الراوت، خذه من الموديل / فورم
            if (id == 0) id = model.EnrollmentID;

            if (id != model.EnrollmentID)
                ModelState.AddModelError(string.Empty, "Route id does not match model id.");

            if (model.ClassID <= 0)
                ModelState.AddModelError(nameof(model.ClassID), "Valid class id is required.");
            if (model.StudentID <= 0)
                ModelState.AddModelError(nameof(model.StudentID), "Valid student id is required.");

            if (!ModelState.IsValid) return View(model);

            var http = CreateClient();

            // نرسل فقط ClassID و StudentID (حسب طلبك)
            var dto = new UpdateEnrollmentDto { ClassID = model.ClassID, StudentID = model.StudentID };

            var resp = await http.PutAsJsonAsync($"{BasePath}/{id}", dto, _json, ct);

            if (!resp.IsSuccessStatusCode)
            {
                if ((int)resp.StatusCode == 409)
                {
                    ModelState.AddModelError(string.Empty, "Concurrency conflict. The enrollment was modified by another user. Please refresh and try again.");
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

            TempData["ok"] = $"Enrollment {id} updated successfully.";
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
                TempData["err"] = $"Failed to delete enrollment {id}.";
            else
                TempData["ok"] = $"Enrollment {id} deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
