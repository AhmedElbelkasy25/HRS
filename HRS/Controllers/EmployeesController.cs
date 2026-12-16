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
    public class EmployeesController(IEmployeeService employeeService) : Controller
    {
        [Permission(Pages.Employees, PageAction.View)]
        public async Task<IActionResult> Index(string? search)
        {
            var result = await employeeService.GetEmployeesAsync(search);
            ViewData["Search"] = search;

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }

            return View(result.Employees);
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
