using AIRecommendationSystem.Models;
using Microsoft.Data.SqlClient;

namespace AIRecommendationSystem.Data
{
    public class WishlistRepository
    {
        private readonly DatabaseHelper _db;

        public WishlistRepository(DatabaseHelper db) => _db = db;

        public List<Product> GetByUser(int userId) =>
            _db.ExecuteReader(
                @"SELECT p.* FROM Wishlist w JOIN Products p ON w.ProductID = p.ProductID
                  WHERE w.UserID = @UID ORDER BY w.AddedAt DESC",
                r => new Product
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
                },
                cmd => cmd.Parameters.AddWithValue("@UID", userId));

        public bool IsInWishlist(int userId, int productId) =>
            (int?)_db.ExecuteScalar(
                "SELECT COUNT(1) FROM Wishlist WHERE UserID = @UID AND ProductID = @PID",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@UID", userId);
                    cmd.Parameters.AddWithValue("@PID", productId);
                }) > 0;

        public void Toggle(int userId, int productId)
        {
            if (IsInWishlist(userId, productId))
                _db.ExecuteNonQuery("DELETE FROM Wishlist WHERE UserID = @UID AND ProductID = @PID",
                    cmd =>
                    {
                        cmd.Parameters.AddWithValue("@UID", userId);
                        cmd.Parameters.AddWithValue("@PID", productId);
                    });
            else
                _db.ExecuteNonQuery("INSERT INTO Wishlist (UserID, ProductID) VALUES (@UID, @PID)",
                    cmd =>
                    {
                        cmd.Parameters.AddWithValue("@UID", userId);
                        cmd.Parameters.AddWithValue("@PID", productId);
                    });
        }
    }
}
