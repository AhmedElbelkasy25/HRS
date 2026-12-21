using FluentValidation;
using HRS.Application.Adjustments;
using HRS.Application.IRepositories;
using HRS.Application.ViewModels;
using HRS.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HRS.Application.Validators
{
    public class EmployeeFormValidator : AbstractValidator<EmployeeFormVm>
    {
        private const string NationIdPattern = @"^[23][0-9]{13}\z";
        private const string MobilePattern = @"^01[0125][0-9]{8}\z";

        private readonly IUnitOfWork _unitOfWork;

        public EmployeeFormValidator(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
            RuleFor(e => e.FullName)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.FullName)
                .MaximumLength(Employee.EmployeeNameKeyMaxLength)
                .WithMessage("الاسم أطول من المسموح");

            RuleFor(e => e.FullName)
                .MustAsync(IsFullNameAvailableAsync)
                .When(e => !string.IsNullOrWhiteSpace(e.FullName))
                .WithMessage(EmployeeNameRules.DuplicateMessage);

            RuleFor(e => e.UserName)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.Email)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.Email)
                .EmailAddress().WithMessage("من فضلك ادخل بريد إلكتروني صحيح")
                .When(e => !string.IsNullOrWhiteSpace(e.Email));

            RuleFor(e => e.Password)
                .NotEmpty().WithMessage("كلمة المرور مطلوبة")
                .When(e => !e.IsEdit);

            RuleFor(e => e.PhoneNumber).Cascade(CascadeMode.Stop)
               .NotEmpty().WithMessage("من فضلك ادخل رقم تليفون صحيح")
               .Matches(MobilePattern).WithMessage("من فضلك ادخل رقم موبايل مصري صحيح");


            RuleFor(e => e.BirthDate)
                .NotNull().WithMessage("من فضلك ادخل تاريخ الميلاد الصحيح");

            RuleFor(e => e.BirthDate)
                .Must(birthDate => birthDate!.Value.Date <= DateTime.Today.AddYears(-20))
                .When(e => e.BirthDate.HasValue)
                .WithMessage("يجب الا يقل عمر الموظف عن 20 سنة");

            RuleFor(e => e.BirthDate)
                .Must((e, birthDate) =>
                TryGetBirthDateFromNationId(e.NationId, out var nationIdBirthDate) &&
                    nationIdBirthDate.Date == birthDate!.Value.Date)
                .When(e => e.BirthDate.HasValue && TryGetBirthDateFromNationId(e.NationId, out _))
                .WithMessage("تاريخ الميلاد لا يطابق التاريخ المسجل في الرقم القومي");


            RuleFor(e => e.Gender)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.Nationality)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");


            RuleFor(e => e.NationId).Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage("هذا الحقل مطلوب")
                .Matches(NationIdPattern).WithMessage("الرقم القومي يجب أن يتكون من 14 رقم ويبدأ بـ 2 أو 3");

            RuleFor(e => e.NationId)
                .Must(HasValidBirthDateInNationId)
                .When(e => Regex.IsMatch(e.NationId ?? string.Empty, NationIdPattern))
                .WithMessage("تاريخ الميلاد داخل الرقم القومي غير صالح");

            

            RuleFor(e => e.DepartmentId)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.HiringDate)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.HiringDate)
                .Must(hiringDate => hiringDate!.Value.Date.Year >= 2008 && hiringDate.Value.Date <= DateTime.Today)
                .When(e => e.HiringDate.HasValue)
                .WithMessage("من فضلك ادخل تاريخ تعاقد صحيح");

            RuleFor(e => e.Salary).Cascade(CascadeMode.Stop)
                .NotNull().WithMessage("من فضلك ادخل راتب صحيح")
                .GreaterThan(0).WithMessage("من فضلك ادخل راتب صحيح");

            RuleFor(e => e.ArrivalTime)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.DepartureTime)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.DepartureTime)
                .Must((e, departureTime) => departureTime!.Value > e.ArrivalTime!.Value)
                .When(e => e.ArrivalTime.HasValue && e.DepartureTime.HasValue)
                .WithMessage("يجب أن يكون موعد الانصراف بعد موعد الحضور");
        }

        private async Task<bool> IsFullNameAvailableAsync(EmployeeFormVm form, string fullName, CancellationToken cancellationToken)
        {
            var normalized = EmployeeInput.NormalizeName(fullName);

            if (normalized.Length == 0)
            {
                return true;
            }

            
            var excludeId = string.IsNullOrWhiteSpace(form.Id) ? null : form.Id;

            var candidates = await _unitOfWork.Employees.GetAsync(
                expression: e =>
                    e.EmployeeNameKey == normalized &&
                    (excludeId == null || e.Id != excludeId),
                tracked: false);

            return !candidates.Any(employee =>
                string.Equals(
                    EmployeeInput.NormalizeName(employee.FullName),
                    normalized,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static bool HasValidBirthDateInNationId(string nationId)
            => TryGetBirthDateFromNationId(nationId, out _);

        private static bool TryGetBirthDateFromNationId(string? nationId, out DateTime birthDate)
        {
            birthDate = default;


            if (string.IsNullOrEmpty(nationId) || !Regex.IsMatch(nationId, NationIdPattern))
            {
                return false;
            }

            int century = nationId[0] == '2' ? 1900 : 2000;
            int year = century + int.Parse(nationId.Substring(1, 2));
            int month = int.Parse(nationId.Substring(3, 2));
            int day = int.Parse(nationId.Substring(5, 2));

            try
            {
                birthDate = new DateTime(year, month, day);
                return true;
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }
        }
    }
}
