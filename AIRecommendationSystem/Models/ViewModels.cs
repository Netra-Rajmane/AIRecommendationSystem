using System.ComponentModel.DataAnnotations;

namespace AIRecommendationSystem.Models
{
    // Auth ViewModels
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Name is required")]
        [StringLength(100, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [MinLength(6, ErrorMessage = "Password must be at least 6 characters")]
        [RegularExpression(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{6,}$",
            ErrorMessage = "Password must contain uppercase, lowercase, and a number")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password")]
        [Compare("Password", ErrorMessage = "Passwords do not match")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // Product ViewModels
    public class ProductListViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<string> Categories { get; set; } = new();
        public string? SelectedCategory { get; set; }
        public string? SearchQuery { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
    }

    public class ProductDetailViewModel
    {
        public Product Product { get; set; } = new();
        public List<Product> Recommended { get; set; } = new();
        public bool IsInWishlist { get; set; }
    }

    // Home ViewModel
    public class HomeViewModel
    {
        public List<Product> TrendingProducts { get; set; } = new();
        public List<Product> RecommendedProducts { get; set; } = new();
        public List<Product> NewArrivals { get; set; } = new();
        public List<string> Categories { get; set; } = new();
    }

    // Cart ViewModel
    public class CartViewModel
    {
        public List<CartItem> Items { get; set; } = new();
        public decimal Subtotal => Items.Sum(i => i.Subtotal);
        public decimal Tax => Subtotal * 0.08m;
        public decimal Total => Subtotal + Tax;
        public int ItemCount => Items.Sum(i => i.Quantity);
    }

    // Checkout ViewModel
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Full name is required")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Address is required")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "ZIP code is required")]
        public string ZipCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone is required")]
        [Phone]
        public string Phone { get; set; } = string.Empty;

        public CartViewModel Cart { get; set; } = new();
    }

    // Dashboard ViewModel
    public class DashboardViewModel
    {
        public User User { get; set; } = new();
        public List<Order> Orders { get; set; } = new();
        public List<Product> Recommended { get; set; } = new();
        public List<Product> RecentlyViewed { get; set; } = new();
        public List<Product> Wishlist { get; set; } = new();
    }

    // Admin ViewModels
    public class AdminDashboardViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalProducts { get; set; }
        public List<Product> TopProducts { get; set; } = new();
        public List<Order> RecentOrders { get; set; } = new();
    }

    public class ProductFormViewModel
    {
        public int ProductID { get; set; }

        [Required(ErrorMessage = "Product name is required")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category is required")]
        public string Category { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required")]
        [Range(0.01, 99999.99, ErrorMessage = "Price must be between 0.01 and 99999.99")]
        public decimal Price { get; set; }

        public string? Description { get; set; }
        public string? ImageURL { get; set; }

        [Range(0, 10000)]
        public int Stock { get; set; }

        public string? Badge { get; set; }

        [Range(0, 100)]
        public int Discount { get; set; }
    }
}
