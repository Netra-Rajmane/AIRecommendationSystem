using AIRecommendationSystem.Data;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace AIRecommendationSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ProductRepository _products;
        private readonly UserRepository _users;

        public HomeController(ProductRepository products, UserRepository users)
        {
            _products = products;
            _users = users;
        }

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            var vm = new HomeViewModel
            {
                TrendingProducts  = _products.GetTrending(8),
                NewArrivals       = _products.GetNewArrivals(4),
                Categories        = _products.GetCategories(),
                RecommendedProducts = userId.HasValue
                    ? _products.GetRecommendedForUser(userId.Value, 6)
                    : _products.GetTopSelling(6)
            };
            return View(vm);
        }

        // Live search API endpoint
        [HttpGet]
        public IActionResult LiveSearch(string q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Length < 2)
                return Json(new List<object>());

            var results = _products.LiveSearch(q, 6).Select(p => new
            {
                p.ProductID,
                p.Name,
                p.Category,
                Price = p.FinalPrice.ToString("C"),
                p.ImageURL
            });
            return Json(results);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult NotFound404() => View("NotFound");
    }
}
