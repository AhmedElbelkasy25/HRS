using HRS.Domain.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace HRS.Application.Adjustments
{
    public static class EmployeeNameRules
    {
        public const string DuplicateMessage = "يوجد موظف آخر مسجل بنفس الاسم";

        private static readonly int[] DuplicateKeyNumbers = [2601, 2627];

       
        public static bool IsDuplicateNameViolation(Exception? exception)
        {
            for (var current = exception; current is not null; current = current.InnerException)
            {
                if (!current.Message.Contains(Employee.EmployeeNameKeyIndexName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var number = current.GetType().GetProperty("Number")?.GetValue(current) as int?;

                if (number is not null && DuplicateKeyNumbers.Contains(number.Value))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
