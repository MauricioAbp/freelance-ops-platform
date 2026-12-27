using FreelanceOps.Api.Data;
using FreelanceOps.Api.Middleware;
using FreelanceOps.Api.Services;
using Microsoft.EntityFrameworkCore;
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
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
