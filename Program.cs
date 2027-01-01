using LedgerAPI.Services;
using LedgerAPI.Data;
using LedgerAPI.Models;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;
using Microsoft.AspNetCore.Authorization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi(options =>
{
    // Register JWT Bearer security scheme
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your JWT access token."
            };

        return Task.CompletedTask;
    });

    // Apply security only to endpoints that require authentication
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var isAnonymous = context.Description.ActionDescriptor
            .EndpointMetadata
            .OfType<IAllowAnonymous>()
            .Any();

        if (isAnonymous)
            return Task.CompletedTask;

        operation.Security ??= [];

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });

        return Task.CompletedTask;
    });
});

Env.Load();
var jwtKey = Env.GetString("JWT_SECRET");
if (string.IsNullOrEmpty(jwtKey))
{
    throw new Exception("JWT_SECRET environment variable is not set.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = DotNetEnv.Env.GetString("JWT_ISSUER"),
            ValidAudience = DotNetEnv.Env.GetString("JWT_AUDIENCE"),
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();


var app = builder.Build();

static string GenerateJwtToken(User user)
{
    var jwtKey = Env.GetString("JWT_SECRET");
    var jwtIssuer = Env.GetString("JWT_ISSUER");
    var jwtAudience = Env.GetString("JWT_AUDIENCE");
    var jwtExp = Env.GetInt("JWT_EXP", 60);

    if (string.IsNullOrEmpty(jwtKey) || string.IsNullOrEmpty(jwtIssuer) || string.IsNullOrEmpty(jwtAudience))
    {
        throw new Exception("JWT environment variables are not set.");
    }

    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Username)
    };

    var token = new JwtSecurityToken(
        issuer: jwtIssuer,
        audience: jwtAudience,
        claims: claims,
        expires: DateTime.Now.AddMinutes(jwtExp),
        signingCredentials: credentials);

    return new JwtSecurityTokenHandler().WriteToken(token);
}

app.UseAuthentication();
app.UseAuthorization();

DBHelper.InitiateDatabase();
if (app.Environment.IsDevelopment())
{
    using (var connection = DBHelper.GetConnection()) {
        DBHelper.SeedUsers(connection);
    }
    app.MapOpenApi();  // serves /openapi/v1.json
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "v1");
    });
}





app.MapPost("/login", (LoginRequest user) =>
{
    if (string.IsNullOrEmpty(user.Username) || string.IsNullOrEmpty(user.Password))
    {
        return Results.BadRequest("Username and password are required.");
    }

    bool isAuthenticated = AuthService.Login(user.Username, user.Password);
    if (!isAuthenticated)
    {
        return Results.Unauthorized();
    }

    int newId = AuthService.GetUserIdByUsername(user.Username);
    if (newId == 0)
    {
        return Results.Unauthorized();
    }
    string token = GenerateJwtToken(new User { Id = newId, Username = user.Username });
    return Results.Ok(new { Token = token });
}).AllowAnonymous();

app.MapGet("/settings/{key}", (string key, ClaimsPrincipal user) => 
{
    if (string.IsNullOrEmpty(key))
    {
        return Results.BadRequest("Key cannot be null or empty.");
    }
    string defaultValue = ""; // You can set a default value here if needed
    string value = SettingsService.GetSetting(key, defaultValue);
    return Results.Ok(value);
}).RequireAuthorization();;

app.MapGet("/categories", () =>
{
    var categories = CategoryService.GetAll();
    return Results.Ok(categories);
}).RequireAuthorization();;

app.MapGet("/expenses", (int? year, int? month, HttpContext httpContext) => {
    ClaimsPrincipal user = httpContext.User;
    if (!year.HasValue || !month.HasValue)
    {
        return Results.BadRequest("Year and month are required.");
    }
    if (year.Value < 1 || month.Value < 1 || month.Value > 12 || year.Value >= 9999)
    {
        return Results.BadRequest("Invalid year or month.");
    }
    var expenses = ExpenseService.GetExpensesByMonth(Convert.ToInt32(user.FindFirst(ClaimTypes.NameIdentifier)?.Value), year.Value, month.Value);
    return Results.Ok(expenses);
    
    
}).RequireAuthorization();;

app.MapPost("/expenses", (Expense expense, HttpContext httpContext) =>
{
    ClaimsPrincipal user = httpContext.User;
    if (expense.Amount <= 0)
    {
        return Results.BadRequest("Amount must be greater than zero.");
    }
    if (decimal.Round(expense.Amount, 2) != expense.Amount)
    {
    return Results.BadRequest("Amount can have at most 2 decimal places.");
    }
    if (expense.Category_id <= 0)
    {
        return Results.BadRequest("Invalid category ID.");
    }
    if (expense.Date == default)
    {
        return Results.BadRequest("Invalid date.");
    }
    if (!CategoryService.CheckCategoryExists(expense.Category_id))
    {
        return Results.BadRequest("Category does not exist.");
    }
    long id = ExpenseService.AddExpense(Convert.ToInt32(user.FindFirst(ClaimTypes.NameIdentifier)?.Value), expense.Amount, expense.Category_id, expense.Date, expense.Note);
    if (id > 0)
    {
        return Results.Created($"/expenses/{id}", new { id });
    }
    else
    {
        return Results.StatusCode(500);
    }
}).RequireAuthorization();;

app.MapDelete("/expenses/{expenseId}", (long expenseId, HttpContext httpContext) =>
{
    ClaimsPrincipal user = httpContext.User;
    if (expenseId <= 0)
    {
        return Results.BadRequest("Invalid expense ID.");
    }
    bool success = ExpenseService.removeExpense(Convert.ToInt32(user.FindFirst(ClaimTypes.NameIdentifier)?.Value), expenseId);
    if (success)
    {
        return Results.NoContent();
    }
    else
    {
        return Results.NotFound($"Expense with ID {expenseId} not found.");
    }
}).RequireAuthorization();;

app.MapGet("/summary", (int? year, int? month, ClaimsPrincipal user) =>
{
    if (!year.HasValue || !month.HasValue)
    {
        return Results.BadRequest("Year and month are required.");
    }   
    if (year.Value < 1 || month.Value < 1 || month.Value > 12 || year.Value >= 9999)
    {
        return Results.BadRequest("Invalid year or month.");
    }
    var totals = ExpenseService.GetTotalsByCategory(Convert.ToInt32(user.FindFirst(ClaimTypes.NameIdentifier)?.Value), year.Value, month.Value);
    var monthlyTotal = ExpenseService.GetMonthlyTotal(Convert.ToInt32(user.FindFirst(ClaimTypes.NameIdentifier)?.Value), year.Value, month.Value);
    return Results.Ok(new { Totals = totals, MonthlyTotal = monthlyTotal });
}).RequireAuthorization();;

app.Run();