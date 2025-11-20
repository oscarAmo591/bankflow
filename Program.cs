using BankFlow.Data;
using BankFlow.Models;
using BankFlow.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register MenuService
builder.Services.AddScoped<IMenuService, MenuService>();

// For accessing services in views
builder.Services.AddHttpContextAccessor();

// Add session configuration
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = "BankFlow.Session";
});

// Add authentication with cookie scheme - UPDATED CONFIGURATION
builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultSignOutScheme = CookieAuthenticationDefaults.AuthenticationScheme;
})
.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.Cookie.Name = "BankFlow.Auth";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout"; // This handles GET requests
    options.AccessDeniedPath = "/Account/AccessDenied";

    // Custom events to handle logout redirect
    options.Events = new CookieAuthenticationEvents
    {
        OnSigningOut = async context =>
        {
            // Clear session on sign out
            context.HttpContext.Session.Clear();
        },
        OnRedirectToLogout = context =>
        {
            // Custom redirect after logout
            context.Response.Redirect("/Home/Index");
            return Task.CompletedTask;
        }
    };
});

// Add authorization
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAuthenticated", policy =>
    {
        policy.RequireAuthenticatedUser();
    });
});

// Configure logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddFilter("Microsoft", LogLevel.Warning);
builder.Logging.AddFilter("System", LogLevel.Warning);
builder.Logging.AddFilter("BankFlow", LogLevel.Information);

// Database configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    object value = options.UseSqlServer(connectionString, sqlServerOptions =>
    {
        sqlServerOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null);
    });
});

// Register services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<LegacyPasswordService>();
builder.Services.AddScoped<IMenuService, MenuService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
var app = builder.Build();

// Test database connection on startup
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        var canConnect = await context.Database.CanConnectAsync();
        logger.LogInformation("Database connection test: {Result}", canConnect ? "SUCCESS" : "FAILED");

        if (canConnect)
        {
            var usersCount = await context.Users.CountAsync();
            logger.LogInformation("Database contains {Count} users", usersCount);

            // Log user details for debugging - USING ONLY DATABASE FIELDS
            var users = await context.Users
                .OrderBy(u => u.Id)
                .Take(5)
                .ToListAsync();

            foreach (var user in users)
            {
                logger.LogInformation("User: {Username}, Status: {UserStat}, Created: {CreateDate}",
                    user.UserName, user.UserStat, user.CreateDate);
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Failed to connect to database on startup");
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Add authentication & authorization middleware - CORRECT ORDER
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Additional routes for common pages
app.MapControllerRoute(
    name: "dashboard",
    pattern: "dashboard",
    defaults: new { controller = "Home", action = "Dashboard" });

app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{action=Users}",
    defaults: new { controller = "Admin" });

app.MapControllerRoute(
    name: "login",
    pattern: "login",
    defaults: new { controller = "Account", action = "Login" });

app.MapControllerRoute(
    name: "logout",
    pattern: "logout",
    defaults: new { controller = "Account", action = "Logout" });
app.MapControllerRoute(
    name: "admin",
    pattern: "admin/{action=Index}",
    defaults: new { controller = "Admin" });

app.MapControllerRoute(
    name: "admin-users",
    pattern: "admin/users",
    defaults: new { controller = "Admin", action = "Index" });

app.Run();