namespace AIRecommendationSystem.Models
{
    public class Product
    {
        public int ProductID { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? Description { get; set; }
        public string? ImageURL { get; set; }
        public int Stock { get; set; }
        public string? Badge { get; set; }
        public int Discount { get; set; }
        public DateTime CreatedAt { get; set; }

        // Computed
        public decimal FinalPrice => Discount > 0 ? Price * (1 - Discount / 100m) : Price;
        public bool IsInStock => Stock > 0;
    }
}
