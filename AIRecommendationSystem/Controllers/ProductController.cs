using AIRecommendationSystem.Data;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace AIRecommendationSystem.Controllers
{
    public class ProductController : Controller
    {
        private readonly ProductRepository _products;
        private readonly WishlistRepository _wishlist;
        private readonly RecentlyViewedRepository _recentlyViewed;

        public ProductController(ProductRepository products, WishlistRepository wishlist,
            RecentlyViewedRepository recentlyViewed)
        {
            _products = products;
            _wishlist = wishlist;
            _recentlyViewed = recentlyViewed;
        }

        // GET: /Product
        public IActionResult Index(string? q, string? category, decimal? minPrice, decimal? maxPrice)
        {
            var vm = new ProductListViewModel
            {
                Products         = _products.Search(q, category, minPrice, maxPrice),
                Categories       = _products.GetCategories(),
                SelectedCategory = category,
                SearchQuery      = q,
                MinPrice         = minPrice,
                MaxPrice         = maxPrice
            };
            return View(vm);
        }

        // GET: /Product/Detail/5
        public IActionResult Detail(int id)
        {
            var product = _products.GetByID(id);
            if (product == null) return NotFound();

            var userId = HttpContext.Session.GetInt32("UserID");

            // Track recently viewed
            if (userId.HasValue)
                _recentlyViewed.Track(userId.Value, id);

            var vm = new ProductDetailViewModel
            {
                Product     = product,
                Recommended = _products.GetByCategory(product.Category, exclude: id, top: 4),
                IsInWishlist = userId.HasValue && _wishlist.IsInWishlist(userId.Value, id)
            };
            return View(vm);
        }

        // POST: /Product/ToggleWishlist
        [HttpPost]
        public IActionResult ToggleWishlist(int productId)
        {
            var userId = HttpContext.Session.GetInt32("UserID");
            if (!userId.HasValue)
                return Json(new { success = false, message = "Please login first" });

            _wishlist.Toggle(userId.Value, productId);
            bool isNow = _wishlist.IsInWishlist(userId.Value, productId);
            return Json(new { success = true, inWishlist = isNow });
        }
    }
}
