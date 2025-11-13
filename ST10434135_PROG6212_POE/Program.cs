using Microsoft.EntityFrameworkCore;
using ST10434135_PROG6212_POE.Data;
using ST10434135_PROG6212_POE.Services;

var builder = WebApplication.CreateBuilder(args);

//add services to the container.
builder.Services.AddControllersWithViews();

//add the database context service to builder's dependency injection container
builder.Services.AddDbContext<ApplicationDbContext>(options => 
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

//register the simple claim validator service
builder.Services.AddScoped<SimpleClaimValidator>();

var app = builder.Build();

//configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    //the default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

//made the default route to the login page instead of the home page
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=UserAccount}/{action=Login}/{id?}");

app.Run();
