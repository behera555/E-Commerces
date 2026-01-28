using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using E_Commerers.Data;
using E_Commerers.Models;
using Newtonsoft.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace E_Commerers.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // CHECKOUT PAGE
        // CHECKOUT PAGE
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCartItems();
            
            if (cart == null || cart.Count == 0)
            {
                TempData["Error"] = "Your cart is empty!";
                return RedirectToAction("Index", "Cart");
            }

            ViewBag.CartItems = cart;
            ViewBag.TotalAmount = cart.Sum(item => item.Price * item.Quantity);
            
            var order = new Order();

            // Pre-fill user info
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                order.CustomerName = user.FullName;
                order.Email = user.Email ?? "";
                order.Phone = user.PhoneNumber ?? "";
                order.Address = user.Address ?? "";
                order.City = user.City ?? "";
                order.State = user.State ?? "";
                order.ZipCode = user.PinCode ?? "";
            }
            
            return View(order);
        }

        // PLACE ORDER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult PlaceOrder(Order order)
        {
            // Remove navigation properties from validation
            ModelState.Remove("OrderItems");
            ModelState.Remove("UserId");
            ModelState.Remove("OrderNumber");

            if (ModelState.IsValid)
            {
                var cart = GetCartItems();
                
                if (cart == null || cart.Count == 0)
                {
                    TempData["Error"] = "Your cart is empty!";
                    return RedirectToAction("Index", "Cart");
                }

                // Generate order number
                order.OrderNumber = "ORD" + DateTime.Now.ToString("yyyyMMddHHmmss");
                
                // Get user ID
                order.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                
                // Set order details
                order.OrderDate = DateTime.Now;
                order.TotalAmount = cart.Sum(item => item.Price * item.Quantity);
                order.OrderStatus = "Pending";
                order.PaymentStatus = "Pending";

                // Create order items from cart
                foreach (var cartItem in cart)
                {
                    // Fetch product to check/update stock
                    var product = _context.Products.Find(cartItem.ProductId);

                    if (product == null)
                    {
                         TempData["Error"] = $"Product {cartItem.ProductName} no longer exists.";
                         return RedirectToAction("Index", "Cart");
                    }

                    if (product.Stock < cartItem.Quantity)
                    {
                        TempData["Error"] = $"Insufficient stock for {cartItem.ProductName}. Only {product.Stock} left.";
                        return RedirectToAction("Index", "Cart");
                    }

                    // Decrement Stock
                    product.Stock -= cartItem.Quantity;

                    var orderItem = new OrderItem
                    {
                        ProductId = cartItem.ProductId,
                        ProductName = cartItem.ProductName,
                        Price = cartItem.Price,
                        Quantity = cartItem.Quantity,
                        Subtotal = cartItem.Price * cartItem.Quantity,
                        ImageUrl = cartItem.ImageUrl
                    };
                    
                    order.OrderItems.Add(orderItem);
                }

                // Save order to database
                _context.Orders.Add(order);
                _context.SaveChanges();

                // Clear cart
                HttpContext.Session.Remove("Cart");

                TempData["Success"] = $"Order placed successfully! Order Number: {order.OrderNumber}";
                return RedirectToAction("OrderConfirmation", new { id = order.Id });
            }

            // If validation fails, return to checkout
            var cartItems = GetCartItems();
            ViewBag.CartItems = cartItems;
            ViewBag.TotalAmount = cartItems.Sum(item => item.Price * item.Quantity);
            
            return View("Checkout", order);
        }

        // ORDER CONFIRMATION
        public IActionResult OrderConfirmation(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var order = _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
                return NotFound();
                
            // Security check: ensure user owns the order or is Admin
            if (order.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(order);
        }

        // ORDER HISTORY
        public IActionResult OrderHistory()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var orders = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.UserId == userId) // Filter by logged-in user
                .OrderByDescending(o => o.OrderDate)
                .ToList();

            return View(orders);
        }

        // ORDER DETAILS
        public IActionResult Details(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            
            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
                return NotFound();
                
            // Security check
            if (order.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(order);
        }

        // CANCEL ORDER
        [HttpPost]
        public IActionResult CancelOrder(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var order = _context.Orders.Find(id);
            
            if (order == null)
                return NotFound();
                
            // Security check
            if (order.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            // Only allow cancellation if order is pending
            if (order.OrderStatus == "Pending" || order.OrderStatus == "Processing")
            {
                order.OrderStatus = "Cancelled";
                _context.SaveChanges();
                TempData["Success"] = "Order cancelled successfully.";
            }
            else
            {
                TempData["Error"] = "This order cannot be cancelled.";
            }

            return RedirectToAction("Details", new { id = id });
        }

        // ---------------- HELPER METHODS ----------------

        private List<CartItem>? GetCartItems()
        {
            var sessionData = HttpContext.Session.GetString("Cart");
            return sessionData == null
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(sessionData);
        }
    }
}
