using Microsoft.AspNetCore.Mvc;
using ltweb_nhom3.Repositories;

namespace ltweb_nhom3.Controllers.Api
{
    [ApiController]
    [Route("api/categories")]
    public class CategoryApiController : ControllerBase
    {
        private readonly ICategoryRepository _categoryRepository;

        public CategoryApiController(ICategoryRepository categoryRepository)
        {
            _categoryRepository = categoryRepository;
        }

        // GET /api/categories?search=&page=1&pageSize=10
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var (items, total) = await _categoryRepository.GetPagedAsync(search, page, pageSize);

            return Ok(new
            {
                data = items.Select(c => new { c.Id, c.Name }),
                pagination = new
                {
                    currentPage = page,
                    pageSize,
                    totalCount = total,
                    totalPages = (int)Math.Ceiling((double)total / pageSize)
                }
            });
        }

        // GET /api/categories/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null) return NotFound(new { message = "Không tìm thấy danh mục." });

            return Ok(new { category.Id, category.Name });
        }
    }
}
