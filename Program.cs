using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.AspNetCore;
using VetClinicSystem.Mcp;
using VetClinicSystem.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.User.RequireUniqueEmail = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// Güvenlik damgasını her kimlik doğrulamalı istekte denetle.

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.Zero;
});

builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);
builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
    options.BearerTokenExpiration = TimeSpan.FromMinutes(30));

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ClinicAssistant", policy =>
    {
        policy.AddAuthenticationSchemes(IdentityConstants.BearerScheme);
        policy.RequireAuthenticatedUser();
        policy.RequireRole("Member");
        policy.AddRequirements(new CurrentMemberRequirement());
    });
});
builder.Services.AddScoped<IAuthorizationHandler, CurrentMemberHandler>();
builder.Services.AddScoped<ClinicHoursService>();
builder.Services.AddScoped<PetVaccineHistoryService>();
builder.Services.AddScoped<ClinicAssistantService>();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<ClinicMcpTools>();

builder.Services.AddControllersWithViews();

builder.Services.AddRazorPages();

builder.Services.AddScoped<IPetService, PetService>();

builder.Services.AddScoped<
    IVaccineRecordService,
    VaccineRecordService>();

builder.Services.AddHostedService<VaccineReminderWorker>();

builder.Services.AddScoped<
    IVeterinarianScheduleService,
    VeterinarianScheduleService>();

builder.Services.AddScoped<
    IVeterinarianEligibilityService,
    VeterinarianEligibilityService>();

builder.Services.AddScoped<
    IAppointmentBookingService,
    AppointmentBookingService>();
var app = builder.Build();

await IdentitySeeder.SeedRolesAsync(
    app.Services,
    app.Configuration["SeedAdminEmail"],
    app.Environment.IsDevelopment() ? app.Configuration["SeedAdminPassword"] : null);

// Uygulama yeniden başladığında önceki oturumların
// güvenlik damgalarını geçersiz kıl.

await IdentitySeeder.InvalidateAllUserSessionsAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

// Tarayıcı kaynaklı MCP isteklerinde Origin denetimi.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/mcp") &&
        context.Request.Headers.TryGetValue("Origin", out var origins))
    {
        var valid = origins.Count == 1 &&
            Uri.TryCreate(origins[0], UriKind.Absolute, out var origin) &&
            (origin.Scheme == "http" || origin.Scheme == "https") &&
            string.IsNullOrEmpty(origin.UserInfo) && origin.AbsolutePath == "/" &&
            string.IsNullOrEmpty(origin.Query) && string.IsNullOrEmpty(origin.Fragment) &&
            ((string.Equals(origin.Scheme, context.Request.Scheme, StringComparison.OrdinalIgnoreCase) &&
              string.Equals(origin.Authority, context.Request.Host.Value, StringComparison.OrdinalIgnoreCase)) ||
             (app.Environment.IsDevelopment() && origin.Scheme == "http" &&
              (origin.Host == "localhost" || origin.Host == "127.0.0.1") && origin.Port == 6274));
        if (!valid)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    await next(context);
});

app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp").RequireAuthorization("ClinicAssistant");

app.MapRazorPages()
    .WithStaticAssets();

app.Run();