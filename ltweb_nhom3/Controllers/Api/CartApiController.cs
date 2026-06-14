using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ltweb_nhom3.Repositories;

namespace ltweb_nhom3.Controllers.Api
{
    [ApiController]
    [Route("api/cart")]
    [Authorize]
    public class CartApiController : ControllerBase
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;

        public CartApiController(ICartRepository cartRepository, IProductRepository productRepository)
        {
            _cartRepository = cartRepository;
            _productRepository = productRepository;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // GET /api/cart
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            var items = await _cartRepository.GetCartByUserIdAsync(GetUserId());
            var result = items.Select(i => new
            {
                i.Id,
                i.ProductId,
                ProductName = i.Product?.Name,
                ProductImage = i.Product?.ImageUrl,
                Price = i.Product?.Price ?? 0,
                i.Quantity,
                SubTotal = (i.Product?.Price ?? 0) * i.Quantity
            });

            return Ok(new
            {
                items = result,
                totalAmount = result.Sum(i => i.SubTotal),
                totalItems = result.Sum(i => i.Quantity)
            });
        }

        // POST /api/cart
        [HttpPost]
        public async Task<IActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            if (request.Quantity < 1) return BadRequest(new { message = "Số lượng phải >= 1" });

            var product = await _productRepository.GetByIdAsync(request.ProductId);
            if (product == null) return NotFound(new { message = "Không tìm thấy sản phẩm." });

            await _cartRepository.AddOrUpdateItemAsync(GetUserId(), request.ProductId, request.Quantity);
            return Ok(new { message = $"Đã thêm \"{product.Name}\" vào giỏ hàng." });
        }

        // PUT /api/cart/{cartItemId}
        [HttpPut("{cartItemId}")]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, [FromBody] UpdateQuantityRequest request)
        {
            if (request.Quantity < 1)
            {
                await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
                return Ok(new { message = "Đã xóa sản phẩm khỏi giỏ hàng." });
            }
            await _cartRepository.UpdateQuantityAsync(cartItemId, request.Quantity);
            return Ok(new { message = "Đã cập nhật số lượng." });
        }

        // DELETE /api/cart/{cartItemId}
        [HttpDelete("{cartItemId}")]
        public async Task<IActionResult> RemoveItem(int cartItemId)
        {
            await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
            return Ok(new { message = "Đã xóa sản phẩm khỏi giỏ hàng." });
        }

        // DELETE /api/cart
        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            await _cartRepository.ClearCartAsync(GetUserId());
            return Ok(new { message = "Đã xóa toàn bộ giỏ hàng." });
        }
    }

    public record AddToCartRequest(int ProductId, int Quantity);
    public record UpdateQuantityRequest(int Quantity);
}
