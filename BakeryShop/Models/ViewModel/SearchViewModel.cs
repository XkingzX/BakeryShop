using BakeryShop.Models;
using System.Collections.Generic;

namespace BakeryShop.ViewModels
{
    public class SearchViewModel
    {
        public string SearchTerm { get; set; }
        
        public int? CategoryId { get; set; }
        
        public decimal? MinPrice { get; set; }
        
        public decimal? MaxPrice { get; set; }
        
        public string SortBy { get; set; } // price_asc, price_desc, newest, rating
        
        public int? MinRating { get; set; }
        
        public IEnumerable<Product> Products { get; set; }
        
        public IEnumerable<Category> Categories { get; set; }
        
        public PaginationInfo PaginationInfo { get; set; }
    }
    
    public class PaginationInfo
    {
        public int TotalItems { get; set; }
        public int ItemsPerPage { get; set; }
        public int CurrentPage { get; set; }
        public int TotalPages => (int)Math.Ceiling((decimal)TotalItems / ItemsPerPage);
    }
}