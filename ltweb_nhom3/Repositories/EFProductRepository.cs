using ltweb_nhom3.DataAccess;
using ltweb_nhom3.Models;
using ltweb_nhom3.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ltweb_nhom3.Repositories
{
    public class EFProductRepository : IProductRepository
    {
        private readonly ApplicationDbContext _context;
        public EFProductRepository(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IEnumerable<Product>> GetAllAsync()
        {
            return await _context.Products.Include(p => p.Category).ToListAsync();
        }
        public async Task<Product> GetByIdAsync(int id)
        {
            return await _context.Products.Include(p => p.Category).Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == id);
        }
        public async Task AddAsync(Product product)
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
        }
        public async Task UpdateAsync(Product product)
        {
            _context.Products.Update(product);
            await _context.SaveChangesAsync();
        }
        public async Task DeleteAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            _context.Products.Remove(product);
            await _context.SaveChangesAsync();
        }

        public async Task<(IEnumerable<Product> Items, int TotalCount)> GetPagedAsync(
            string? search, 
            int? categoryId, 
            int page, 
            int pageSize,
            string? ram = null,
            string? storage = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            string? sortBy = null)
        {
            var query = _context.Products.Include(p => p.Category).AsQueryable();
            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(search)
                    || (p.Description != null && p.Description.ToLower().Contains(search))
                    || (p.Category != null && p.Category.Name.ToLower().Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(ram))
            {
                var ramLower = ram.Trim().ToLower();
                query = query.Where(p => p.RAM != null && p.RAM.ToLower().Contains(ramLower));
            }

            if (!string.IsNullOrWhiteSpace(storage))
            {
                var storageLower = storage.Trim().ToLower();
                query = query.Where(p => p.Storage != null && p.Storage.ToLower().Contains(storageLower));
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            if (sortBy == "price_asc")
            {
                query = query.OrderBy(p => p.Price);
            }
            else if (sortBy == "price_desc")
            {
                query = query.OrderByDescending(p => p.Price);
            }
            else
            {
                query = query.OrderBy(p => p.Id);
            }

            var total = await query.CountAsync();
            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return (items, total);
        }
    }
}