using HRS.Application.IRepositories;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Models;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class SettingsService(
        IUnitOfWork unitOfWork,
        ILogger<SettingsService> logger) : ISettingsService
    {
        public async Task<(bool Success, string Message, SettingsVm Model)> GetSettingsAsync()
        {
            try
            {
                var config = await unitOfWork.GeneralConfigurations.GetOneAsync(tracked: false);

                if (config is null)
                {
                    return (true, string.Empty, new SettingsVm());
                }

                var days = await unitOfWork.WeeklyVacations.GetAsync(tracked: false);

                var model = new SettingsVm
                {
                    ExtraHourMultiplier = config.ExtraHourMultiplier,
                    DeductionHourMultiplier = config.DeductionHourMultiplier,
                    SelectedDays = days.Select(d => (int)d.Day).ToList()
                };

                return (true, string.Empty, model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the general settings failed");
                return (false, "Something went wrong while loading the settings", new SettingsVm());
            }
        }

        public async Task<(bool Success, string Message)> SaveAsync(SettingsVm model)
        {
            try
            {
                if (model.ExtraHourMultiplier <= 0 || model.DeductionHourMultiplier <= 0)
                {
                    return (false, "Please enter valid values");
                }

                var config = await unitOfWork.GeneralConfigurations.GetOneAsync();

                if (config is null)
                {
                    config = new GeneralConfiguration
                    {
                        Name = "General",
                        ExtraHourMultiplier = model.ExtraHourMultiplier,
                        DeductionHourMultiplier = model.DeductionHourMultiplier
                    };

                    await unitOfWork.GeneralConfigurations.CreateAsync(config);
                }
                else
                {
                    config.ExtraHourMultiplier = model.ExtraHourMultiplier;
                    config.DeductionHourMultiplier = model.DeductionHourMultiplier;
                    await unitOfWork.GeneralConfigurations.EditAsync(config);
                }

                var oldDays = (await unitOfWork.WeeklyVacations.GetAsync()).ToList();

                if (oldDays.Count > 0)
                {
                    await unitOfWork.WeeklyVacations.DeleteAllAsync(oldDays);
                }

                var newDays = model.SelectedDays
                    .Distinct()
                    .Select(day => new WeeklyVacation { Day = (HRS.Domain.Enums.WeekDays)day })
                    .ToList();

                if (newDays.Count > 0)
                {
                    await unitOfWork.WeeklyVacations.CreateAllAsync(newDays);
                }

                return (true, "Settings saved successfully");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saving the general settings failed");
                return (false, "Something went wrong while saving the settings");
            }
        }
    }
}
