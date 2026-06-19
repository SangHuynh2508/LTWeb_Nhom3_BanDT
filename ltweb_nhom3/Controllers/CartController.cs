using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using ltweb_nhom3.Repositories;
using ltweb_nhom3.Models;
using ltweb_nhom3.DataAccess;
using Microsoft.AspNetCore.Identity;
using ltweb_nhom3.Data;
using ltweb_nhom3.Extensions;

namespace ltweb_nhom3.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private const string SessionCartKey = "GuestCart";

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

        // GET: /Cart
        public async Task<IActionResult> Index()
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

            if (User.Identity?.IsAuthenticated == true)
            {
                await _cartRepository.AddOrUpdateItemAsync(GetUserId(), productId, quantity);
            }
            else
            {
                var cart = HttpContext.Session.Get<List<CartSessionItem>>(SessionCartKey) ?? new List<CartSessionItem>();
                var existing = cart.FirstOrDefault(c => c.ProductId == productId);
                if (existing != null)
                {
                    existing.Quantity += quantity;
                }
                else
                {
                    cart.Add(new CartSessionItem { ProductId = productId, Quantity = quantity });
                }
                SaveSessionCart(cart);
            }
            TempData["CartMessage"] = $"Đã thêm \"{product.Name}\" vào giỏ hàng!";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/UpdateQuantity
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (quantity < 1)
                {
                    await _cartRepository.RemoveItemAsync(cartItemId, GetUserId());
                }
                else
                {
                    await _cartRepository.UpdateQuantityAsync(cartItemId, quantity);
                }
            }
            else
            {
                var cart = HttpContext.Session.Get<List<CartSessionItem>>(SessionCartKey) ?? new List<CartSessionItem>();
                var item = cart.FirstOrDefault(c => c.ProductId == cartItemId);
                if (item != null)
                {
                    if (quantity < 1)
                    {
                        cart.Remove(item);
                    }
                    else
                    {
                        item.Quantity = quantity;
                    }
                    SaveSessionCart(cart);
                }
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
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
            return RedirectToAction(nameof(Index));
        }

        // POST: /Cart/Clear
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Clear()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                await _cartRepository.ClearCartAsync(GetUserId());
            }
            else
            {
                HttpContext.Session.Remove(SessionCartKey);
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: /Cart/Checkout
        public async Task<IActionResult> Checkout()
        {
            IEnumerable<CartItem> cartItems;
            string userId;

            if (User.Identity?.IsAuthenticated == true)
            {
                userId = GetUserId();
                cartItems = await _cartRepository.GetCartByUserIdAsync(userId);
            }
            else
            {
                userId = "guest-user-id";
                cartItems = GetSessionCart();
            }

            if (cartItems == null || !cartItems.Any())
            {
                return RedirectToAction(nameof(Index));
            }

            var totalAmount = cartItems.Sum(item => (item.Product?.Price ?? 0) * item.Quantity);
            
            var order = new Order
            {
                UserId = userId,
                CustomerName = "",
                PhoneNumber = "",
                TotalAmount = totalAmount,
                OrderDate = DateTime.Now,
                Status = "Đang xử lý"
            };

            if (User.Identity?.IsAuthenticated == true)
            {
                var user = await _userManager.GetUserAsync(User);
                order.CustomerName = user?.UserName ?? user?.Email ?? "Khách hàng";
                order.PhoneNumber = user?.PhoneNumber ?? "";
            }

            return View(order);
        }

        // POST: /Cart/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(Order order)
        {
            IEnumerable<CartItem> cartItems;
            string userId;

            if (User.Identity?.IsAuthenticated == true)
            {
                userId = GetUserId();
                cartItems = await _cartRepository.GetCartByUserIdAsync(userId);

                if (string.IsNullOrEmpty(order.CustomerName))
                {
                    var user = await _userManager.GetUserAsync(User);
                    order.CustomerName = user?.UserName ?? user?.Email ?? "Khách hàng";
                }
                if (string.IsNullOrEmpty(order.PhoneNumber))
                {
                    var user = await _userManager.GetUserAsync(User);
                    order.PhoneNumber = user?.PhoneNumber ?? "";
                }
            }
            else
            {
                userId = "guest-user-id";
                cartItems = GetSessionCart();
            }

            if (cartItems == null || !cartItems.Any())
            {
                ModelState.AddModelError(string.Empty, "Giỏ hàng của bạn đang trống.");
                return View(order);
            }

            order.UserId = userId;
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

                if (User.Identity?.IsAuthenticated == true)
                {
                    await _cartRepository.ClearCartAsync(userId);
                }
                else
                {
                    HttpContext.Session.Remove(SessionCartKey);
                }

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
