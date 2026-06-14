using ltweb_nhom3.Models;

namespace ltweb_nhom3.Repositories
{
    public interface ICartRepository
    {
        Task<IEnumerable<CartItem>> GetCartByUserIdAsync(string userId);
        Task<CartItem?> GetCartItemAsync(string userId, int productId);
        Task AddOrUpdateItemAsync(string userId, int productId, int quantity);
        Task UpdateQuantityAsync(int cartItemId, int quantity);
        Task RemoveItemAsync(int cartItemId, string userId);
        Task ClearCartAsync(string userId);
    }
}
