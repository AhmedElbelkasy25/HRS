using HRS.Application.ViewModels;

namespace HRS.Application.IServices
{
    public interface ISettingsService
    {
        Task<(bool Success, string Message, SettingsVm Model)> GetSettingsAsync();
        Task<(bool Success, string Message)> SaveAsync(SettingsVm model);
    }
}
