using AIRecommendationSystem.Data;
using AIRecommendationSystem.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace AIRecommendationSystem.Controllers
{
    public class CartController : Controller
    {
        private readonly ProductRepository _products;
        private const string CartKey = "NeoShopCart";

        public CartController(ProductRepository products) => _products = products;

        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString(CartKey);
            return string.IsNullOrEmpty(json)
                ? new List<CartItem>()
                : JsonSerializer.Deserialize<List<CartItem>>(json) ?? new();
        }

        private void SaveCart(List<CartItem> cart) =>
            HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));

        // GET: /Cart
        public IActionResult Index()
        {
            var vm = new CartViewModel { Items = GetCart() };
            return View(vm);
        }

        // POST: /Cart/Add
        [HttpPost]
        public IActionResult Add(int productId, int quantity = 1)
        {
            var product = _products.GetByID(productId);
            if (product == null)
                return Json(new { success = false, message = "Product not found" });

            if (!product.IsInStock)
                return Json(new { success = false, message = "Out of stock" });

            var cart = GetCart();
            var existing = cart.FirstOrDefault(c => c.ProductID == productId);

            if (existing != null)
                existing.Quantity = Math.Min(existing.Quantity + quantity, product.Stock);
            else
                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    Name      = product.Name,
                    Price     = product.FinalPrice,
                    ImageURL  = product.ImageURL,
                    Quantity  = Math.Min(quantity, product.Stock)
                });

            SaveCart(cart);
            int totalItems = cart.Sum(c => c.Quantity);
            return Json(new { success = true, cartCount = totalItems, message = $"{product.Name} added to cart!" });
        }

        // POST: /Cart/Update
        [HttpPost]
        public IActionResult Update(int productId, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductID == productId);

            if (item != null)
            {
                if (quantity <= 0)
                    cart.Remove(item);
                else
                    item.Quantity = quantity;
            }

            SaveCart(cart);
            var vm = new CartViewModel { Items = cart };
            return Json(new
            {
                success = true,
                cartCount = vm.ItemCount,
                subtotal = vm.Subtotal.ToString("C"),
                tax = vm.Tax.ToString("C"),
                total = vm.Total.ToString("C"),
                itemSubtotal = item != null ? (item.Price * (quantity > 0 ? quantity : 0)).ToString("C") : "$0.00"
            });
        }

        // POST: /Cart/Remove
        [HttpPost]
        public IActionResult Remove(int productId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductID == productId);
            SaveCart(cart);
            var vm = new CartViewModel { Items = cart };
            return Json(new
            {
                success = true,
                cartCount = vm.ItemCount,
                subtotal = vm.Subtotal.ToString("C"),
                tax = vm.Tax.ToString("C"),
                total = vm.Total.ToString("C")
            });
        }

        // GET: /Cart/Count (for navbar badge)
        public IActionResult Count()
        {
            var count = GetCart().Sum(c => c.Quantity);
            return Json(new { count });
        }

        // GET: /Cart/DrawerData (for cart drawer AJAX)
        public IActionResult DrawerData()
        {
            var cart = GetCart();
            var vm = new CartViewModel { Items = cart };
            return Json(new
            {
                items = cart.Select(i => new
                {
                    i.ProductID,
                    i.Name,
                    i.Price,
                    i.ImageURL,
                    i.Quantity,
                    subtotal = i.Subtotal
                }),
                subtotal = vm.Subtotal,
                tax = vm.Tax,
                total = vm.Total,
                itemCount = vm.ItemCount
            });
        }

        // GET: /Cart/Checkout — requires login (filter handles redirect)
        public IActionResult Checkout()
        {
            var cart = GetCart();
            if (!cart.Any())
                return RedirectToAction("Index");

            var vm = new CheckoutViewModel { Cart = new CartViewModel { Items = cart } };
            return View(vm);
        }
    }
}
