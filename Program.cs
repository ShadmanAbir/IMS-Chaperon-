using IMS.Data;
using IMS.Mapping;
using IMS.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => 
{
    options.SignIn.RequireConfirmedAccount = false; // Changed to false for easier login
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

// Register custom services
builder.Services.AddScoped<GenericService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ProductStockService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<UnitConversionService>();
builder.Services.AddScoped<UtilityService>();
builder.Services.AddScoped<UnitManagementService>();
builder.Services.AddScoped<DashboardService>();

// Register AutoMapper
builder.Services.AddAutoMapper(typeof(MappingProfile));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication(); // Added authentication middleware
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// Create admin user
using (var scope = app.Services.CreateScope())
{
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    
    // Create admin user if it doesn't exist
    var adminEmail = "admin@ims.com";
    var adminPassword = "Admin@123";
    
    var adminUser = await userManager.FindByEmailAsync(adminEmail);
    if (adminUser == null)
    {
        var newAdminUser = new IdentityUser
        {
            UserName = "admin",
            Email = adminEmail,
            EmailConfirmed = true
        };
        
        var result = await userManager.CreateAsync(newAdminUser, adminPassword);
        if (result.Succeeded)
        {
            // Optionally assign to an "Admin" role if roles are implemented
            Console.WriteLine($"Admin user created successfully with email: {adminEmail}");
            Console.WriteLine($"Default password: {adminPassword}");
        }
        else
        {
            Console.WriteLine($"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }
    }
    else
    {
        Console.WriteLine("Admin user already exists");
    }
}

// Seed data
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await IMS.SeedData.UnitConversionSeed.SeedUnitConversionsAsync(context);
    
    // Add database seeder endpoint for testing
    app.MapGet("/seed", async (ApplicationDbContext dbContext) =>
    {
        try
        {
            var seeder = new DatabaseSeeder(dbContext);
            await seeder.SeedAsync();
            return Results.Ok("Database seeded successfully!");
        }
        catch (Exception ex)
        {
            return Results.Problem($"Seeding failed: {ex.Message}");
        }
    });
}

app.Run();