using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Authorization;
using HRS.Domain.Constants;
using HRS.Domain.Enums;
using HRS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRS.Controllers
{
    [Authorize]
    public class OfficialVacationsController(IOfficialVacationService vacationService) : Controller
    {
        private const int PageSize = 10;

        [Permission(Pages.OfficialVacations, PageAction.View)]
        public async Task<IActionResult> Index(int? year, int page = 1)
        {
            var result = await vacationService.GetVacationsAsync(year);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var vacations = result.Model.Vacations;
            var pager = PagerVm.Create(page, PageSize, vacations.Count, nameof(Index), "OfficialVacations", "إجازة");
            pager.Route["year"] = result.Model.Year.ToString();

            result.Model.Vacations = vacations.Skip((pager.Page - 1) * PageSize).Take(PageSize).ToList();
            ViewData["Pager"] = pager;

            return View(result.Model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.OfficialVacations, PageAction.Add)]
        public async Task<IActionResult> Create(OfficialVacationVm model)
        {
            var result = await vacationService.SaveAsync(model);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index), new { year = model.Date?.Year });
        }

        [Permission(Pages.OfficialVacations, PageAction.Edit)]
        public async Task<IActionResult> Edit(int id, int? year)
        {
            var result = await vacationService.GetVacationsAsync(year);
            var vacation = result.Model.Vacations.FirstOrDefault(v => v.Id == id);

            if (vacation is null)
            {
                TempData["Error"] = "الإجازة غير موجودة";
                return RedirectToAction(nameof(Index), new { year });
            }

            return View("Index", new OfficialVacationListVm
            {
                Year = result.Model.Year,
                Years = result.Model.Years,
                Vacations = result.Model.Vacations,
                Editing = vacation
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.OfficialVacations, PageAction.Edit)]
        public async Task<IActionResult> Edit(OfficialVacationVm model)
        {
            var result = await vacationService.SaveAsync(model);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index), new { year = model.Date?.Year });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.OfficialVacations, PageAction.Delete)]
        public async Task<IActionResult> Delete(int id, int? year)
        {
            var result = await vacationService.DeleteAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index), new { year });
        }
    }
}
