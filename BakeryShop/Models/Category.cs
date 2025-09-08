using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace BakeryShop.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }
        public string ImageUrl { get; set; }

        public ICollection<Product> Products { get; set; }
    }
}
