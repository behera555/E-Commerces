using E_Commerers.Data;
using E_Commerers.Models;
using E_Commerers.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace E_Commerers.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController (ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // VIEW ALL USERS
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.ToListAsync();
            return View(users);
        }

        // EDIT USER (GET)
        public async Task<IActionResult> EditUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var model = new UserEditViewModel
            {
                Id = user.Id,
                Email = user.Email,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                City = user.City,
                State = user.State,
                PinCode = user.PinCode
            };

            return View(model);
        }

        // EDIT USER (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(UserEditViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.FindByIdAsync(model.Id);
            if (user == null) return NotFound();

            // user.Email = model.Email; // Email cannot be changed
            // user.UserName = model.Email; // Username cannot be changed
            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;
            user.Address = model.Address;
            user.City = model.City;
            user.State = model.State;
            user.PinCode = model.PinCode;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["Success"] = "User updated successfully!";
                return RedirectToAction("Users");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(model);
        }

        // BLOCK / UNBLOCK USER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleBlockUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Prevent blocking Admin OR Self
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user.Id == currentUserId)
            {
                TempData["Error"] = "You cannot block yourself!";
                return RedirectToAction("Users");
            }

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["Error"] = "Cannot block an Administrator.";
                return RedirectToAction("Users");
            }

            if (user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow)
            {
                // Unblock
                user.LockoutEnd = null;
                TempData["Success"] = "User unblocked.";
            }
            else
            {
                // Block for 100 years
                user.LockoutEnd = DateTimeOffset.UtcNow.AddYears(100);
                TempData["Success"] = "User blocked.";
            }

            await _userManager.UpdateAsync(user);
            return RedirectToAction("Users");
        }

        // DELETE USER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            // Prevent deleting Admin OR Self
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user.Id == currentUserId)
            {
                 TempData["Error"] = "You cannot delete yourself!";
                 return RedirectToAction("Users");
            }

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["Error"] = "Cannot delete an Administrator.";
                return RedirectToAction("Users");
            }

            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                TempData["Success"] = "User deleted successfully.";
            }
            else
            {
                TempData["Error"] = "Error deleting user.";
            }
            return RedirectToAction("Users");
        }

        public IActionResult Categories()
        {
            var categories = _context.Categories.ToList();
            return View(categories);
        }
        // GET
        public IActionResult CreateCategory()
        {
            return View();
        }

        // POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateCategory(Category category)
        {
            if (ModelState.IsValid)
            {
                _context.Categories.Add(category);
                _context.SaveChanges();
                return RedirectToAction("Categories");
            }
            return View(category);
        }

        // GET
        public IActionResult EditCategory(int id)
        {
            var category = _context.Categories.Find(id);
            return View(category);
        }

        // POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCategory(Category category)
        {
            if (ModelState.IsValid)
            {
                _context.Categories.Update(category);
                _context.SaveChanges();
                return RedirectToAction("Categories");
            }
            return View(category);
        }


        public IActionResult DeleteCategory(int id)
        {
            var category = _context.Categories.Find(id);
            if (category != null)
            {
                _context.Categories.Remove(category);
                _context.SaveChanges();
            }
            return RedirectToAction("Categories");
        }

        public IActionResult Products()
        {
            var products = _context.Products.Include(p => p.Category).ToList();
            return View(products);
        }
        public IActionResult CreateProduct()
        {
            ViewBag.Categories = _context.Categories.ToList();
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateProduct(Product product, IFormFile imageFile)
        {
            // Remove Category from ModelState validation since it's a navigation property
            ModelState.Remove("Category");
            // Remove optional fields from validation
            ModelState.Remove("ImageUrl");
            ModelState.Remove("imageFile"); // Image upload is optional
            
            // Handle Description - if null or empty, set to empty string for database
            if (string.IsNullOrWhiteSpace(product.Description))
            {
                product.Description = string.Empty;
            }
            
            if (ModelState.IsValid)
            {
                if (imageFile != null)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                    var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images");
                    
                    // Create the images directory if it doesn't exist
                    if (!Directory.Exists(imagesFolder))
                    {
                        Directory.CreateDirectory(imagesFolder);
                    }
                    
                    var path = Path.Combine(imagesFolder, fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        imageFile.CopyTo(stream);
                    }

                    product.ImageUrl = "/images/" + fileName;
                }

                _context.Products.Add(product);
                _context.SaveChanges();
                return RedirectToAction("Products");
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View(product);
        }
        public IActionResult EditProduct(int id)
        {
            var products = _context.Products.Find(id);
            ViewBag.Categories = _context.Categories.ToList();
            return View(products);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditProduct(Product product, IFormFile imageFile)
        {
            // Remove Category from ModelState validation since it's a navigation property
            ModelState.Remove("Category");
            // Remove optional fields from validation
            ModelState.Remove("ImageUrl");
            ModelState.Remove("imageFile"); // Image upload is optional when editing
            
            
            if (ModelState.IsValid)
            {
                var existingProduct = _context.Products.AsNoTracking()
                                        .FirstOrDefault(p => p.Id == product.Id);

                if (existingProduct == null)
                {
                    return NotFound();
                }

                // IMAGE UPDATE LOGIC
                if (imageFile != null)
                {
                    var fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                    var imagesFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images");
                    
                    // Create the images directory if it doesn't exist
                    if (!Directory.Exists(imagesFolder))
                    {
                        Directory.CreateDirectory(imagesFolder);
                    }
                    
                    var path = Path.Combine(imagesFolder, fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        imageFile.CopyTo(stream);
                    }

                    product.ImageUrl = "/images/" + fileName;
                }
                else
                {
                    // Keep old image if not changed
                    product.ImageUrl = existingProduct.ImageUrl;
                }

                _context.Products.Update(product);
                _context.SaveChanges();

                return RedirectToAction("Products");
            }

            ViewBag.Categories = _context.Categories.ToList();
            return View(product);
        }
        public IActionResult DeleteProduct(int id)
        {
            var product = _context.Products.Find(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                _context.SaveChanges();
            }
            return RedirectToAction("Products");
        }

        // ==================== ORDER MANAGEMENT ====================

        // VIEW ALL ORDERS
        public IActionResult Orders()
        {
            var orders = _context.Orders
                .Include(o => o.OrderItems)  // Load order items
                .OrderByDescending(o => o.OrderDate)
                .ToList();
            
            return View(orders);
        }

        // VIEW ORDER DETAILS
        public IActionResult OrderDetails(int id)
        {
            var order = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefault(o => o.Id == id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        // UPDATE ORDER STATUS
        [HttpPost]
        public IActionResult UpdateOrderStatus(int id, string status)
        {
            var order = _context.Orders.Find(id);
            
            if (order == null)
                return NotFound();

            order.OrderStatus = status;
            _context.SaveChanges();

            TempData["Success"] = "Order status updated successfully.";
            return RedirectToAction("OrderDetails", new { id = id });
        }

        // UPDATE PAYMENT STATUS
        [HttpPost]
        public IActionResult UpdatePaymentStatus(int id, string status)
        {
            var order = _context.Orders.Find(id);
            
            if (order == null)
                return NotFound();

            order.PaymentStatus = status;
            _context.SaveChanges();

            TempData["Success"] = "Payment status updated successfully.";
            return RedirectToAction("OrderDetails", new { id = id });
        }

    }
}
