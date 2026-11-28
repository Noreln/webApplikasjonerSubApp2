using Microsoft.EntityFrameworkCore;
using StudyRoomBooking.Api.Models;
using StudyRoomBooking.Api.Repositories;
using StudyRoomBooking.Api.Services;
using StudyRoomBooking.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<RoomDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")
    ));
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IEquipmentRepository, EquipmentRepository>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
    .AddEntityFrameworkStores<RoomDbContext>();
builder.Services.AddAuthorization();

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// Create or update the databse and add example data on startup,
// so the app works without running "dotnet ef database update" by hand
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RoomDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        await db.Database.MigrateAsync();
        await SeedData.InitializeAsync(db);
        logger.LogInformation("Database migrated and seeded.");
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex, "Failed to migrate or seed the database.");
        throw;
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Homepage
app.MapGet("/", () =>
{
    return Results.Content("""
        <!DOCTYPE html>
        <html>
        <head>
            <title>Study Room Booking API</title>
            <style>
                body {
                    font-family: Arial, sans-serif;
                    background: #f4f6f9;
                    text-align: center;
                    padding: 80px 20px;
                }
                .container {
                    background: white;
                    padding: 40px;
                    border-radius: 12px;
                    max-width: 600px;
                    margin: auto;
                }
                h1 { color: #2563eb; }
                a { color: #2563eb; }
            </style>
        </head>
        <body>
            <div class="container">
                <h1>Study Room Booking</h1>
                <p>Welcome to the Study Room Booking API!</p>
                <p>Your ASP.NET 10 backend is running.</p>
                <a href="/openapi/v1.json">
                    View API documentation
                </a>
            </div>
        </body>
        </html>
        """, "text/html");
});

app.UseHttpsRedirection();

app.UseCors("ReactFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapIdentityApi<ApplicationUser>();

app.MapControllers();

app.Run();
