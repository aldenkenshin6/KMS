using KMS_Project.Models;
using KMS_Project.Services;
using KMS_Project.Services.Sessions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.SqlServer;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add HttpClient for PayMongo API calls
builder.Services.AddHttpClient();

builder.Services.AddDbContext<KMS_Context>(option =>
{
    var connection = builder.Configuration.GetConnectionString("DefaultConnection");
    option.UseSqlServer(connection);
});

// Register custom services
builder.Services.AddSingleton<KmsAltchaService>();

// Register SMS Service (using HttpClient since we are using Textbelt HTTP API)
builder.Services.AddHttpClient<ISmsService, MockSmsService>();

builder.Services.AddControllers();
//builder.Services.AddAuthentication()
//    .AddFacebook(option => {
//        option.ClientId = "939816931750296";
//        option.ClientSecret = "bd4c4081f6230226cbcb75cd8263264c";
//    });


// Add session services
builder.Services.AddDistributedMemoryCache(); // required for session storage
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // how long session lasts
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add your custom session service
builder.Services.AddScoped<KMS_Project.Services.Sessions.Session>();


builder.Services.AddHttpContextAccessor();


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Enable static files (wwwroot)
app.UseRouting();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
