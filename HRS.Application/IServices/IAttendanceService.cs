using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface IAttendanceService
    {
        Task<(bool Success, string Message, PagedResultVm<AttendanceRowVm> Result)> SearchAsync(AttendanceSearchVm model, int page, int pageSize);
        Task<(bool Success, string Message, DailyReportFormVm? Form)> GetFormAsync(int? id);
        Task<(bool Success, string Message, int? Id)> SaveAsync(DailyReportFormVm model);
        Task<(bool Success, string Message, TimeSpan? ArrivalTime, TimeSpan? DepartureTime)> GetScheduledTimesAsync(string? employeeId);
        Task<(bool Success, string Message)> DeleteAsync(int id);
        Task<(bool Success, string Message, int Count)> ImportAsync(Stream stream);
        Task<(bool Success, string Message, byte[]? File, string FileName)> ExportAsync(AttendanceSearchVm model);
        (bool Success, string Message, byte[]? File, string FileName) Template();
    }
}
