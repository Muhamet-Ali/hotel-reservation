using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using RezervEsnaf.Domain.Entities;
using RezervEsnaf.Application.Interfaces.Repositories;
using RezervEsnaf.Application.Interfaces.Services;
using RezervEsnaf.Infrastructure.Repositories;
using RezervEsnaf.Infrastructure.Services;
using RezervEsnaf.Infrastructure.Persistence;
using RezervEsnaf.Infrastructure.Identity;
using RezervEsnaf.Infrastructure.Options;
using RezervEsnaf.Services;
using RezervEsnaf.Localization;
using RezervEsnaf.Application.Interfaces.Payments;
using RezervEsnaf.Infrastructure.Payments.Iyzico;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services
    .AddControllersWithViews()
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (_, factory) =>
            factory.Create(typeof(SharedResource));
    });
builder.Services.AddLocalization(options =>
{
    options.ResourcesPath = "Resources";
});

var supportedCultures = new[]
{
    new CultureInfo("en-US"),
    new CultureInfo("tr-TR")
};

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services
    .AddIdentity<AppUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();



builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "__Host-Aurelia.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = true;
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/SuperAdmin"))
        {
            context.Response.Redirect("/SuperAdmin/Account/Login");
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "__Host-Aurelia.Antiforgery";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
});
builder.Services.AddScoped<IRoomTypeRepository, RoomTypeRepository>();
builder.Services.AddScoped<IRoomTypeService, RoomTypeService>();
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<IReservationRepository, ReservationRepository>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.Configure<DeepLOptions>(
    builder.Configuration.GetSection(DeepLOptions.SectionName));
builder.Services.AddScoped<ITranslationService, DeepLTranslationService>();
builder.Services.AddScoped<IRoomImageStorage, RoomImageStorage>();
builder.Services.AddOptions<IyzicoSettings>()
    .Bind(builder.Configuration.GetSection(IyzicoSettings.SectionName))
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.ApiKey), "Iyzico Sandbox ApiKey is missing.")
    .Validate(settings => !string.IsNullOrWhiteSpace(settings.SecretKey), "Iyzico Sandbox SecretKey is missing.")
    .Validate(settings => Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && string.Equals(uri.Host, "sandbox-api.iyzipay.com", StringComparison.OrdinalIgnoreCase),
        "Iyzico BaseUrl must be the HTTPS Sandbox endpoint.")
    .ValidateOnStart();
builder.Services.AddScoped<IPaymentGateway, IyzicoPaymentGateway>();


var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    await IdentityDataInitializer.SeedRolesAsync(roleManager);

    var superAdminUsername = builder.Configuration["SuperAdmin:Username"];
    var superAdminPassword = builder.Configuration["SuperAdmin:Password"];

    if (!string.IsNullOrWhiteSpace(superAdminUsername)
        && !string.IsNullOrWhiteSpace(superAdminPassword))
    {
        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<AppUser>>();

        await IdentityDataInitializer.SeedSuperAdminAsync(
            userManager,
            superAdminUsername,
            superAdminPassword);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
var contentTypeProvider = new FileExtensionContentTypeProvider();
contentTypeProvider.Mappings[".avif"] = "image/avif";

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = contentTypeProvider
});

app.UseRequestLocalization();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
