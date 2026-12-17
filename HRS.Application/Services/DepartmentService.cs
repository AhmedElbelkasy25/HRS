using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.Paging;
using HRS.Application.ViewModels;
using HRS.Domain.Models;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class DepartmentService(
        IUnitOfWork unitOfWork,
        ILogger<DepartmentService> logger) : IDepartmentService
    {
        public async Task<(bool Success, string Message, List<OptionVm> Departments)> GetDepartmentsAsync()
        {
            try
            {
                var departments = await unitOfWork.Departments.GetAsync(tracked: false, orderBy: d => d.OrderBy(x => x.Name));

                var result = departments.Select(d => new OptionVm { Id = d.Id, Name = d.Name }).ToList();

                return (true, string.Empty, result);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the departments failed");
                return (false, "حدث خطأ أثناء تحميل الأقسام", []);
            }
        }

        public async Task<(bool Success, string Message, PagedResultVm<OptionVm> Departments)> GetDepartmentsPageAsync(int page, int pageSize)
        {
            try
            {
                var departments = await unitOfWork.Departments
                    .GetQueryable(tracked: false)
                    .OrderBy(d => d.Name)
                    .ThenBy(d => d.Id)
                    .Select(d => new OptionVm { Id = d.Id, Name = d.Name })
                    .ToPagedResultAsync(page, pageSize);

                return (true, string.Empty, departments);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the departments page failed");
                return (false, "حدث خطأ أثناء تحميل الأقسام", new PagedResultVm<OptionVm> { Page = page, PageSize = pageSize });
            }
        }

        public async Task<(bool Success, string Message, int? Id)> CreateAsync(string name)
        {
            try
            {
                name = (name ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(name))
                {
                    return (false, "من فضلك ادخل اسم القسم", null);
                }

                var duplicate = await unitOfWork.Departments.GetOneAsync(expression: d => d.Name == name, tracked: false);

                if (duplicate is not null)
                {
                    return (false, "هذا القسم موجود بالفعل", null);
                }

                var department = new Department { Name = name };
                await unitOfWork.Departments.CreateAsync(department);

                return (true, "تم إضافة القسم بنجاح", department.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Creating the department {Name} failed", name);
                return (false, "حدث خطأ أثناء حفظ القسم", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var department = await unitOfWork.Departments.GetOneAsync(expression: d => d.Id == id);

                if (department is null)
                {
                    return (false, "القسم غير موجود");
                }

                var employees = await unitOfWork.Employees.CountAsync(e => e.DepartmentId == id);

                if (employees > 0)
                {
                    return (false, "هذا القسم يحتوي على موظفين، انقلهم أولاً");
                }

                await unitOfWork.Departments.DeleteAsync(department);

                return (true, "تم حذف القسم بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the department {DepartmentId} failed", id);
                return (false, "حدث خطأ أثناء حذف القسم");
            }
        }
    }
}
