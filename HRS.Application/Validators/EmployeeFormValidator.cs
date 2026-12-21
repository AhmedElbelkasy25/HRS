using FluentValidation;
using HRS.Application.ViewModels;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HRS.Application.Validators
{
    public class EmployeeFormValidator : AbstractValidator<EmployeeFormVm>
    {
        public EmployeeFormValidator()
        {
            RuleFor(e => e.FullName)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.UserName)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.Email)
                .NotEmpty().WithMessage("هذا الحقل مطلوب")
                .EmailAddress().WithMessage("من فضلك ادخل بريد إلكتروني صحيح");

            RuleFor(e => e.Password)
                .NotEmpty().WithMessage("كلمة المرور مطلوبة")
                .When(e => !e.IsEdit);

            RuleFor(e => e.PhoneNumber)
                .NotEmpty().WithMessage("من فضلك ادخل رقم تليفون صحيح")
                .Matches(@"^01[0125]\d{8}$")
                .WithMessage("من فضلك ادخل رقم موبايل مصري صحيح");


            RuleFor(e => e.BirthDate)
                .NotNull().WithMessage("من فضلك ادخل تاريخ الميلاد الصحيح")
                .Must(b => b!.Value.Date <= DateTime.Today.AddYears(-20))
                .When(e => e.BirthDate.HasValue)
                .WithMessage("يجب الا يقل عمر الموظف عن 20 سنة")
                .Must((e, birthDate) =>
                {
                    if (TryGetBirthDateFromNationId(e.NationId, out var extractedDate))
                    {
                        return extractedDate.Date == birthDate!.Value.Date;
                    }
                    return true;
                })
                .When(e => e.BirthDate.HasValue && TryGetBirthDateFromNationId(e.NationId, out _))
                .WithMessage("تاريخ الميلاد لا يطابق التاريخ المسجل في الرقم القومي");

            RuleFor(e => e.Gender)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.Nationality)
                .NotEmpty().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.NationId)
                .NotEmpty().WithMessage("هذا الحقل مطلوب")
                .Matches(@"^[23][0-9]{13}$")
                .WithMessage("الرقم القومي يجب أن يتكون من 14 رقم ويبدأ بـ 2 أو 3")
                .Must(HasValidBirthDateInNationId)
                .When(e => !string.IsNullOrEmpty(e.NationId) && Regex.IsMatch(e.NationId, @"^[23][0-9]{13}$"))
                .WithMessage("تاريخ الميلاد داخل الرقم القومي غير صالح");

            RuleFor(e => e.DepartmentId)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.HiringDate)
                .NotNull().WithMessage("من فضلك ادخل تاريخ تعاقد صحيح")
                .Must(h => h!.Value.Date.Year >= 2008 && h.Value.Date <= DateTime.Today)
                .When(e => e.HiringDate.HasValue)
                .WithMessage("من فضلك ادخل تاريخ تعاقد صحيح");

            RuleFor(e => e.Salary)
                .NotNull().WithMessage("من فضلك ادخل راتب صحيح")
                .GreaterThan(0).WithMessage("من فضلك ادخل راتب صحيح");

            RuleFor(e => e.ArrivalTime)
                .NotNull().WithMessage("هذا الحقل مطلوب");

            RuleFor(e => e.DepartureTime)
                .NotNull().WithMessage("هذا الحقل مطلوب")
                .Must((e, departureTime) => departureTime!.Value > e.ArrivalTime!.Value)
                .When(e => e.ArrivalTime.HasValue && e.DepartureTime.HasValue)
                .WithMessage("يجب أن يكون موعد الانصراف بعد موعد الحضور");
        }

        private static bool HasValidBirthDateInNationId(string nationId)
            => TryGetBirthDateFromNationId(nationId, out _);

        private static bool TryGetBirthDateFromNationId(string? nationId, out DateTime birthDate)
        {
            birthDate = default;

            if (string.IsNullOrEmpty(nationId) || !Regex.IsMatch(nationId, @"^[23][0-9]{13}$"))
                return false;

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
