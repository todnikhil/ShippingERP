using Microsoft.EntityFrameworkCore;
using ShippingERP.Api;
using ShippingERP.Application;
using ShippingERP.Infrastructure;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("Shipments")
    ?? "Data Source=shipments.db";
builder.Services.AddDbContext<ShipmentDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddScoped<IShipmentService, ShipmentService>();

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShipmentDbContext>();
    db.Database.EnsureCreated();
}
app.Run();
