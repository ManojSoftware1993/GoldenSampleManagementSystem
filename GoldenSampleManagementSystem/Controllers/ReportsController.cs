using GoldenSampleManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace GoldenSampleManagementSystem.Controllers
{
    public class ReportsController : Controller
    {
        private readonly GoldenSampleService _service;

        public ReportsController(GoldenSampleService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            var samples = await _service.GetAllSamplesAsync();
            return View(samples);
        }
    }
}