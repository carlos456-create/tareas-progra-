using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Microsoft.Extensions.WebEncoders;
using AutoTaller.Datos;
using AutoTaller.Datos.Entidades;
using AutoTaller.Infraestructura.Correo;
using AutoTaller.Negocio.Interfaces;
using AutoTaller.Negocio.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
// En Development, builder carga User Secrets automáticamente (UserSecretsId en el .csproj).
// En otros entornos, los secretos se leen de variables de entorno (por ejemplo Smtp__Contrasena).

// ───────────── Capa de datos ─────────────
var cadenaConexion = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cadenaConexion));

// ───────────── Seguridad: ASP.NET Core Identity ─────────────
builder.Services
    .AddIdentity<UsuarioAplicacion, IdentityRole>(o =>
    {
        // Política de contraseña
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = true;
        o.Password.RequiredUniqueChars = 4;

        // Bloqueo temporal por intentos fallidos
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        o.Lockout.AllowedForNewUsers = true;

        // Correo único
        o.User.RequireUniqueEmail = true;
        o.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<ErroresIdentidadEspanol>();

// PasswordHasher de Identity: PBKDF2 (HMAC-SHA512) con sal aleatoria por usuario.
builder.Services.Configure<PasswordHasherOptions>(o =>
{
    o.CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV3;
    o.IterationCount = 100_000;
});

// Vigencia del token de recuperación de contraseña.
builder.Services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromMinutes(30));

// Validar el SecurityStamp en cada petición: cuando un admin cambia el rol o deshabilita
// una cuenta, o el usuario cierra sesión / cambia contraseña, las cookies anteriores dejan de valer al instante.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

// Cookie de autenticación
builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "AutoTaller.Auth";
    o.Cookie.HttpOnly = true;                               // JavaScript no puede leerla
    o.Cookie.SecurePolicy = CookieSecurePolicy.Always;      // solo viaja por HTTPS
    o.Cookie.SameSite = SameSiteMode.Lax;                   // mitiga CSRF entre sitios
    o.ExpireTimeSpan = TimeSpan.FromDays(7);                // vigencia de la cookie persistente ("Recordarme")
    o.SlidingExpiration = true;                             // se renueva si el usuario sigue activo
    o.LoginPath = "/Cuenta/Login";
    o.LogoutPath = "/Cuenta/Logout";
    o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
});

// Autorización: TODO requiere usuario autenticado salvo lo marcado con [AllowAnonymous].
builder.Services.AddAuthorization(o =>
{
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

// Limitar la frecuencia de envíos en login / registro / recuperación (por IP).
var peticionesPorMinuto = builder.Configuration.GetValue("Seguridad:PeticionesAutenticacionPorMinuto", 10);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("autenticacion", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "desconocida",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = peticionesPorMinuto, Window = TimeSpan.FromMinutes(1) }));
});

// ───────────── Capa de negocio ─────────────
builder.Services.Configure<OpcionesAdminInicial>(builder.Configuration.GetSection(OpcionesAdminInicial.Seccion));
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
builder.Services.AddScoped<IServicioPerfil, ServicioPerfil>();
builder.Services.AddScoped<IServicioAdministracionUsuarios, ServicioAdministracionUsuarios>();
builder.Services.AddScoped<InicializadorIdentidad>();

// ───────────── Infraestructura de correo ─────────────
builder.Services.Configure<OpcionesSmtp>(builder.Configuration.GetSection(OpcionesSmtp.Seccion));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();

// ───────────── Presentación ─────────────
// Razor sigue escapando < > " ' &; esto solo evita convertir tildes y ñ en entidades (&#xF1;).
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
builder.Services.AddControllersWithViews(o =>
{
    // Antiforgery obligatorio en todos los POST (protección CSRF).
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

var app = builder.Build();

// Inicialización controlada: migraciones + roles + administrador inicial.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<InicializadorIdentidad>().InicializarAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Estado/{0}");
app.UseHttpsRedirection();

// Cabeceras de seguridad básicas. no-referrer evita filtrar el token de recuperación a otros sitios.
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "DENY";
    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
