using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Authorization;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRS.Controllers
{
    [Authorize]
    public class SalariesController(ISalaryService salaryService) : Controller
    {
        [Permission(Pages.Salaries, PageAction.View)]
        public async Task<IActionResult> Index(string? employeeId, int? month, int? year)
        {
            var result = await salaryService.GetReportAsync(employeeId, month, year);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            return View(result.Model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Salaries, PageAction.Add)]
        public async Task<IActionResult> Generate(int month, int year)
        {
            var result = await salaryService.GenerateAsync(month, year);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index), new { month, year });
        }

        [Permission(Pages.Salaries, PageAction.View)]
        public async Task<IActionResult> Slip(int id)
        {
            var result = await salaryService.GetSlipAsync(id);

            if (!result.Success || result.Slip is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View(result.Slip);
        }
    }
}
