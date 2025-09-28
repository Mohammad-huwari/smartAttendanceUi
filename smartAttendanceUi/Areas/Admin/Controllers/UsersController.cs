using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using smartAttendanceUi.Models;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;


namespace smartAttendanceUi.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UsersController : Controller
    {
        private readonly IHttpClientFactory _http;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IHttpClientFactory http, ILogger<UsersController> logger)
        {
            _http = http;
            _logger = logger;
        }

        // GET: /Admin/Users/Register
        [HttpGet]
        public IActionResult Register()
        {
            // نعرض فورم فارغ
            return View(new RegisterUserVm());
        }

        // POST: /Admin/Users/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterUserVm vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var role = (vm.Role ?? "student").Trim().ToLowerInvariant();

            if (role == "admin")
            {
                ModelState.AddModelError(nameof(vm.Role), "إنشاء مستخدم بدور admin مُعطَّل حالياً.");
                return View(vm);
            }

            // ✅ مطابق لمنطق الباك إند:
            if (role == "student")
            {
                if (string.IsNullOrWhiteSpace(vm.UniversityId) && string.IsNullOrWhiteSpace(vm.Email))
                    ModelState.AddModelError(string.Empty, "للطالب: لازم UniversityId أو Email واحد على الأقل.");
            }
            else if (role == "instructor")
            {
                if (string.IsNullOrWhiteSpace(vm.Email) && string.IsNullOrWhiteSpace(vm.FullName))
                    ModelState.AddModelError(string.Empty, "للمدرّس: لازم Email أو FullName واحد على الأقل.");
            }


            if (!ModelState.IsValid) return View(vm);

            HttpResponseMessage res;
            string body;
            try
            {
                var client = _http.CreateClient("BackendApi");
                res = await client.PostAsJsonAsync("/api/Auth/signup", vm.ToApiPayload());
                body = await res.Content.ReadAsStringAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Signup call failed");
                ModelState.AddModelError(string.Empty, "تعذّر الاتصال بالـ API.");
                return View(vm);
            }

            if (res.IsSuccessStatusCode)
            {
                TempData["Ok"] = TryExtractMessage(body) ?? "User created successfully.";
                return RedirectToAction(nameof(Register), "Users", new { area = "Admin" }); // بدل Index → Register
            }


            // فشل — اطبع رسالة الـ API بوضوح
            var apiMessage = TryExtractMessage(body);
            if (string.IsNullOrWhiteSpace(apiMessage))
            {
                var preview = body?.Length > 500 ? body[..500] + "..." : body;
                apiMessage = $"API {(int)res.StatusCode} {res.ReasonPhrase}: {preview}";
            }
            ModelState.AddModelError(string.Empty, apiMessage);
            return View(vm);
        }

        // UsersController.cs

        [HttpGet("/logout")]
        public async Task<IActionResult> Logout()
        {
            try { await HttpContext.SignOutAsync(); } catch { }

            Response.Cookies.Delete("AccessToken");
            Response.Cookies.Delete("RefreshToken");
            Response.Cookies.Delete("jwt");
            Response.Cookies.Delete(".AspNetCore.Cookies");

            // لا تنادي HttpContext.Session.Clear() إذا ما عندك Session مفعّل
            return LocalRedirect("~/"); // يرجعك لصفحة اللوجن /
        }

        [HttpPost("/logout")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> LogoutPost() => Logout();






        // Helper: يستخرج رسالة "message" من الـ JSON إن وُجدت
        private static string? TryExtractMessage(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                if (root.TryGetProperty("message", out var msgEl) && msgEl.ValueKind == JsonValueKind.String)
                    return msgEl.GetString();

                // بعض الخدمات ترجع الرسالة داخل data.message (احتمالي)
                if (root.TryGetProperty("data", out var dataEl) &&
                    dataEl.ValueKind == JsonValueKind.Object &&
                    dataEl.TryGetProperty("message", out var msg2) &&
                    msg2.ValueKind == JsonValueKind.String)
                    return msg2.GetString();
            }
            catch { /* تجاهل أي parsing errors */ }

            return null;
        }
    }
}
