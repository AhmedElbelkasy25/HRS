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
            var result = await vacationService.GetVacationsAsync(year, page, PageSize);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var pager = PagerVm.Create(page, PageSize, result.Model.TotalCount, nameof(Index), "OfficialVacations", "إجازة");
            pager.Route["year"] = result.Model.Year.ToString();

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
        public async Task<IActionResult> Edit(int id, int? year, int page = 1)
        {
            var vacation = await vacationService.GetVacationAsync(id);

            if (!vacation.Success || vacation.Vacation is null)
            {
                TempData["Error"] = vacation.Message;
                return RedirectToAction(nameof(Index), new { year });
            }

            var result = await vacationService.GetVacationsAsync(year ?? vacation.Vacation.Date?.Year, page, PageSize);

            var pager = PagerVm.Create(page, PageSize, result.Model.TotalCount, nameof(Index), "OfficialVacations", "إجازة");
            pager.Route["year"] = result.Model.Year.ToString();
            ViewData["Pager"] = pager;

            return View("Index", new OfficialVacationListVm
            {
                Year = result.Model.Year,
                Years = result.Model.Years,
                Vacations = result.Model.Vacations,
                TotalCount = result.Model.TotalCount,
                Editing = vacation.Vacation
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
