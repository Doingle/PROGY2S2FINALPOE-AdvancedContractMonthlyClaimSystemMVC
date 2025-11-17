using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Services;

var builder = WebApplication.CreateBuilder(args);

//-------------------------------------------------------------------------------------------------------
//add services to the container for dependency injection
builder.Services.AddControllersWithViews();

//-------------------------------------------------------------------------------------------------------
//add session support with 30-minute timeout for user authentication tracking
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

//-------------------------------------------------------------------------------------------------------
//add the database context service with SQLite connection string
builder.Services.AddDbContext<ApplicationDbContext>(options => 
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

//-------------------------------------------------------------------------------------------------------
//register application services for claims processing, user authentication, invoice management, and PDF generation
builder.Services.AddScoped<AutoClaimSystem>();
builder.Services.AddScoped<AuthenticationService>();
builder.Services.AddScoped<InvoiceService>();
builder.Services.AddScoped<HtmlToPdfService>();

var app = builder.Build();

//-------------------------------------------------------------------------------------------------------
//configure the HTTP request pipeline for production and development environments
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession(); // Enable session middleware

app.UseAuthorization();

//-------------------------------------------------------------------------------------------------------
//initialize database and default users on application startup
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var authService = scope.ServiceProvider.GetRequiredService<AuthenticationService>();
    
    context.Database.EnsureCreated();
    await authService.InitializeDefaultUsersAsync();
}

//-------------------------------------------------------------------------------------------------------
//configure default routing to redirect to login page on application start
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=UserAccount}/{action=Login}/{id?}");

app.Run();

//----------------------------------------------------------------------EOF----------------------------------------------------------------------
