using BakeryShop.Models;

namespace BakeryShop.ViewModels
{
    public class OrderViewModel
    {
        public Order Order { get; set; }
        public List<OrderItemWithRatingStatus> OrderItemsWithRatingStatus { get; set; }
    }

    public class OrderItemWithRatingStatus
    {
        public OrderItem OrderItem { get; set; }
        public bool HasRated { get; set; }
    }
}