using AIRecommendationSystem.Data;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;

namespace AIRecommendationSystem.Controllers
{
    // All actions protected by global SessionAuthFilter — Admin role enforced there too
    public class AdminController : Controller
    {
        private readonly UserRepository _users;
        private readonly ProductRepository _products;
        private readonly OrderRepository _orders;

        public AdminController(UserRepository users, ProductRepository products, OrderRepository orders)
        {
            _users = users;
            _products = products;
            _orders = orders;
        }

        public IActionResult Dashboard()
        {
            var vm = new AdminDashboardViewModel
            {
                TotalUsers    = _users.GetTotalUsers(),
                TotalOrders   = _orders.GetTotalOrders(),
                TotalRevenue  = _orders.GetTotalRevenue(),
                TotalProducts = _products.GetTotalProducts(),
                TopProducts   = _products.GetTopSelling(5),
                RecentOrders  = _orders.GetAll(10)
            };
            return View(vm);
        }

        public IActionResult Products() => View(_products.GetAll());

        public IActionResult CreateProduct() => View(new ProductFormViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult CreateProduct(ProductFormViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            _products.Create(model);
            TempData["Toast"] = "Product created successfully!";
            return RedirectToAction("Products");
        }

        public IActionResult EditProduct(int id)
        {
            var product = _products.GetByID(id);
            if (product == null) return NotFound();
            return View(new ProductFormViewModel
            {
                ProductID   = product.ProductID,
                Name        = product.Name,
                Category    = product.Category,
                Price       = product.Price,
                Description = product.Description,
                ImageURL    = product.ImageURL,
                Stock       = product.Stock,
                Badge       = product.Badge,
                Discount    = product.Discount
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult EditProduct(ProductFormViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            _products.Update(model);
            TempData["Toast"] = "Product updated successfully!";
            return RedirectToAction("Products");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult DeleteProduct(int id)
        {
            _products.Delete(id);
            TempData["Toast"] = "Product deleted.";
            return RedirectToAction("Products");
        }

        public IActionResult Users() => View(_users.GetAll());

        public IActionResult Orders() => View(_orders.GetAll(100));

        [HttpPost]
        public IActionResult UpdateOrderStatus(int orderId, string status)
        {
            _orders.UpdateStatus(orderId, status);
            return Json(new { success = true });
        }
    }
}
