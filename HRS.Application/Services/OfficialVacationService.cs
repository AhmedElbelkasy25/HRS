using HRS.Application.IRepositories;
using HRS.Application.Paging;
using HRS.Application.IServices;
using HRS.Application.ViewModels;
using HRS.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HRS.Application.Services
{
    public class OfficialVacationService(
        IUnitOfWork unitOfWork,
        ILogger<OfficialVacationService> logger) : IOfficialVacationService
    {
        public async Task<(bool Success, string Message, OfficialVacationListVm Model)> GetVacationsAsync(int? year, int page, int pageSize)
        {
            try
            {
                var selectedYear = year ?? DateTime.Today.Year;

                var years = await unitOfWork.OfficialVacations
                    .GetQueryable(tracked: false)
                    .Select(v => v.Date.Year)
                    .Distinct()
                    .ToListAsync();

                if (!years.Contains(DateTime.Today.Year))
                {
                    years.Add(DateTime.Today.Year);
                }

                var vacations = await unitOfWork.OfficialVacations
                    .GetQueryable(tracked: false)
                    .Where(v => v.Date.Year == selectedYear)
                    .OrderBy(v => v.Date)
                    .ThenBy(v => v.Id)
                    .Select(v => new OfficialVacationVm { Id = v.Id, Name = v.Name, Date = v.Date })
                    .ToPagedResultAsync(page, pageSize);

                var model = new OfficialVacationListVm
                {
                    Year = selectedYear,
                    Years = years.OrderByDescending(y => y).ToList(),
                    Vacations = vacations.Items,
                    TotalCount = vacations.TotalCount
                };

                return (true, string.Empty, model);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Loading the official vacations failed");
                return (false, "حدث خطأ أثناء تحميل الإجازات الرسمية", new OfficialVacationListVm { Year = year ?? DateTime.Today.Year });
            }
        }

        public async Task<(bool Success, string Message, OfficialVacationVm? Vacation)> GetVacationAsync(int id)
        {
            var vacation = await unitOfWork.OfficialVacations
                .GetQueryable(tracked: false)
                .Where(v => v.Id == id)
                .Select(v => new OfficialVacationVm { Id = v.Id, Name = v.Name, Date = v.Date })
                .FirstOrDefaultAsync();

            if (vacation is null)
            {
                return (false, "الإجازة غير موجودة", null);
            }

            return (true, string.Empty, vacation);
        }

        public async Task<(bool Success, string Message, int? Id)> SaveAsync(OfficialVacationVm model)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(model.Name))
                {
                    return (false, "من فضلك ادخل اسم الإجازة", null);
                }

                if (model.Date is null)
                {
                    return (false, "من فضلك ادخل تاريخ الإجازة", null);
                }

                var date = model.Date.Value.Date;

                var duplicate = await unitOfWork.OfficialVacations.GetOneAsync(
                    expression: v => v.Date == date && v.Id != model.Id,
                    tracked: false);

                if (duplicate is not null)
                {
                    return (false, "هذا التاريخ مضاف بالفعل كإجازة رسمية", null);
                }

                if (model.Id > 0)
                {
                    var vacation = await unitOfWork.OfficialVacations.GetOneAsync(expression: v => v.Id == model.Id);

                    if (vacation is null)
                    {
                        return (false, "الإجازة غير موجودة", null);
                    }

                    vacation.Name = model.Name.Trim();
                    vacation.Date = date;
                    await unitOfWork.OfficialVacations.EditAsync(vacation);

                    return (true, "تم تعديل الإجازة بنجاح", vacation.Id);
                }

                var newVacation = new OfficialVacation { Name = model.Name.Trim(), Date = date };
                await unitOfWork.OfficialVacations.CreateAsync(newVacation);

                return (true, "تم إضافة الإجازة بنجاح", newVacation.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Saving the official vacation {Name} failed", model.Name);
                return (false, "حدث خطأ أثناء حفظ الإجازة", null);
            }
        }

        public async Task<(bool Success, string Message)> DeleteAsync(int id)
        {
            try
            {
                var vacation = await unitOfWork.OfficialVacations.GetOneAsync(expression: v => v.Id == id);

                if (vacation is null)
                {
                    return (false, "الإجازة غير موجودة");
                }

                await unitOfWork.OfficialVacations.DeleteAsync(vacation);

                return (true, "تم حذف الإجازة بنجاح");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Deleting the official vacation {VacationId} failed", id);
                return (false, "حدث خطأ أثناء حذف الإجازة");
            }
        }
    }
}
