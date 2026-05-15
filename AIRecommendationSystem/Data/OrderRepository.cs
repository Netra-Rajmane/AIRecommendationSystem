using AIRecommendationSystem.Models;
using Microsoft.Data.SqlClient;

namespace AIRecommendationSystem.Data
{
    public class OrderRepository
    {
        private readonly DatabaseHelper _db;

        public OrderRepository(DatabaseHelper db) => _db = db;

        private static Order MapOrder(SqlDataReader r) => new()
        {
            OrderID     = r.GetInt32(r.GetOrdinal("OrderID")),
            UserID      = r.GetInt32(r.GetOrdinal("UserID")),
            OrderDate   = r.GetDateTime(r.GetOrdinal("OrderDate")),
            TotalAmount = r.GetDecimal(r.GetOrdinal("TotalAmount")),
            Status      = r.GetString(r.GetOrdinal("Status")),
            Address     = r.IsDBNull(r.GetOrdinal("Address")) ? null : r.GetString(r.GetOrdinal("Address")),
            UserName    = r.FieldCount > 6 && !r.IsDBNull(r.GetOrdinal("UserName"))
                            ? r.GetString(r.GetOrdinal("UserName")) : null
        };

        private static OrderItem MapItem(SqlDataReader r) => new()
        {
            OrderItemID = r.GetInt32(r.GetOrdinal("OrderItemID")),
            OrderID     = r.GetInt32(r.GetOrdinal("OrderID")),
            ProductID   = r.GetInt32(r.GetOrdinal("ProductID")),
            Quantity    = r.GetInt32(r.GetOrdinal("Quantity")),
            Price       = r.GetDecimal(r.GetOrdinal("Price")),
            ProductName = r.IsDBNull(r.GetOrdinal("ProductName")) ? null : r.GetString(r.GetOrdinal("ProductName")),
            ImageURL    = r.IsDBNull(r.GetOrdinal("ImageURL")) ? null : r.GetString(r.GetOrdinal("ImageURL"))
        };

        public int PlaceOrder(int userId, string address, List<CartItem> items)
        {
            decimal total = items.Sum(i => i.Price * i.Quantity);

            using var conn = _db.GetConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();
            try
            {
                // Insert order
                var cmd = new SqlCommand(
                    "INSERT INTO Orders (UserID, TotalAmount, Address) OUTPUT INSERTED.OrderID VALUES (@UID, @Total, @Addr)",
                    conn, tx);
                cmd.Parameters.AddWithValue("@UID", userId);
                cmd.Parameters.AddWithValue("@Total", total);
                cmd.Parameters.AddWithValue("@Addr", address);
                int orderId = (int)cmd.ExecuteScalar()!;

                // Insert items + reduce stock
                foreach (var item in items)
                {
                    var ic = new SqlCommand(
                        "INSERT INTO OrderItems (OrderID, ProductID, Quantity, Price) VALUES (@OID, @PID, @Qty, @Price)",
                        conn, tx);
                    ic.Parameters.AddWithValue("@OID", orderId);
                    ic.Parameters.AddWithValue("@PID", item.ProductID);
                    ic.Parameters.AddWithValue("@Qty", item.Quantity);
                    ic.Parameters.AddWithValue("@Price", item.Price);
                    ic.ExecuteNonQuery();

                    var sc = new SqlCommand(
                        "UPDATE Products SET Stock = Stock - @Qty WHERE ProductID = @PID AND Stock >= @Qty",
                        conn, tx);
                    sc.Parameters.AddWithValue("@Qty", item.Quantity);
                    sc.Parameters.AddWithValue("@PID", item.ProductID);
                    sc.ExecuteNonQuery();
                }

                tx.Commit();
                return orderId;
            }
            catch
            {
                tx.Rollback();
                throw;
            }
        }

        public List<Order> GetByUser(int userId)
        {
            var orders = _db.ExecuteReader(
                "SELECT *, NULL AS UserName FROM Orders WHERE UserID = @UID ORDER BY OrderDate DESC",
                MapOrder, cmd => cmd.Parameters.AddWithValue("@UID", userId));

            foreach (var o in orders)
                o.Items = GetItems(o.OrderID);

            return orders;
        }

        public Order? GetByID(int orderId)
        {
            var order = _db.ExecuteReaderSingle(
                "SELECT o.*, u.Name AS UserName FROM Orders o JOIN Users u ON o.UserID = u.UserID WHERE o.OrderID = @ID",
                MapOrder, cmd => cmd.Parameters.AddWithValue("@ID", orderId));

            if (order != null)
                order.Items = GetItems(orderId);

            return order;
        }

        public List<OrderItem> GetItems(int orderId) =>
            _db.ExecuteReader(
                @"SELECT oi.*, p.Name AS ProductName, p.ImageURL
                  FROM OrderItems oi JOIN Products p ON oi.ProductID = p.ProductID
                  WHERE oi.OrderID = @OID",
                MapItem, cmd => cmd.Parameters.AddWithValue("@OID", orderId));

        public List<Order> GetAll(int top = 50) =>
            _db.ExecuteReader(
                @"SELECT TOP (@Top) o.*, u.Name AS UserName
                  FROM Orders o JOIN Users u ON o.UserID = u.UserID
                  ORDER BY o.OrderDate DESC",
                MapOrder, cmd => cmd.Parameters.AddWithValue("@Top", top));

        public decimal GetTotalRevenue() =>
            (decimal?)_db.ExecuteScalar("SELECT ISNULL(SUM(TotalAmount),0) FROM Orders") ?? 0;

        public int GetTotalOrders() =>
            (int?)_db.ExecuteScalar("SELECT COUNT(1) FROM Orders") ?? 0;

        public void UpdateStatus(int orderId, string status) =>
            _db.ExecuteNonQuery("UPDATE Orders SET Status = @Status WHERE OrderID = @ID",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@Status", status);
                    cmd.Parameters.AddWithValue("@ID", orderId);
                });
    }
}
