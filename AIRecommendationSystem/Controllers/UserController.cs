using AIRecommendationSystem.Data;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace AIRecommendationSystem.Controllers
{
    // Protected by global SessionAuthFilter
    public class UserController : Controller
    {
        private readonly UserRepository _users;
        private readonly OrderRepository _orders;
        private readonly ProductRepository _products;
        private readonly WishlistRepository _wishlist;
        private readonly RecentlyViewedRepository _recentlyViewed;

        public UserController(UserRepository users, OrderRepository orders,
            ProductRepository products, WishlistRepository wishlist,
            RecentlyViewedRepository recentlyViewed)
        {
            _users = users;
            _orders = orders;
            _products = products;
            _wishlist = wishlist;
            _recentlyViewed = recentlyViewed;
        }

        public IActionResult Dashboard()
        {
            int userId = HttpContext.Session.GetInt32("UserID")!.Value;
            var user = _users.GetByID(userId);
            if (user == null)
            {
                HttpContext.Session.Clear();
                return RedirectToAction("Login", "Auth");
            }

            var vm = new DashboardViewModel
            {
                User           = user,
                Orders         = _orders.GetByUser(userId),
                Recommended    = _products.GetRecommendedForUser(userId, 6),
                RecentlyViewed = _recentlyViewed.GetByUser(userId, 6),
                Wishlist       = _wishlist.GetByUser(userId)
            };
            return View(vm);
        }
    }
}
