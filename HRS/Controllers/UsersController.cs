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
    public class UsersController(IAccountService accountService) : Controller
    {
        private const int PageSize = 10;

        [Permission(Pages.Users, PageAction.View)]
        public async Task<IActionResult> Index(int page = 1)
        {
            var result = await accountService.GetUsersAsync();

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var users = result.Users ?? [];
            var pager = PagerVm.Create(page, PageSize, users.Count, nameof(Index), "Users", "مستخدم");

            ViewData["Pager"] = pager;

            return View(users.Skip((pager.Page - 1) * PageSize).Take(PageSize).ToList());
        }

        [Permission(Pages.Users, PageAction.Add)]
        public async Task<IActionResult> Create()
        {
            var result = await accountService.GetUserFormAsync(string.Empty);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Users, PageAction.Add)]
        public async Task<IActionResult> Create(UserFormVm model)
        {
            if (!ModelState.IsValid)
            {
                await FillGroupsAsync(model);
                return View("Form", model);
            }

            var result = await accountService.CreateUserAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await FillGroupsAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [Permission(Pages.Users, PageAction.Edit)]
        public async Task<IActionResult> Edit(string id)
        {
            var result = await accountService.GetUserFormAsync(id);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Users, PageAction.Edit)]
        public async Task<IActionResult> Edit(UserFormVm model)
        {
            if (!ModelState.IsValid)
            {
                await FillGroupsAsync(model);
                return View("Form", model);
            }

            var result = await accountService.UpdateUserAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await FillGroupsAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Users, PageAction.Delete)]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await accountService.DeleteUserAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        private async Task FillGroupsAsync(UserFormVm model)
        {
            var form = await accountService.GetUserFormAsync(string.Empty);
            model.Groups = form.Form?.Groups ?? [];
        }
    }
}
