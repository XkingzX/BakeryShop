
namespace BakeryShop.Models
{
    public interface IProductRepository
    {
        Task<Product> Add(Product product);
        Task<Product> GetById(int id);
        Task<List<Product>> GetAll();
        Task Update(Product product);
        Task Delete(int id);
    }

}
