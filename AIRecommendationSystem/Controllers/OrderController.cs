using AIRecommendationSystem.Data;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AIRecommendationSystem.Controllers
{
    public class OrderController : Controller
    {
        private readonly OrderRepository _orders;
        private readonly ProductRepository _products;
        private const string CartKey = "NeoShopCart";

        public OrderController(OrderRepository orders, ProductRepository products)
        {
            _orders = orders;
            _products = products;
        }

        private List<CartItem> GetCart() =>
            JsonSerializer.Deserialize<List<CartItem>>(
                HttpContext.Session.GetString(CartKey) ?? "[]") ?? new();

        // POST: /Order/Place
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Place(CheckoutViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue)
                return RedirectToAction("Login", "Auth");

            var cart = GetCart();
            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            model.Cart = new CartViewModel { Items = cart };

            if (!ModelState.IsValid)
                return View("~/Views/Cart/Checkout.cshtml", model);

            var address = $"{model.FullName}, {model.Address}, {model.City} {model.ZipCode} | Phone: {model.Phone}";

            try
            {
                int orderId = _orders.PlaceOrder(userId.Value, address, cart);
                HttpContext.Session.Remove(CartKey);
                return RedirectToAction("Success", new { id = orderId });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Order failed: " + ex.Message);
                return View("~/Views/Cart/Checkout.cshtml", model);
            }
        }

        // GET: /Order/Success/5
        public IActionResult Success(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue) return RedirectToAction("Index", "Home");

            var order = _orders.GetByID(id);
            if (order == null || order.UserID != userId.Value)
                return RedirectToAction("Index", "Home");

            return View(order);
        }
    }
}
