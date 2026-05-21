using GoldenSampleManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace GoldenSampleManagementSystem.Controllers
{
    public class TrackingReportsController : Controller
    {
        private readonly GoldenSampleService _service;

        public TrackingReportsController(GoldenSampleService service)
        {
            _service = service;
        }

        public async Task<IActionResult> Index()
        {
            var data = await _service.GetTrackingSamplesAsync();

            return View(data);
        }
    }
}