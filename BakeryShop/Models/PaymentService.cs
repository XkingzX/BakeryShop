using System;
using System.Threading.Tasks;
using BakeryShop.Data;
using BakeryShop.Models;

namespace BakeryShop.Services
{
    public class PaymentService
    {
        private readonly AppDbContext _context;

        public PaymentService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<Payment> ProcessPaymentAsync(Payment payment)
        {
            if (payment.Amount <= 0)
            {
                throw new ArgumentException("Số tiền thanh toán phải lớn hơn 0.");
            }

            if (string.IsNullOrEmpty(payment.PaymentMethod))
            {
                throw new ArgumentException("Phương thức thanh toán không được để trống.");
            }

            // Giả lập logic thanh toán (có thể thay bằng API thực tế như VNPay, PayPal, etc.)
            payment.PaymentDate = DateTime.Now;
            _context.Payments.Add(payment);
            await _context.SaveChangesAsync();

            return payment; // Trả về payment để lấy PaymentId
        }

        public async Task RefundPaymentAsync(int paymentId)
        {
            var payment = await _context.Payments.FindAsync(paymentId);
            if (payment == null)
            {
                throw new ArgumentException("Không tìm thấy thanh toán để hoàn tiền.");
            }

            _context.Payments.Remove(payment);
            await _context.SaveChangesAsync();
        }
    }
}