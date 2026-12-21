using System;
using System.Collections.Generic;
using System.Text;

namespace HRS.Application.Adjustments
{
    public static class EmployeeInput
    {
        public static string NormalizeName(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var builder = new StringBuilder(value.Length);
            var pendingSpace = false;

            foreach (var character in value.Trim())
            {
                if (char.IsWhiteSpace(character))
                {
                    pendingSpace = builder.Length > 0;
                    continue;
                }

                if (pendingSpace)
                {
                    builder.Append(' ');
                    pendingSpace = false;
                }

                builder.Append(character);
            }

            return builder.ToString();
        }

        public static string NormalizeDigits(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var trimmed = value.Trim();
            var builder = new StringBuilder(trimmed.Length);

            foreach (var character in trimmed)
            {
                builder.Append(character switch
                {
                    >= '\u0660' and <= '\u0669' => (char)('0' + (character - '\u0660')),
                    >= '\u06F0' and <= '\u06F9' => (char)('0' + (character - '\u06F0')),
                    _ => character
                });
            }

            return builder.ToString();
        }
    }
}
