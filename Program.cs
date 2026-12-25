using LedgerAPI.Services;
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();


app.MapGet("/settings/{key}", (string key) => 
{
    if (string.IsNullOrEmpty(key))
    {
        return Results.BadRequest("Key cannot be null or empty.");
    }
    string defaultValue = ""; // You can set a default value here if needed
    string value = SettingsService.GetSetting(key, defaultValue);
    return Results.Ok(value);
});

app.MapGet("/categories", (int? year, int? month) =>
{
    if (!year.HasValue || !month.HasValue)
    {
        return Results.Ok(CategoryService.GetAll());
    }else {
    if (year < 1 || month < 1 || month > 12)
    {
        return Results.BadRequest("Invalid year or month.");
    }
    var expenses = ExpenseService.GetExpensesByMonth(Convert.ToInt32(year), Convert.ToInt32(month));
    return Results.Ok(expenses);
    }
});

app.MapPost("/expenses", static (decimal amount, int categoryId, DateTime date, string note) =>
{
    if (amount <= 0)
    {
        return Results.BadRequest("Amount must be greater than zero.");
    }
    if (categoryId <= 0)
    {
        return Results.BadRequest("Invalid category ID.");
    }
    if (!CategoryService.CheckCategoryExists(categoryId))
    {
        return Results.BadRequest("Category does not exist.");
    }
    long id = ExpenseService.AddExpense(amount, categoryId, date, note);
    if (id > 0)
    {
        return Results.Created($"Expense added successfully with ID: {id}", id);
    }
    else
    {
        return Results.StatusCode(500);
    }
});

app.Run();