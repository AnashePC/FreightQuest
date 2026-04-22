using FreightQuest.Web.Data;
using FreightQuest.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ── Services (DI registration) ────────────────────────────────────────────────
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IServiceRequestService, ServiceRequestService>();
builder.Services.AddScoped<IServiceRequestFactory, ServiceRequestFactory>();

// Strategy Pattern: inject live strategy by default
builder.Services.AddHttpClient<ExchangeRateApiStrategy>();
builder.Services.AddScoped<ICurrencyStrategy, ExchangeRateApiStrategy>();
builder.Services.AddScoped<ICurrencyService, CurrencyService>();

// Observer Pattern: register observers so they can be injected
builder.Services.AddScoped<ComplianceLogger>();
builder.Services.AddScoped<NotificationService>();

// ContractService wired with observers
builder.Services.AddScoped<IContractService>(sp =>
{
    var db = sp.GetRequiredService<AppDbContext>();
    var service = new ContractService(db);
    var logger1 = sp.GetRequiredService<ILogger<ComplianceLogger>>();
    var logger2 = sp.GetRequiredService<ILogger<NotificationService>>();

    // Attach observers at startup — new ones can be added here without
    // changing ContractService itself (Open/Closed Principle)
    service.Attach(new ComplianceLogger(logger1));
    service.Attach(new NotificationService(logger2));

    return service;
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

// ── CREATE DATABASE AUTOMATICALLY ON STARTUP ──
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    dbContext.Database.EnsureCreated();
}

// ── Middleware ────────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();