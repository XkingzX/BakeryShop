using BakeryShop.Models;

namespace BakeryShop.ViewModels
{
    public class CartItemViewModel
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public string ImageUrl { get; set; }
        public Product Product { get; set; }
    }
}