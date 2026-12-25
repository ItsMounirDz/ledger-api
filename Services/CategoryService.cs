
using System.Data.SQLite;
using LedgerAPI.Models;
using LedgerAPI.Data;

namespace LedgerAPI.Services
{
    public class CategoryService
    {
        public static List<Category> GetAll()
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("SELECT * FROM categories", connection))
                {
                    using (var reader = command.ExecuteReader())
                    {
                        List<Category> categories = new List<Category>();
                        while (reader.Read())
                        {
                            Category category = new Category
                            {
                                Id = Convert.ToInt64(reader["id"]),
                                Name = Convert.ToString(reader["name"])!
                            };
                            categories.Add(category);
                        }
                        return categories;
                    }
                }
            }
        }

        public static bool CheckCategoryExists(int categoryId)
        {
            using (var connection = DBHelper.GetConnection())
            {
                using (var command = new SQLiteCommand("SELECT COUNT(*) FROM categories WHERE id = @categoryId", connection))
                {
                    command.Parameters.AddWithValue("@categoryId", categoryId);
                    int count = Convert.ToInt32(command.ExecuteScalar());
                    return count > 0;
                }
            }
        }
    }
}
