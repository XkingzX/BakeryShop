using Microsoft.AspNetCore.Identity;
namespace BakeryShop.Models;
public class ApplicationUser : IdentityUser<int> // Sử dụng int làm kiểu dữ liệu cho Id
{
    public string FullName { get; set; } = "";
    public string Gmail { get; set; } = "";
    public string Address { get; set; } = "";
    public string Role { get; set; } = "Customer"; // "Customer", "Seller", "Owner"
    public DateTime CreatedAt { get; set; }
    // public string PhoneNumber { get; set; } = "";
    public string BankAccount { get; set; } = "";
    public string? SessionId { get; set; }
}
