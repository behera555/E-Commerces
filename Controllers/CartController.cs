using Microsoft.AspNetCore.Mvc;
using E_Commerers.Data;
using E_Commerers.Models;
using Newtonsoft.Json;

namespace E_Commerers.Controllers
{
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // VIEW CART
        public IActionResult Index()
        {
            var cart = GetCartItems();
            return View(cart);
        }

        // ADD TO CART
        [HttpPost]
        public IActionResult AddToCart(int productId, int quantity = 1)
        {
            var product = _context.Products.FirstOrDefault(p => p.Id == productId);
            if (product == null)
                return NotFound();

            var cart = GetCartItems();
            var existingItem = cart.FirstOrDefault(c => c.ProductId == productId);
            
            // Check Stock
            int currentQtyInCart = existingItem?.Quantity ?? 0;
            if (currentQtyInCart + quantity > product.Stock)
            {
                TempData["Error"] = $"Sorry, only {product.Stock} items left in stock!";
                return RedirectToAction("Index"); // Redirect to Cart or Home? Usually staying on page is better but for now Cart or Referer
            }

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = quantity,
                    ImageUrl = product.ImageUrl
                });
            }

            SaveCartItems(cart);
            
            // Helpful message
            TempData["Success"] = "Item added to cart!";
            return RedirectToAction("Index"); // or return Redirect(Request.Headers["Referer"].ToString());
        }

        // UPDATE QUANTITY
        [HttpPost]
        public IActionResult UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);
            var product = _context.Products.FirstOrDefault(p => p.Id == productId);

            if (item != null && quantity > 0 && product != null)
            {
                if (quantity > product.Stock)
                {
                    TempData["Error"] = $"Sorry, we only have {product.Stock} of {product.Name} in stock.";
                }
                else
                {
                    item.Quantity = quantity;
                    SaveCartItems(cart);
                }
            }

            return RedirectToAction("Index");
        }

        // REMOVE ITEM
        public IActionResult Remove(int productId)
        {
            var cart = GetCartItems();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);

            if (item != null)
            {
                cart.Remove(item);
                SaveCartItems(cart);
            }

            return RedirectToAction("Index");
        }

        // ---------------- HELPER METHODS ----------------

        private List<CartItem>? GetCartItems()
        {
            var sessionData = HttpContext.Session.GetString("Cart");
            return sessionData == null
                ? new List<CartItem>()
                : JsonConvert.DeserializeObject<List<CartItem>>(sessionData);
        }

        private void SaveCartItems(List<CartItem> cart)
        {
            HttpContext.Session.SetString("Cart",
                JsonConvert.SerializeObject(cart));
        }
    }
}
