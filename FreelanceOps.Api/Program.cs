using FreelanceOps.Api.Data;
using FreelanceOps.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var cs = builder.Configuration.GetConnectionString("FreelanceOps");

builder.Services.AddDbContext<FreelanceOpsContext>(o => o.UseSqlServer(cs));
builder.Services.AddSingleton<DbConnectionFactory>();
builder.Services.AddScoped<ClienteService>();
builder.Services.AddScoped<CotizacionService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();