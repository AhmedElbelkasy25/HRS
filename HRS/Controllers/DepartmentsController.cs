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
    public class DepartmentsController(IDepartmentService departmentService) : Controller
    {
        private const int PageSize = 10;

        [Permission(Pages.Departments, PageAction.View)]
        public async Task<IActionResult> Index(int page = 1)
        {
            var result = await departmentService.GetDepartmentsPageAsync(page, PageSize);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var pager = PagerVm.Create(result.Departments.Page, PageSize, result.Departments.TotalCount, nameof(Index), "Departments", "قسم");

            ViewData["Pager"] = pager;

            return View(result.Departments.Items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Departments, PageAction.Add)]
        public async Task<IActionResult> Create(string name)
        {
            var result = await departmentService.CreateAsync(name);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Departments, PageAction.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await departmentService.DeleteAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }
    }
}
