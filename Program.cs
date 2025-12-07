using System.Data;
using System.Data.SqlClient;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);

// Load configuration (appsettings.json)
builder.Configuration.AddJsonFile("appsettings.json", optional: true);

// Add services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddCors();

// Build app
var app = builder.Build();

app.UseCors(policy =>
    policy.AllowAnyOrigin()
          .AllowAnyHeader()
          .AllowAnyMethod());

// Serve static files (so login.html, css, images work)
app.UseDefaultFiles();
app.UseStaticFiles();

// Simple login DTO
public record LoginRequest(string Email, string Password);

// /api/login endpoint calling dbo.usp_LoginUser in AAEPortal
app.MapPost("/api/login", async (LoginRequest login, IConfiguration config) =>
{
    var connectionString = config.GetConnectionString("AAEPortal")
        ?? "Server=DESKTOP-7D6E8BM;Database=AAEPortal;Trusted_Connection=True;TrustServerCertificate=True;";

    await using var conn = new SqlConnection(connectionString);
    await conn.OpenAsync();

    await using var cmd = new SqlCommand("dbo.usp_LoginUser", conn)
    {
        CommandType = CommandType.StoredProcedure
    };
    cmd.Parameters.AddWithValue("@Email", login.Email);
    cmd.Parameters.AddWithValue("@Password", login.Password);

    await using var reader = await cmd.ExecuteReaderAsync();
    if (!await reader.ReadAsync())
    {
        // Invalid credentials
        return Results.Unauthorized();
    }

    var userId = reader.GetInt32(reader.GetOrdinal("UserId"));
    var name = reader.GetString(reader.GetOrdinal("UserName"));

    return Results.Ok(new { userId, name });
});

app.Run();
