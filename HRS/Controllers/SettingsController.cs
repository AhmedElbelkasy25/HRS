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
    public class SettingsController(ISettingsService settingsService) : Controller
    {
        [Permission(Pages.Settings, PageAction.View)]
        public async Task<IActionResult> Index()
        {
            var result = await settingsService.GetSettingsAsync();

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            return View(result.Model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Settings, PageAction.Edit)]
        public async Task<IActionResult> Save(SettingsVm model)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            var result = await settingsService.SaveAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View("Index", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }
    }
}
