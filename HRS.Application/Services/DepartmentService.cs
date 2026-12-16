using HRS.Application.IRepositories;
using HRS.Application.IServices;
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
                return (false, "Something went wrong while loading the departments", []);
            }
        }

        public async Task<(bool Success, string Message, int? Id)> CreateAsync(string name)
        {
            try
            {
                name = (name ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(name))
                {
                    return (false, "Please enter the department name", null);
                }

                var duplicate = await unitOfWork.Departments.GetOneAsync(expression: d => d.Name == name, tracked: false);

                if (duplicate is not null)
                {
                    return (false, "This department already exists", null);
                }

                var department = new Department { Name = name };
                await unitOfWork.Departments.CreateAsync(department);

                return (true, "Department added successfully", department.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Creating the department {Name} failed", name);
                return (false, "Something went wrong while saving the department", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var department = await unitOfWork.Departments.GetOneAsync(expression: d => d.Id == id);

                if (department is null)
                {
                    return (false, "Department not found");
                }

                var employees = await unitOfWork.Employees.CountAsync(e => e.DepartmentId == id);

                if (employees > 0)
                {
                    return (false, "This department has employees, move them first");
                }

                await unitOfWork.Departments.DeleteAsync(department);

                return (true, "Department deleted successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the department {DepartmentId} failed", id);
                return (false, "Something went wrong while deleting the department");
            }
        }
    }
}
