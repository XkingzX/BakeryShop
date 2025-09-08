using System.ComponentModel.DataAnnotations;

namespace BakeryShop.ViewModels
{
    public class ProfileViewModel
    {
        public string FullName { get; set; }

        public bool IsFullNameEmpty => string.IsNullOrWhiteSpace(FullName);

        public string Email { get; set; }

        public bool IsEmailConfirmed { get; set; }

        [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại phải bắt đầu bằng số 0 và có đúng 10 chữ số.")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Số điện thoại phải có đúng 10 chữ số.")]
        public string PhoneNumber { get; set; }
        public bool IsPhoneNumberEmpty => string.IsNullOrWhiteSpace(PhoneNumber);

        public string Address { get; set; }
        public bool IsAddressEmpty => string.IsNullOrWhiteSpace(Address);

        public string BankAccount { get; set; }
        public bool IsBankAccountEmpty => string.IsNullOrWhiteSpace(BankAccount);
    }
}