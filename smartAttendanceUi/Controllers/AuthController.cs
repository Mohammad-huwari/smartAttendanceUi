using Microsoft.AspNetCore.Mvc;
using smartAttendanceUi.Models;
using System.Text;
using System.Text.Json;

namespace smartAttendanceUi.Controllers
{
    public class AuthController : Controller
    {
        private readonly IHttpClientFactory _factory;
        private readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

        public AuthController(IHttpClientFactory factory)
        {
            _factory = factory;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginVm());
        }

        [ValidateAntiForgeryToken]
        [HttpPost]
        public async Task<IActionResult> Login(LoginVm vm)
        {
            if (string.IsNullOrWhiteSpace(vm.Username) || string.IsNullOrWhiteSpace(vm.Password))
            {
                vm.Error = "please enter your email and password.";
                return View(vm);
            }

            var client = _factory.CreateClient("BackendApi");

           
            var loginPath = "api/Auth/login";

            var payload = new
            {
                username = vm.Username,
                password = vm.Password
            };

            using var req = new HttpRequestMessage(HttpMethod.Post, loginPath)
            {
                Content = new StringContent(JsonSerializer.Serialize(payload, _json), Encoding.UTF8, "application/json")
            };

            using var resp = await client.SendAsync(req);
            if (!resp.IsSuccessStatusCode)
            {
                vm.Error = "incorrect email or password.";
                return View(vm);
            }

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

           
            string? role = null;
            string? token = null;

            var root = doc.RootElement;

            string? TryGetString(JsonElement obj, string name)
                => obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

            // token
            token = TryGetString(root, "token")
                 ?? (root.TryGetProperty("data", out var dataEl) ? TryGetString(dataEl, "token") : null);



            // بعد استخراج token والـ role من الـ JSON

            if (string.IsNullOrWhiteSpace(token))
            {
                vm.Error = "لم نستلم token صالح من الـ API.";
                return View(vm);
            }

            // نحفظ التوكن كـ Cookie عشان صفحات الواجهة (Student.cshtml) تقدر تضيف Authorization تلقائياً
            Response.Cookies.Append("AccessToken", token!, new CookieOptions
            {
                HttpOnly = true,
                Secure = Request.IsHttps,   // إذا شغال HTTP محلياً وخلال التطوير خليه false (أو اتركه هيك يتصرف تلقائي)
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddHours(8),
                 
            });




            // role
            role = TryGetString(root, "role");
            if (role is null && root.TryGetProperty("data", out var data2))
                role = TryGetString(data2, "role");

            if (role is null && root.TryGetProperty("user", out var userEl))
                role = TryGetString(userEl, "role");

            if (role is null && root.TryGetProperty("roles", out var rolesEl) && rolesEl.ValueKind == JsonValueKind.Array && rolesEl.GetArrayLength() > 0)
                role = rolesEl[0].GetString();

            role = role?.Trim().ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(role))
            {
                vm.Error = "لم نتمكن من تحديد دور المستخدم من استجابة الـ API.";
                return View(vm);
            }



            return role switch
            {
                "student" => RedirectToAction("Student", "Dashboard"),
                "instructor" => RedirectToAction("Instructor", "Dashboard"),
                "admin" => RedirectToAction("Index", "Dashboard", new { area = "Admin" }),
                _ => RedirectToAction("Unknown", "Dashboard")
            };

        }
    }
}
