namespace BakeryShop.Models
{
    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public ApplicationUser User { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } // "Pending", "Confirmed", "Shipped", "Delivered"
        public int? PaymentId { get; set; } // Liên kết với Payment
        public Payment Payment { get; set; } // Quan hệ 1-1 với Payment
        public List<OrderItem> OrderItems { get; set; }
        public string AppliedVouchers { get; set; }
    }
}
