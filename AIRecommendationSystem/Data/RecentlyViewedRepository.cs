using AIRecommendationSystem.Models;
using Microsoft.Data.SqlClient;

namespace AIRecommendationSystem.Data
{
    public class RecentlyViewedRepository
    {
        private readonly DatabaseHelper _db;

        public RecentlyViewedRepository(DatabaseHelper db) => _db = db;

        public void Track(int userId, int productId)
        {
            // Remove old entry if exists, then insert fresh (keeps list clean)
            _db.ExecuteNonQuery(
                "DELETE FROM RecentlyViewed WHERE UserID = @UID AND ProductID = @PID",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@UID", userId);
                    cmd.Parameters.AddWithValue("@PID", productId);
                });

            _db.ExecuteNonQuery(
                "INSERT INTO RecentlyViewed (UserID, ProductID) VALUES (@UID, @PID)",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@UID", userId);
                    cmd.Parameters.AddWithValue("@PID", productId);
                });

            // Keep only last 10 per user
            _db.ExecuteNonQuery(
                @"DELETE FROM RecentlyViewed WHERE ViewID NOT IN (
                    SELECT TOP 10 ViewID FROM RecentlyViewed WHERE UserID = @UID ORDER BY ViewedAt DESC
                  ) AND UserID = @UID",
                cmd => cmd.Parameters.AddWithValue("@UID", userId));
        }

        public List<Product> GetByUser(int userId, int top = 6) =>
            _db.ExecuteReader(
                @"SELECT TOP (@Top) p.* FROM RecentlyViewed rv
                  JOIN Products p ON rv.ProductID = p.ProductID
                  WHERE rv.UserID = @UID ORDER BY rv.ViewedAt DESC",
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
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@UID", userId);
                    cmd.Parameters.AddWithValue("@Top", top);
                });
    }
}
