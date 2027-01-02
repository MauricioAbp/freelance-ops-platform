using System.Threading.RateLimiting;
using FreelanceOps.Api.Data;
using FreelanceOps.Api.Middleware;
using FreelanceOps.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using QuestPDF.Infrastructure;

QuestPDF.Settings.License = LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);
var cs = builder.Configuration.GetConnectionString("FreelanceOps");

builder.Services.AddDbContext<FreelanceOpsContext>(o => o.UseSqlServer(cs));
builder.Services.AddSingleton<DbConnectionFactory>();
builder.Services.AddScoped<ClienteService>();
builder.Services.AddScoped<ActividadService>();
builder.Services.AddScoped<CotizacionService>();
builder.Services.AddScoped<CotizacionPdfService>();
builder.Services.AddScoped<ProyectoService>();
builder.Services.AddScoped<VencimientoService>();
builder.Services.AddScoped<ReporteService>();
builder.Services.AddScoped<ServicioService>();
builder.Services.AddScoped<ProspectoService>();
builder.Services.AddScoped<AuthService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = JwtConfig.Emisor,
        ValidAudience = JwtConfig.Audiencia,
        IssuerSigningKey = JwtConfig.ObtenerClave(builder.Configuration),
        ClockSkew = TimeSpan.FromMinutes(1)
    });

// Todo exige sesión salvo lo marcado con [AllowAnonymous]
builder.Services.AddAuthorization(o =>
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

// Frena los intentos de adivinar la contraseña: 5 por minuto desde la misma IP
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.OnRejected = async (contexto, ct) =>
        await contexto.HttpContext.Response.WriteAsJsonAsync(
            new { mensaje = "Demasiados intentos. Espera un minuto." }, ct);
    o.AddPolicy("login", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    // Botón "Authorize" de Swagger
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });
    o.AddSecurityRequirement(documento => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", documento)] = []
    });
});

var app = builder.Build();

// Comando local para crear el usuario o cambiar su contraseña; no levanta el servidor
if (args is ["crear-usuario", var nombreUsuario])
{
    using var scope = app.Services.CreateScope();
    await ConsolaUsuario.EjecutarAsync(scope.ServiceProvider.GetRequiredService<AuthService>(), nombreUsuario);
    return;
}

JwtConfig.ObtenerClave(app.Configuration);   // si falta la clave, fallar al arrancar

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
app.Run();
