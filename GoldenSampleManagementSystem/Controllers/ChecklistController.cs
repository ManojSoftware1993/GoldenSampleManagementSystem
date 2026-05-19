using GoldenSampleManagementSystem.Models;
using GoldenSampleManagementSystem.Services;
using Microsoft.AspNetCore.Mvc;

namespace GoldenSampleManagementSystem.Controllers
{
    public class ChecklistController : Controller
    {
        private readonly GoldenSampleService _service;

        public ChecklistController(GoldenSampleService service)
        {
            _service = service;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(GoldenSample sample)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please fill all required fields.";
                return RedirectToAction("Index");
            }

            await _service.SaveAsync(sample);

            TempData["SuccessMessage"] = "Golden sample created successfully.";
            return RedirectToAction("Index");
        }
    }
}