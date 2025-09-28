using Microsoft.AspNetCore.Mvc;

namespace smartAttendanceUi.Controllers
{
    public class DashboardController : Controller
    {
        [HttpGet] public IActionResult Student() => View();
        [HttpGet] public IActionResult Instructor() => View();
        [HttpGet] public IActionResult Admin() => View();
        [HttpGet] public IActionResult Unknown() => Content("unknown role");
    }
}
