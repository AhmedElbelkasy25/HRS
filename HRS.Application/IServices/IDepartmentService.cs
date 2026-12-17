using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface IDepartmentService
    {
        Task<(bool Success, string Message, List<OptionVm> Departments)> GetDepartmentsAsync();
        Task<(bool Success, string Message, PagedResultVm<OptionVm> Departments)> GetDepartmentsPageAsync(int page, int pageSize);
        Task<(bool Success, string Message, int? Id)> CreateAsync(string name);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
