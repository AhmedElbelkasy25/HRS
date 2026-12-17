using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface ISalaryService
    {
        Task<(bool Success, string Message, SalaryReportVm Model)> GetReportAsync(string? employeeId, int? month, int? year, int page, int pageSize);
        Task<(bool Success, string Message, int Count)> GenerateAsync(int month, int year);
        Task<(bool Success, string Message, SalarySlipVm? Slip)> GetSlipAsync(int id);
    }
}
