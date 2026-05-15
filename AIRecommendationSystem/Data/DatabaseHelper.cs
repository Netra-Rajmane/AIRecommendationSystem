using Microsoft.Data.SqlClient;

namespace AIRecommendationSystem.Data
{
    /// <summary>
    /// Central ADO.NET helper — provides connection factory and safe execution wrappers.
    /// </summary>
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
        }

        public SqlConnection GetConnection() => new SqlConnection(_connectionString);

        /// <summary>Execute a non-query (INSERT/UPDATE/DELETE) and return rows affected.</summary>
        public int ExecuteNonQuery(string sql, Action<SqlCommand>? paramBuilder = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            paramBuilder?.Invoke(cmd);
            return cmd.ExecuteNonQuery();
        }

        /// <summary>Execute a scalar query and return the first column of the first row.</summary>
        public object? ExecuteScalar(string sql, Action<SqlCommand>? paramBuilder = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            paramBuilder?.Invoke(cmd);
            return cmd.ExecuteScalar();
        }

        /// <summary>Execute a query and map each row via the provided mapper function.</summary>
        public List<T> ExecuteReader<T>(string sql, Func<SqlDataReader, T> mapper,
            Action<SqlCommand>? paramBuilder = null)
        {
            var results = new List<T>();
            using var conn = GetConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            paramBuilder?.Invoke(cmd);
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                results.Add(mapper(reader));
            return results;
        }

        /// <summary>Execute a query and return the first mapped row, or default.</summary>
        public T? ExecuteReaderSingle<T>(string sql, Func<SqlDataReader, T> mapper,
            Action<SqlCommand>? paramBuilder = null)
        {
            using var conn = GetConnection();
            conn.Open();
            using var cmd = new SqlCommand(sql, conn);
            paramBuilder?.Invoke(cmd);
            using var reader = cmd.ExecuteReader();
            return reader.Read() ? mapper(reader) : default;
        }
    }
}
