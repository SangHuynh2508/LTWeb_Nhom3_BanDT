using ltweb_nhom3.Models;

namespace ltweb_nhom3.Repositories
{
    public interface IProductRepository
    {
        Task<IEnumerable<Product>> GetAllAsync();
        Task<Product> GetByIdAsync(int id);
        Task AddAsync(Product product);
        Task UpdateAsync(Product product);
        Task DeleteAsync(int id);
        Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedAsync(
            string? search, 
            int? categoryId, 
            int page, 
            int pageSize,
            string? ram = null,
            string? storage = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string? sortBy = null);
    }
}
