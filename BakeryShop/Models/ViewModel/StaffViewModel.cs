using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;

namespace BakeryShop.ViewModels
{
    public class StaffViewModel
    {
        public string Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập họ và tên")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập email")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }

        public bool IsEmailConfirmed { get; set; }

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string PhoneNumber { get; set; }

        public string Address { get; set; }

        [Required(ErrorMessage = "Vui lòng chọn ngày vào làm")]
        public DateTime CreatedDate { get; set; }

        public string Role { get; set; }

        public List<string> LogMessages { get; set; } = new List<string>();
    }
}