
using System.Data.SQLite;
using LedgerAPI.Data;

namespace LedgerAPI.Services
{
    internal class AuthService
    {
        public static bool Login(string username,string password)
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("SELECT password from users WHERE username = @username", connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    using ( var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            return false; // User not found
                        }
                        string userPassword = Convert.ToString(reader["password"])!;
                        return BCrypt.Net.BCrypt.Verify(password, userPassword);
                    }
                }
            }
        }

        public static int GetUserIdByUsername(string username)
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("SELECT id from users WHERE username = @username", connection))
                {
                    command.Parameters.AddWithValue("@username", username);
                    using (var reader = command.ExecuteReader())
                    {
                        if (!reader.Read())
                        {
                            return 0; // User not found
                        }
                        return Convert.ToInt32(reader["id"]);
                    }
                }
            }
        }
    }
}
