using LedgerAPI.Services;
using LedgerAPI.Data;
using LedgerAPI.Models;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();  // serves /openapi/v1.json
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
}


DBHelper.InitiateDatabase();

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

app.MapGet("/categories", () =>
{
    var categories = CategoryService.GetAll();
    return Results.Ok(categories);
});

app.MapGet("/expenses", (int? year, int? month) => {
    if (!year.HasValue || !month.HasValue)
    {
        return Results.BadRequest("Year and month are required.");
    }
    if (year.Value < 1 || month.Value < 1 || month.Value > 12)
    {
        return Results.BadRequest("Invalid year or month.");
    }
    var expenses = ExpenseService.GetExpensesByMonth(year.Value, month.Value);
    return Results.Ok(expenses);
    
    
});

app.MapPost("/expenses", (Expense expense) =>
{
    if (expense.Amount <= 0)
    {
        return Results.BadRequest("Amount must be greater than zero.");
    }
    if (expense.Category_id <= 0)
    {
        return Results.BadRequest("Invalid category ID.");
    }
    if (!CategoryService.CheckCategoryExists(expense.Category_id))
    {
        return Results.BadRequest("Category does not exist.");
    }
    long id = ExpenseService.AddExpense(expense.Amount, expense.Category_id, expense.Date, expense.Note  );
    if (id > 0)
    {
        return Results.Created($"/expenses/{id}", new { id });
    }
    else
    {
        return Results.StatusCode(500);
    }
});

app.MapDelete("/expenses/{expenseId}", (long expenseId) =>
{
    if (expenseId <= 0)
    {
        return Results.BadRequest("Invalid expense ID.");
    }
    bool success = ExpenseService.removeExpense(expenseId);
    if (success)
    {
        return Results.NoContent();
    }
    else
    {
        return Results.NotFound($"Expense with ID {expenseId} not found.");
    }
});

app.MapGet("/summary", (int? year, int? month) =>
{
    if (!year.HasValue || !month.HasValue)
    {
        return Results.BadRequest("Year and month are required.");
    }   
    if (year.Value < 1 || month.Value < 1 || month.Value > 12)
    {
        return Results.BadRequest("Invalid year or month.");
    }
    var totals = ExpenseService.GetTotalsByCategory(year.Value, month.Value);
    var monthlyTotal = ExpenseService.GetMonthlyTotal(year.Value, month.Value);
    return Results.Ok(new { Totals = totals, MonthlyTotal = monthlyTotal });
});

app.Run();