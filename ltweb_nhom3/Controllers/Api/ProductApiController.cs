using Microsoft.AspNetCore.Mvc;
using ltweb_nhom3.Repositories;

namespace ltweb_nhom3.Controllers.Api
{
    [ApiController]
    [Route("api/products")]
    public class ProductApiController : ControllerBase
    {
        private readonly IProductRepository _productRepository;

        public ProductApiController(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        // GET /api/products?search=&categoryId=&page=1&pageSize=10&ram=&storage=&minPrice=&maxPrice=&sortBy=
        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? search, 
            [FromQuery] int? categoryId, 
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 10,
            [FromQuery] string? ram = null,
            [FromQuery] string? storage = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] string? sortBy = null)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var (items, total) = await _productRepository.GetPagedAsync(
                search, categoryId, page, pageSize, ram, storage, minPrice, maxPrice, sortBy);

            return Ok(new
            {
                data = items.Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Price,
                    p.Description,
                    p.ImageUrl,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category?.Name
                }),
                pagination = new
                {
                    currentPage = page,
                    pageSize,
                    totalCount = total,
                    totalPages = (int)Math.Ceiling((double)total / pageSize)
                }
            });
        }

        // GET /api/products/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productRepository.GetByIdAsync(id);
            if (product == null) return NotFound(new { message = "Không tìm thấy sản phẩm." });

            return Ok(new
            {
                product.Id,
                product.Name,
                product.Price,
                product.Description,
                product.ImageUrl,
                CategoryId = product.CategoryId,
                CategoryName = product.Category?.Name,
                product.Brand,
                product.OperatingSystem,
                product.RAM,
                product.Storage,
                Images = product.Images?.Select(img => img.Url)
            });
        }
    }
}
