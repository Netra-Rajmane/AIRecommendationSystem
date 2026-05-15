using AIRecommendationSystem.Models;
using Microsoft.Data.SqlClient;

namespace AIRecommendationSystem.Data
{
    public class ProductRepository
    {
        private readonly DatabaseHelper _db;

        public ProductRepository(DatabaseHelper db) => _db = db;

        private static Product MapProduct(SqlDataReader r) => new()
        {
            ProductID   = r.GetInt32(r.GetOrdinal("ProductID")),
            Name        = r.GetString(r.GetOrdinal("Name")),
            Category    = r.GetString(r.GetOrdinal("Category")),
            Price       = r.GetDecimal(r.GetOrdinal("Price")),
            Description = r.IsDBNull(r.GetOrdinal("Description")) ? null : r.GetString(r.GetOrdinal("Description")),
            ImageURL    = r.IsDBNull(r.GetOrdinal("ImageURL")) ? null : r.GetString(r.GetOrdinal("ImageURL")),
            Stock       = r.GetInt32(r.GetOrdinal("Stock")),
            Badge       = r.IsDBNull(r.GetOrdinal("Badge")) ? null : r.GetString(r.GetOrdinal("Badge")),
            Discount    = r.GetInt32(r.GetOrdinal("Discount")),
            CreatedAt   = r.GetDateTime(r.GetOrdinal("CreatedAt"))
        };

        public List<Product> GetAll() =>
            _db.ExecuteReader("SELECT * FROM Products ORDER BY CreatedAt DESC", MapProduct);

        public Product? GetByID(int id) =>
            _db.ExecuteReaderSingle("SELECT * FROM Products WHERE ProductID = @ID",
                MapProduct, cmd => cmd.Parameters.AddWithValue("@ID", id));

        public List<Product> Search(string? query, string? category, decimal? minPrice, decimal? maxPrice)
        {
            var sql = "SELECT * FROM Products WHERE 1=1";
            if (!string.IsNullOrWhiteSpace(query))
                sql += " AND (Name LIKE @Query OR Description LIKE @Query OR Category LIKE @Query)";
            if (!string.IsNullOrWhiteSpace(category))
                sql += " AND Category = @Category";
            if (minPrice.HasValue)
                sql += " AND Price >= @MinPrice";
            if (maxPrice.HasValue)
                sql += " AND Price <= @MaxPrice";
            sql += " ORDER BY CreatedAt DESC";

            return _db.ExecuteReader(sql, MapProduct, cmd =>
            {
                if (!string.IsNullOrWhiteSpace(query))
                    cmd.Parameters.AddWithValue("@Query", $"%{query}%");
                if (!string.IsNullOrWhiteSpace(category))
                    cmd.Parameters.AddWithValue("@Category", category);
                if (minPrice.HasValue)
                    cmd.Parameters.AddWithValue("@MinPrice", minPrice.Value);
                if (maxPrice.HasValue)
                    cmd.Parameters.AddWithValue("@MaxPrice", maxPrice.Value);
            });
        }

        public List<string> GetCategories() =>
            _db.ExecuteReader("SELECT DISTINCT Category FROM Products ORDER BY Category",
                r => r.GetString(0));

        public List<Product> GetByCategory(string category, int exclude = 0, int top = 6) =>
            _db.ExecuteReader(
                "SELECT TOP (@Top) * FROM Products WHERE Category = @Cat AND ProductID <> @Exclude ORDER BY NEWID()",
                MapProduct, cmd =>
                {
                    cmd.Parameters.AddWithValue("@Cat", category);
                    cmd.Parameters.AddWithValue("@Exclude", exclude);
                    cmd.Parameters.AddWithValue("@Top", top);
                });

        /// <summary>Top-selling products by total order quantity.</summary>
        public List<Product> GetTopSelling(int top = 5) =>
            _db.ExecuteReader(
                @"SELECT TOP (@Top) p.*, ISNULL(SUM(oi.Quantity),0) AS TotalSold
                  FROM Products p
                  LEFT JOIN OrderItems oi ON p.ProductID = oi.ProductID
                  GROUP BY p.ProductID, p.Name, p.Category, p.Price, p.Description,
                           p.ImageURL, p.Stock, p.Badge, p.Discount, p.CreatedAt
                  ORDER BY TotalSold DESC",
                MapProduct, cmd => cmd.Parameters.AddWithValue("@Top", top));

        public List<Product> GetTrending(int top = 8) =>
            _db.ExecuteReader(
                "SELECT TOP (@Top) * FROM Products WHERE Badge = 'Trending' OR Badge = 'New' ORDER BY CreatedAt DESC",
                MapProduct, cmd => cmd.Parameters.AddWithValue("@Top", top));

        public List<Product> GetNewArrivals(int top = 4) =>
            _db.ExecuteReader(
                "SELECT TOP (@Top) * FROM Products ORDER BY CreatedAt DESC",
                MapProduct, cmd => cmd.Parameters.AddWithValue("@Top", top));

        /// <summary>Recommend products based on user's most purchased category.</summary>
        public List<Product> GetRecommendedForUser(int userId, int top = 6)
        {
            // Find user's top category from purchase history
            var topCategory = _db.ExecuteScalar(
                @"SELECT TOP 1 p.Category
                  FROM OrderItems oi
                  JOIN Orders o ON oi.OrderID = o.OrderID
                  JOIN Products p ON oi.ProductID = p.ProductID
                  WHERE o.UserID = @UserID
                  GROUP BY p.Category
                  ORDER BY SUM(oi.Quantity) DESC",
                cmd => cmd.Parameters.AddWithValue("@UserID", userId)) as string;

            if (string.IsNullOrEmpty(topCategory))
                return GetTopSelling(top); // fallback to popular

            // Get products from that category the user hasn't bought yet
            return _db.ExecuteReader(
                @"SELECT TOP (@Top) * FROM Products
                  WHERE Category = @Category
                  AND ProductID NOT IN (
                      SELECT DISTINCT oi.ProductID FROM OrderItems oi
                      JOIN Orders o ON oi.OrderID = o.OrderID
                      WHERE o.UserID = @UserID
                  )
                  ORDER BY NEWID()",
                MapProduct, cmd =>
                {
                    cmd.Parameters.AddWithValue("@Category", topCategory);
                    cmd.Parameters.AddWithValue("@UserID", userId);
                    cmd.Parameters.AddWithValue("@Top", top);
                });
        }

        public int Create(ProductFormViewModel vm) =>
            (int)(_db.ExecuteScalar(
                @"INSERT INTO Products (Name, Category, Price, Description, ImageURL, Stock, Badge, Discount)
                  OUTPUT INSERTED.ProductID
                  VALUES (@Name, @Category, @Price, @Description, @ImageURL, @Stock, @Badge, @Discount)",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@Name", vm.Name);
                    cmd.Parameters.AddWithValue("@Category", vm.Category);
                    cmd.Parameters.AddWithValue("@Price", vm.Price);
                    cmd.Parameters.AddWithValue("@Description", (object?)vm.Description ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ImageURL", (object?)vm.ImageURL ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Stock", vm.Stock);
                    cmd.Parameters.AddWithValue("@Badge", (object?)vm.Badge ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Discount", vm.Discount);
                }) ?? 0);

        public void Update(ProductFormViewModel vm) =>
            _db.ExecuteNonQuery(
                @"UPDATE Products SET Name=@Name, Category=@Category, Price=@Price,
                  Description=@Description, ImageURL=@ImageURL, Stock=@Stock,
                  Badge=@Badge, Discount=@Discount WHERE ProductID=@ID",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@ID", vm.ProductID);
                    cmd.Parameters.AddWithValue("@Name", vm.Name);
                    cmd.Parameters.AddWithValue("@Category", vm.Category);
                    cmd.Parameters.AddWithValue("@Price", vm.Price);
                    cmd.Parameters.AddWithValue("@Description", (object?)vm.Description ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ImageURL", (object?)vm.ImageURL ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Stock", vm.Stock);
                    cmd.Parameters.AddWithValue("@Badge", (object?)vm.Badge ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Discount", vm.Discount);
                });

        public void Delete(int id) =>
            _db.ExecuteNonQuery("DELETE FROM Products WHERE ProductID = @ID",
                cmd => cmd.Parameters.AddWithValue("@ID", id));

        public int GetTotalProducts() =>
            (int?)_db.ExecuteScalar("SELECT COUNT(1) FROM Products") ?? 0;

        // Live search for autocomplete
        public List<Product> LiveSearch(string query, int top = 5) =>
            _db.ExecuteReader(
                "SELECT TOP (@Top) * FROM Products WHERE Name LIKE @Query ORDER BY Name",
                MapProduct, cmd =>
                {
                    cmd.Parameters.AddWithValue("@Query", $"%{query}%");
                    cmd.Parameters.AddWithValue("@Top", top);
                });
    }
}
