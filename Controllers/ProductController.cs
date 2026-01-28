using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using E_Commerers.Data;

public class ProductController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductController(ApplicationDbContext context)
    {
        _context = context;
    }

    // USER: PRODUCT LIST - Redirects to Home page
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Home");
    }
    public IActionResult Details(int id)
    {
        if (id == 0)
            return NotFound();

        var product = _context.Products
                              .Include(p => p.Category)
                              .FirstOrDefault(p => p.Id == id);

        if (product == null)
            return NotFound();

        return View(product);
    }

}
