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
    public class EmployeesController(
        IEmployeeService employeeService,
        IPermissionService permissionService) : Controller
    {
        private const int PageSize = 10;

        [Permission(Pages.Employees, PageAction.View)]
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            var result = await employeeService.GetEmployeesAsync(search);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            var employees = result.Employees ?? [];
            var pager = PagerVm.Create(page, PageSize, employees.Count, nameof(Index), "Employees", "موظف");

            ViewData["Search"] = search;
            ViewData["Pager"] = pager;

            return View(employees.Skip((pager.Page - 1) * PageSize).Take(PageSize).ToList());
        }

        /// <summary>
        /// Feeds the searchable employee picker. It checks the page permissions itself,
        /// because a user who can open the attendance or salary screens still needs the names
        /// without having access to the employees screen.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Lookup(string? term)
        {
            var userName = User.Identity?.Name;

            var allowed =
                await permissionService.CanAsync(userName, Pages.Employees, PageAction.View) ||
                await permissionService.CanAsync(userName, Pages.Attendance, PageAction.View) ||
                await permissionService.CanAsync(userName, Pages.Salaries, PageAction.View);

            if (!allowed)
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            var result = await employeeService.GetEmployeesAsync(term);

            var options = (result.Employees ?? [])
                .Take(20)
                .Select(employee => new { id = employee.Id, text = employee.FullName });

            return Json(options);
        }

        [Permission(Pages.Employees, PageAction.Add)]
        public async Task<IActionResult> Create()
        {
            var result = await employeeService.GetEmployeeFormAsync(null);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Employees, PageAction.Add)]
        public async Task<IActionResult> Create(EmployeeFormVm model)
        {
            if (!ModelState.IsValid)
            {
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            var result = await employeeService.CreateEmployeeAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [Permission(Pages.Employees, PageAction.Edit)]
        public async Task<IActionResult> Edit(string id)
        {
            var result = await employeeService.GetEmployeeFormAsync(id);

            if (!result.Success || result.Form is null)
            {
                TempData["Error"] = result.Message;
                return RedirectToAction(nameof(Index));
            }

            return View("Form", result.Form);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Employees, PageAction.Edit)]
        public async Task<IActionResult> Edit(EmployeeFormVm model)
        {
            if (!ModelState.IsValid)
            {
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            var result = await employeeService.UpdateEmployeeAsync(model);

            if (!result.Success)
            {
                ModelState.AddModelError(string.Empty, result.Message);
                await FillDepartmentsAsync(model);
                return View("Form", model);
            }

            TempData["Success"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Permission(Pages.Employees, PageAction.Delete)]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await employeeService.DeleteEmployeeAsync(id);
            TempData[result.Success ? "Success" : "Error"] = result.Message;

            return RedirectToAction(nameof(Index));
        }

        private async Task FillDepartmentsAsync(EmployeeFormVm model)
        {
            var form = await employeeService.GetEmployeeFormAsync(null);
            model.Departments = form.Form?.Departments ?? [];
        }
    }
}
