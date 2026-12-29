
using System.Data.SQLite;
using LedgerAPI.Data;
using LedgerAPI.Models;
namespace LedgerAPI.Services
{
    public class ExpenseService
    {
        public static long AddExpense(int uid,decimal amount, int categoryId, DateTime date, string? note)
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("INSERT INTO expenses (user_id, amount, category_id, date, note) VALUES (@uid, @amount, @categoryId, @date, @note) RETURNING id", connection))
                {
                    long cents = checked((long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero));
                    command.Parameters.AddWithValue("@uid", uid);
                    command.Parameters.AddWithValue("@amount", cents);
                    command.Parameters.AddWithValue("@categoryId", categoryId);
                    command.Parameters.AddWithValue("@date", date.ToString("yyyy-MM-dd"));
                    command.Parameters.AddWithValue("@note", note);
                    int newId = Convert.ToInt32(command.ExecuteScalar());
                    return newId;
                }
            }
        }

        public static bool removeExpense(int uid, long expenseId)
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("DELETE FROM expenses WHERE id = @expenseId AND user_id = @uid", connection))
                {
                    command.Parameters.AddWithValue("@expenseId", expenseId);
                    command.Parameters.AddWithValue("@uid", uid);
                    int rowsAffected = command.ExecuteNonQuery();
                    return rowsAffected > 0;
                }
            }
        }

        public static List<Expense> GetExpensesByMonth(int uid,int year, int month)
        {
            using (var connection = DBHelper.GetConnection())
            {
                string start = new DateTime(year, month, 1).ToString("yyyy-MM-dd");
                string end = new DateTime(year, month, 1).AddMonths(1).ToString("yyyy-MM-dd");
                using (var command = new SQLiteCommand("SELECT * FROM expenses WHERE user_id = @uid AND date >= @start AND date < @end ORDER BY date DESC", connection))
                {
                    command.Parameters.AddWithValue("@uid", uid);
                    command.Parameters.AddWithValue("@start", start);
                    command.Parameters.AddWithValue("@end", end);
                    using (var reader = command.ExecuteReader())
                    {
                        List<Expense> expenses = new List<Expense>();
                        while (reader.Read())
                        {
                            Expense expense = new Expense
                            {
                                
                                Id = Convert.ToInt64(reader["id"]),
                                Amount = Convert.ToInt64(reader["amount"]) / 100m,
                                Category_id = Convert.ToInt32(reader["category_id"]),
                                Date = DateTime.Parse(Convert.ToString(reader["date"])!),
                                Note = Convert.ToString(reader["note"])
                            };
                            expenses.Add(expense);
                        }
                        return expenses;
                    }
                }
            }
        }

        public static Dictionary<string, decimal> GetTotalsByCategory(int uid, int year, int month)
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("SELECT c.name, SUM(e.amount) FROM expenses e JOIN categories c ON c.id = e.category_id WHERE e.user_id = @uid AND e.date >= @start AND e.date < @end GROUP BY c.name", connection))
                {
                    command.Parameters.AddWithValue("@uid", uid);
                    string start = new DateTime(year, month, 1).ToString("yyyy-MM-dd");
                    string end = new DateTime(year, month, 1).AddMonths(1).ToString("yyyy-MM-dd");
                    command.Parameters.AddWithValue("@start", start);
                    command.Parameters.AddWithValue("@end", end);
                    using (var reader = command.ExecuteReader())
                    {
                        Dictionary<string, decimal> totals = new Dictionary<string, decimal>();
                        while (reader.Read())
                        {
                            string categoryName = Convert.ToString(reader[0])!;
                            decimal totalAmount = Convert.ToInt64(reader[1]) / 100m;
                            totals[categoryName] = totalAmount;
                        }
                        return totals;
                    }
                }
            }
        }
        
        public static decimal GetMonthlyTotal(int uid,int year,int month)
        {
            using ( var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("SELECT SUM(amount) FROM expenses WHERE user_id = @uid AND date >= @start AND date < @end", connection))
                {
                    command.Parameters.AddWithValue("@uid", uid);
                    string start = new DateTime(year, month, 1).ToString("yyyy-MM-dd");
                    string end = new DateTime(year, month, 1).AddMonths(1).ToString("yyyy-MM-dd");
                    command.Parameters.AddWithValue("@start", start);
                    command.Parameters.AddWithValue("@end", end);
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            decimal totalAmount = reader.IsDBNull(0) ? 0 : Convert.ToInt64(reader[0]) / 100m;
                            return totalAmount;
                        }
                        else
                        {
                            return 0;
                        }
                    }
                }
            }
        }

    }
}
