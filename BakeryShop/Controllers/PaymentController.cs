using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using BakeryShop.Models;
using BakeryShop.Services;

namespace BakeryShop.Controllers
{
    public class PaymentController : Controller
    {
        private readonly PaymentService _paymentService;

        public PaymentController(PaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [HttpPost]
        public async Task<IActionResult> ProcessPayment(Payment payment)
        {
            if (ModelState.IsValid)
            {
                await _paymentService.ProcessPaymentAsync(payment);
                return RedirectToAction("Success");
            }
            return View(payment);
        }

        [HttpPost]
        public async Task<IActionResult> RefundPayment(int paymentId)
        {
            await _paymentService.RefundPaymentAsync(paymentId);
            return RedirectToAction("RefundSuccess");
        }

        public IActionResult Success()
        {
            return View();
        }

        public IActionResult RefundSuccess()
        {
            return View();
        }
    }
}
