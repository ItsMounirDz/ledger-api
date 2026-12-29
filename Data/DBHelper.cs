
using System.Data.SQLite;
namespace LedgerAPI.Data
{
    public static class DBHelper
    {

        public static void InitiateDatabase()
        {
            string dataPath = Path.Combine(AppContext.BaseDirectory, "Data", "expenses.db");
            string schemaPath = Path.Combine(AppContext.BaseDirectory, "Data", "schema.sql");
            string connectionString = $"Data Source={dataPath};Version=3;";
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                using (var command = new SQLiteCommand(File.ReadAllText(schemaPath), connection))
                {
                    command.ExecuteNonQuery();
                    SeedCatogories(connection);
                    SeedUsers(connection);
                }
            }
        }

        public static SQLiteConnection GetConnection()
        {
            string dataPath = Path.Combine(AppContext.BaseDirectory, "Data", "expenses.db");
            string connectionString = $"Data Source={dataPath};Version=3;";

            SQLiteConnection connection = new SQLiteConnection(connectionString);
            connection.Open();
            using (var command = new SQLiteCommand("PRAGMA foreign_keys = ON;", connection))
            {
                command.ExecuteNonQuery();
            }
            return connection;

        }

        public static void SeedCatogories(SQLiteConnection connection)
        {

            using (var command = new SQLiteCommand("SELECT COUNT(*) FROM categories", connection))
            {


                if (Convert.ToInt32(command.ExecuteScalar()) > 0)
                {
                    return; // Categories already seeded
                }
            }
            string[] categories = { "Food", "Transportation", "Entertainment", "Utilities", "Healthcare", "Education", "Shopping", "Travel", "Miscellaneous" };
            foreach (var category in categories)
            {
                using (var command = new SQLiteCommand("INSERT INTO categories (Name) VALUES (@name)", connection))
                {
                    command.Parameters.AddWithValue("@name", category);
                    command.ExecuteNonQuery();
                }
            }
        }

        public static void SeedUsers(SQLiteConnection connection)
        {
            using (var command = new SQLiteCommand("SELECT COUNT(*) FROM users", connection))
            {


                if (Convert.ToInt32(command.ExecuteScalar()) > 0)
                {
                    return; // Users already seeded
                }
            }
            using (var command = new SQLiteCommand("INSERT INTO users (username, password) VALUES (@username, @password)", connection))
            {
                command.Parameters.AddWithValue("@username", "admin");
                command.Parameters.AddWithValue("@password", BCrypt.Net.BCrypt.HashPassword("admin123"));
                command.ExecuteNonQuery();
            }
        }

    }
}
