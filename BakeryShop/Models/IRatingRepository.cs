using BakeryShop.Models;

namespace BakeryShop.Repositories
{
    public interface IRatingRepository
    {
        Task<IEnumerable<Rating>> GetAllAsync();
        Task<IEnumerable<Rating>> GetByProductIdAsync(int productId);
        Task<Rating> GetByIdAsync(int id);
        Task<Rating> GetByUserAndProductIdAsync(int userId, int productId);
        Task<bool> HasUserRatedProductAsync(int userId, int productId);
        Task<bool> HasUserPurchasedProductAsync(int userId, int productId);
        Task AddAsync(Rating rating);
        Task UpdateAsync(Rating rating);
        Task DeleteAsync(int id);
    }
}