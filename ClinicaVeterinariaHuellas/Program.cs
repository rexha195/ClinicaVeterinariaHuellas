using ClinicaVeterinariaHuellas.Data;
using ClinicaVeterinariaHuellas.Repositories.Context;
using ClinicaVeterinariaHuellas.Repositories.Interfaces;
using ClinicaVeterinariaHuellas.Services;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = builder.Configuration.GetValue("ForwardedHeaders:ForwardLimit", 1);
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (var address in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
    {
        if (!IPAddress.TryParse(address, out var proxy))
        {
            throw new InvalidOperationException($"La dirección '{address}' configurada en ForwardedHeaders:KnownProxies no es válida.");
        }
        options.KnownProxies.Add(proxy);
    }
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No se encontró la cadena de conexión 'ConnectionStrings:DefaultConnection'.");

builder.Services.AddDbContext<HuellasDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IPropietarioRepository, PropietarioRepository>();
builder.Services.AddScoped<IPacienteRepository, PacienteRepository>();
builder.Services.AddScoped<ICitaRepository, CitaRepository>();
builder.Services.AddScoped<IExpedienteRepository, ExpedienteRepository>();
builder.Services.AddScoped<IAuditoriaRepository, AuditoriaRepository>();
builder.Services.AddScoped<IHealthRepository, HealthRepository>();
builder.Services.AddScoped<ICurrentProfileService, CurrentProfileService>();
builder.Services.AddScoped<IGoogleUserProvisioningService, GoogleUserProvisioningService>();
builder.Services.AddScoped<IReportesService, ReportesService>();
builder.Services.AddSingleton<IReportesRealtimeNotifier, ReportesRealtimeNotifier>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = builder.Environment.IsDevelopment() ? "Huellas.Auth" : "__Host-Huellas.Auth";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api") ||
                context.Request.Path.StartsWithSegments("/clinicaHub"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api") ||
                context.Request.Path.StartsWithSegments("/clinicaHub"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            var userId = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userId, out var id))
            {
                context.RejectPrincipal();
                return;
            }

            var user = await context.HttpContext.RequestServices
                .GetRequiredService<IUsuarioRepository>()
                .GetByIdAsync(id);
            if (user is null || !user.Activo)
            {
                context.RejectPrincipal();
                return;
            }

            var identity = (ClaimsIdentity)context.Principal!.Identity!;
            var currentRole = identity.FindFirst(ClaimTypes.Role)?.Value;
            if (currentRole != user.Rol)
            {
                foreach (var claim in identity.FindAll(ClaimTypes.Role).ToList())
                {
                    identity.RemoveClaim(claim);
                }
                identity.AddClaim(new Claim(ClaimTypes.Role, user.Rol));
            }

            var currentName = identity.FindFirst(ClaimTypes.Name)?.Value;
            if (currentName != user.Nombre)
            {
                var nameClaim = identity.FindFirst(ClaimTypes.Name);
                if (nameClaim is not null)
                {
                    identity.RemoveClaim(nameClaim);
                }
                identity.AddClaim(new Claim(ClaimTypes.Name, user.Nombre));
            }
        };
    })
    .AddCookie("External", options =>
    {
        options.Cookie.Name = "Huellas.External";
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(5);
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

var googleClientId = builder.Configuration["Authentication:Google:ClientId"];
var googleClientSecret = builder.Configuration["Authentication:Google:ClientSecret"];
if (!string.IsNullOrWhiteSpace(googleClientId) && !string.IsNullOrWhiteSpace(googleClientSecret))
{
    builder.Services.AddAuthentication()
        .AddGoogle("Google", options =>
        {
            options.ClientId = googleClientId;
            options.ClientSecret = googleClientSecret;
            options.SignInScheme = "External";
            options.CallbackPath = "/signin-google";
            options.SaveTokens = false;
            options.Scope.Add("openid");
            options.Scope.Add("email");
            options.Scope.Add("profile");
            options.Events.OnCreatingTicket = context =>
            {
                var userInfo = context.User;
                var verified = new[] { "verified_email", "email_verified" }.Any(propertyName =>
                    userInfo.TryGetProperty(propertyName, out var verifiedEmail) &&
                    (verifiedEmail.ValueKind == System.Text.Json.JsonValueKind.True ||
                     (verifiedEmail.ValueKind == System.Text.Json.JsonValueKind.String &&
                      string.Equals(verifiedEmail.GetString(), "true", StringComparison.OrdinalIgnoreCase))));
                if (!verified)
                {
                    var propertyNames = string.Join(", ", userInfo.EnumerateObject().Select(property => property.Name));
                    context.HttpContext.RequestServices
                        .GetRequiredService<ILoggerFactory>()
                        .CreateLogger("GoogleOAuth")
                        .LogError("Google OAuth rejected the userinfo. Properties received: {PropertyNames}", propertyNames);
                    throw new InvalidOperationException("Google debe proporcionar un correo verificado para iniciar sesión.");
                }
                return Task.CompletedTask;
            };
            options.Events.OnRemoteFailure = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("GoogleOAuth");
                if (context.Failure is not null)
                {
                    logger.LogError("Google OAuth remote failure: {FailureMessage}", context.Failure.Message);
                }
                else
                {
                    logger.LogError("Google OAuth remote failure occurred without an exception.");
                }

                context.Response.Redirect("/Account/Login?error=No+se+pudo+validar+la+cuenta+de+Google.");
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
}

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapHub<ClinicaHub>("/clinicaHub");
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
