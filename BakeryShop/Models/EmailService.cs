using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using BakeryShop.Services;

namespace BakeryShop.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _config;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration config, ILogger<EmailService> logger)
        {
            _config = config;
            _logger = logger;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
        {
            try
            {
                Console.WriteLine($"📧 Đang gửi email đến: {toEmail}");
                _logger.LogInformation($"📧 Đang gửi email đến: {toEmail}");

                var smtpClient = new SmtpClient
                {
                    Host = _config["MailSettings:Server"],
                    Port = int.Parse(_config["MailSettings:Port"]),
                    EnableSsl = bool.Parse(_config["MailSettings:UseSSL"]),
                    Credentials = new NetworkCredential(
                        _config["MailSettings:SenderEmail"],
                        _config["MailSettings:Password"]
                    )
                };

                var message = new MailMessage
                {
                    From = new MailAddress(_config["MailSettings:SenderEmail"]),
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };

                message.To.Add(toEmail);
                await smtpClient.SendMailAsync(message);

                _logger.LogInformation($"✅ Email đã gửi thành công đến {toEmail}");
                Console.WriteLine($"✅ Email đã gửi thành công đến {toEmail}");

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError($"❌ Lỗi khi gửi email: {ex.Message}");
                Console.WriteLine($"❌ Lỗi khi gửi email: {ex.Message}");
                return false;
            }
        }

        public async Task GuiEmailAsync(string email, string subject, string message)
        {
            // Delegate to SendEmailAsync
            await SendEmailAsync(email, subject, message);
        }
    }
}
