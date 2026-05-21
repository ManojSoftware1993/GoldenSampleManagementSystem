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

        public async Task<IActionResult> Index(int month = 0, int week = 0)
        {
            int currentYear = DateTime.Now.Year;

            var samples = await _service.GetAllSamplesAsync();

            var filteredSamples = samples
                .Where(x => x.CreatedAt.Year == currentYear)
                .ToList();

            if (month > 0)
            {
                filteredSamples = filteredSamples
                    .Where(x => x.CreatedAt.Month == month)
                    .ToList();
            }

            if (month > 0 && week > 0)
            {
                var firstDayOfMonth = new DateTime(currentYear, month, 1);
                var weekStart = firstDayOfMonth.AddDays((week - 1) * 7);
                var weekEnd = weekStart.AddDays(6);

                filteredSamples = filteredSamples
                    .Where(x => x.CreatedAt.Date >= weekStart.Date &&
                                x.CreatedAt.Date <= weekEnd.Date)
                    .ToList();
            }

            ViewBag.SelectedMonth = month;
            ViewBag.SelectedWeek = week;

            return View(filteredSamples.OrderByDescending(x => x.CreatedAt).ToList());
        }
    }
}