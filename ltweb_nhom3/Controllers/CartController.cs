using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ltweb_nhom3.Repositories;
using ltweb_nhom3.Models;
using ltweb_nhom3.DataAccess;
using Microsoft.AspNetCore.Identity;
using ltweb_nhom3.Data;

namespace ltweb_nhom3.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CartController(
            ICartRepository cartRepository, 
            IProductRepository productRepository,
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _cartRepository = cartRepository;
            _productRepository = productRepository;
            _context = context;
            _userManager = userManager;
        }

        private string GetUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // GET: /Cart
        public async Task<IActionResult> Index()
        {
            var items = await _cartRepository.GetCartByUserIdAsync(GetUserId());
            return View(items);
        }

        // POST: /Cart/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;
            var product = await _productRepository.GetByIdAsync(productId);
            if (product == null) return NotFound();

            await _cartRepository.AddOrUpdateItemAsync(GetUserId(), productId, quantity);
            TempData["CartMessage"] = $"Đã thêm \"{product.Name}\" vào giỏ hàng!";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            if (quantity < 1)
            {
                await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
            }
            else
            {
                await _cartRepository.UpdateQuantityAsync(cartItemId, quantity);
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            await _cartRepository.ClearCartAsync(GetUserId());
            return RedirectToAction(nameof(Index));
        }

        // GET: /Cart/Checkout
        public async Task<IActionResult> Checkout()
        {
            var userId = GetUserId();
            var cartItems = await _cartRepository.GetCartByUserIdAsync(userId);
            if (cartItems == null || !cartItems.Any())
            {
                return RedirectToAction(nameof(Index));
            }

            var totalAmount = cartItems.Sum(item => (item.Product?.Price ?? 0) * item.Quantity);
            var user = await _userManager.GetUserAsync(User);

            var order = new Order
            {
                UserId = userId,
                CustomerName = user?.UserName ?? user?.Email ?? "Khách hàng",
                PhoneNumber = user?.PhoneNumber ?? "",
                TotalAmount = totalAmount,
                OrderDate = DateTime.Now,
                Status = "Đang xử lý"
            };

            return View(order);
        }

        // POST: /Cart/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(Order order)
        {
            var userId = GetUserId();
            var cartItems = await _cartRepository.GetCartByUserIdAsync(userId);
            if (cartItems == null || !cartItems.Any())
            {
                ModelState.AddModelError(string.Empty, "Giỏ hàng của bạn đang trống.");
                return View(order);
            }

            var user = await _userManager.GetUserAsync(User);
            order.UserId = userId;
            order.CustomerName = user?.UserName ?? user?.Email ?? "Khách hàng";
            order.PhoneNumber = user?.PhoneNumber ?? "";
            order.OrderDate = DateTime.Now;
            order.TotalAmount = cartItems.Sum(item => (item.Product?.Price ?? 0) * item.Quantity);
            order.Status = "Đang xử lý";

            // Tạo OrderDetail cho mỗi sản phẩm trong giỏ hàng
            order.OrderDetails = cartItems.Select(item => new OrderDetail
            {
                ProductId = item.ProductId,
                ProductName = item.Product?.Name ?? "Sản phẩm",
                UnitPrice = item.Product?.Price ?? 0,
                Quantity = item.Quantity
            }).ToList();

            ModelState.Clear();
            TryValidateModel(order);

            if (ModelState.IsValid)
            {
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                await _cartRepository.ClearCartAsync(userId);

                return RedirectToAction(nameof(OrderCompleted), new { orderId = order.Id });
            }

            return View(order);
        }

        // GET: /Cart/OrderCompleted
        public IActionResult OrderCompleted(int orderId)
        {
            return View(orderId);
        }
    }
}
