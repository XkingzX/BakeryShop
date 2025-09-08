using System.Threading.Tasks;

namespace BakeryShop.Services
{
    public interface IEmailService
    {
        Task GuiEmailAsync(string email, string subject, string message);
        Task<bool> SendEmailAsync(string toEmail, string subject, string body);
    }
}