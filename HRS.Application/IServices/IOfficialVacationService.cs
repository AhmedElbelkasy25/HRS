using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface IOfficialVacationService
    {
        Task<(bool Success, string Message, OfficialVacationListVm Model)> GetVacationsAsync(int? year, int page, int pageSize);
        Task<(bool Success, string Message, OfficialVacationVm? Vacation)> GetVacationAsync(int id);
        Task<(bool Success, string Message, int? Id)> SaveAsync(OfficialVacationVm model);
        Task<(bool Success, string Message)> DeleteAsync(int id);
    }
}
