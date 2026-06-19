using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ltweb_nhom3.Repositories;
using ltweb_nhom3.Models;
using ltweb_nhom3.Extensions;

namespace ltweb_nhom3.Controllers.Api
{
    [ApiController]
    [Route("api/cart")]
    public class CartApiController : ControllerBase
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;
        private const string SessionCartKey = "GuestCart";

        public CartApiController(ICartRepository cartRepository, IProductRepository productRepository)
        {
            _cartRepository = cartRepository;
            _productRepository = productRepository;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        private List<CartItem> GetSessionCart()
        {
            var sessionCart = HttpContext.Session.Get<List<CartSessionItem>>(SessionCartKey) ?? new List<CartSessionItem>();
            var cartItems = new List<CartItem>();
            foreach (var item in sessionCart)
            {
                var product = _productRepository.GetByIdAsync(item.ProductId).GetAwaiter().GetResult();
                if (product != null)
                {
                    cartItems.Add(new CartItem
                    {
                        Id = item.ProductId, // For guests, use ProductId as cartItemId
                        ProductId = item.ProductId,
                        Product = product,
                        Quantity = item.Quantity,
                        UserId = "guest"
                    });
                }
            }
            return cartItems;
        }

        private void SaveSessionCart(List<CartSessionItem> cart)
        {
            HttpContext.Session.Set(SessionCartKey, cart);
        }

        // GET /api/cart
        [HttpGet]
        public async Task<IActionResult> GetCart()
        {
            IEnumerable<CartItem> items;
            if (User.Identity?.IsAuthenticated == true)
            {
                items = await _cartRepository.GetCartByUserIdAsync(GetUserId());
            }
            else
            {
                items = GetSessionCart();
            }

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

            if (User.Identity?.IsAuthenticated == true)
            {
                await _cartRepository.AddOrUpdateItemAsync(GetUserId(), request.ProductId, request.Quantity);
            }
            else
            {
                var cart = HttpContext.Session.Get<List<CartSessionItem>>(SessionCartKey) ?? new List<CartSessionItem>();
                var existing = cart.FirstOrDefault(c => c.ProductId == request.ProductId);
                if (existing != null)
                {
                    existing.Quantity += request.Quantity;
                }
                else
                {
                    cart.Add(new CartSessionItem { ProductId = request.ProductId, Quantity = request.Quantity });
                }
                SaveSessionCart(cart);
            }
            return Ok(new { message = $"Đã thêm \"{product.Name}\" vào giỏ hàng." });
        }

        // PUT /api/cart/{cartItemId}
        [HttpPut("{cartItemId}")]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, [FromBody] UpdateQuantityRequest request)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (request.Quantity < 1)
                {
                    await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
                    return Ok(new { message = "Đã xóa sản phẩm khỏi giỏ hàng." });
                }
                await _cartRepository.UpdateQuantityAsync(cartItemId, request.Quantity);
            }
            else
            {
                var cart = HttpContext.Session.Get<List<CartSessionItem>>(SessionCartKey) ?? new List<CartSessionItem>();
                var item = cart.FirstOrDefault(c => c.ProductId == cartItemId);
                if (item != null)
                {
                    if (request.Quantity < 1)
                    {
                        cart.Remove(item);
                        SaveSessionCart(cart);
                        return Ok(new { message = "Đã xóa sản phẩm khỏi giỏ hàng." });
                    }
                    item.Quantity = request.Quantity;
                    SaveSessionCart(cart);
                }
            }
            return Ok(new { message = "Đã cập nhật số lượng." });
        }

        // DELETE /api/cart/{cartItemId}
        [HttpDelete("{cartItemId}")]
        public async Task<IActionResult> RemoveItem(int cartItemId)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
            }
            else
            {
                var cart = HttpContext.Session.Get<List<CartSessionItem>>(SessionCartKey) ?? new List<CartSessionItem>();
                var item = cart.FirstOrDefault(c => c.ProductId == cartItemId);
                if (item != null)
                {
                    cart.Remove(item);
                    SaveSessionCart(cart);
                }
            }
            return Ok(new { message = "Đã xóa sản phẩm khỏi giỏ hàng." });
        }

        // DELETE /api/cart
        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                await _cartRepository.ClearCartAsync(GetUserId());
            }
            else
            {
                HttpContext.Session.Remove(SessionCartKey);
            }
            return Ok(new { message = "Đã xóa toàn bộ giỏ hàng." });
        }
    }

    public record AddToCartRequest(int ProductId, int Quantity);
    public record UpdateQuantityRequest(int Quantity);
}
