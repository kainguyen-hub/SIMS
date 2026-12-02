using Microsoft.AspNetCore.Authentication.Cookies;
using SIMS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("SimsDb")
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__SimsDb")
    ?? throw new InvalidOperationException("ConnectionStrings__SimsDb is required.");

builder.Services.AddInfrastructure(connectionString, builder.Configuration);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Students", "LecturerOrAdmin");
    options.Conventions.AuthorizeFolder("/Courses", "LecturerOrAdmin");
});
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
    options.AddPolicy("LecturerOrAdmin", p => p.RequireRole("Lecturer", "Admin"));
    options.AddPolicy("StudentOnly", p => p.RequireRole("Student"));
});
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "SIMS.Auth";
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

await SeedData.InitializeAsync(app.Services, builder.Configuration);

app.Run();

public partial class Program { }
