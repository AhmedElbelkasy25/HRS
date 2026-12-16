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
    public class GroupsController(IGroupService groupService) : Controller
    {
        private const int PageSize = 10;

        [Permission(Pages.Groups, PageAction.View)]
        public async Task<IActionResult> Index(int page = 1)
        {
            var result = await groupService.GetGroupsAsync();

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var groups = result.Groups ?? [];
            var pager = PagerVm.Create(page, PageSize, groups.Count, nameof(Index), "Groups", "مجموعة");

            ViewData["Pager"] = pager;

            return View(groups.Skip((pager.Page - 1) * PageSize).Take(PageSize).ToList());
        }

        [Permission(Pages.Groups, PageAction.Add)]
        public async Task<IActionResult> Create()
        {
            var result = await groupService.GetGroupFormAsync(null);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Groups, PageAction.Add)]
        public async Task<IActionResult> Create(GroupFormVm model)
        {
            if (!ModelState.IsValid)
            {
                return View("Form", model);
            }

            var result = await groupService.SaveAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [Permission(Pages.Groups, PageAction.Edit)]
        public async Task<IActionResult> Edit(int id)
        {
            var result = await groupService.GetGroupFormAsync(id);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Groups, PageAction.Edit)]
        public async Task<IActionResult> Edit(GroupFormVm model)
        {
            if (!ModelState.IsValid)
            {
                return View("Form", model);
            }

            var result = await groupService.SaveAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Groups, PageAction.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await groupService.DeleteAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }
    }
}
