using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HRS.Application.ViewModels
{
    public class LoginVM
    {
        [Required(ErrorMessage = "من فضلك ادخل اسم مستخدم صالح")]
        [EmailAddress(ErrorMessage = "من فضلك ادخل اسم مستخدم صالح")]
        public string EmailOrUserName { get; set; } = string.Empty;
        [Required(ErrorMessage = "من فضلك ادخل كلمة مرور صالحة")]
        [MinLength(8, ErrorMessage = "الباسورد 8 حروف على الأقل")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
