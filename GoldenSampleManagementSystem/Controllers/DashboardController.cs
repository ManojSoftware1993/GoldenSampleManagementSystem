using GoldenSampleManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace GoldenSampleManagementSystem.Controllers
{
    public class DashboardController : Controller
    {
        private readonly GoldenSampleService _service;

        public DashboardController(GoldenSampleService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            var model = await _service.GetDashboardDataAsync();
            return View(model);
        }
    }
}