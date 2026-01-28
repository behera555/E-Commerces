using Microsoft.AspNetCore.Mvc;
using E_Commerers.Models;
using Newtonsoft.Json;

namespace E_Commerers.ViewComponents
{
    public class CartCountViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            var cartCount = GetCartItemCount();
            return View(cartCount);
        }

        private int GetCartItemCount()
        {
            var sessionData = HttpContext.Session.GetString("Cart");
            
            if (string.IsNullOrEmpty(sessionData))
                return 0;

            var cart = JsonConvert.DeserializeObject<List<CartItem>>(sessionData);
            
            // Return total quantity of all items
            return cart?.Sum(item => item.Quantity) ?? 0;
        }
    }
}
