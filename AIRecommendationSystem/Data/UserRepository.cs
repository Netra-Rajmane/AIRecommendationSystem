using AIRecommendationSystem.Models;
using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace AIRecommendationSystem.Data
{
    public class UserRepository
    {
        private readonly DatabaseHelper _db;

        public UserRepository(DatabaseHelper db) => _db = db;

        private static User MapUser(SqlDataReader r) => new()
        {
            UserID    = r.GetInt32(r.GetOrdinal("UserID")),
            Name      = r.GetString(r.GetOrdinal("Name")),
            Email     = r.GetString(r.GetOrdinal("Email")),
            Password  = r.GetString(r.GetOrdinal("Password")),
            Role      = r.GetString(r.GetOrdinal("Role")),
            CreatedAt = r.GetDateTime(r.GetOrdinal("CreatedAt"))
        };

        /// <summary>Hash password using SHA-256.</summary>
        public static string HashPassword(string password)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        public User? GetByEmail(string email) =>
            _db.ExecuteReaderSingle("SELECT * FROM Users WHERE Email = @Email",
                MapUser, cmd => cmd.Parameters.AddWithValue("@Email", email));

        public User? GetByID(int id) =>
            _db.ExecuteReaderSingle("SELECT * FROM Users WHERE UserID = @ID",
                MapUser, cmd => cmd.Parameters.AddWithValue("@ID", id));

        public List<User> GetAll() =>
            _db.ExecuteReader("SELECT * FROM Users ORDER BY CreatedAt DESC", MapUser);

        public bool EmailExists(string email) =>
            (int?)_db.ExecuteScalar("SELECT COUNT(1) FROM Users WHERE Email = @Email",
                cmd => cmd.Parameters.AddWithValue("@Email", email)) > 0;

        public int Register(string name, string email, string password)
        {
            var hash = HashPassword(password);
            return (int)(_db.ExecuteScalar(
                "INSERT INTO Users (Name, Email, Password, Role) OUTPUT INSERTED.UserID VALUES (@Name, @Email, @Password, 'User')",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@Name", name);
                    cmd.Parameters.AddWithValue("@Email", email);
                    cmd.Parameters.AddWithValue("@Password", hash);
                }) ?? 0);
        }

        public User? Login(string email, string password)
        {
            var hash = HashPassword(password);
            return _db.ExecuteReaderSingle(
                "SELECT * FROM Users WHERE Email = @Email AND Password = @Password",
                MapUser, cmd =>
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    cmd.Parameters.AddWithValue("@Password", hash);
                });
        }

        public int GetTotalUsers() =>
            (int?)_db.ExecuteScalar("SELECT COUNT(1) FROM Users WHERE Role = 'User'") ?? 0;
    }
}
