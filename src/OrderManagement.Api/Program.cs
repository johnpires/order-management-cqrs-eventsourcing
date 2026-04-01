using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Behaviors;
using OrderManagement.Domain.Interfaces;
using OrderManagement.Infrastructure.BackgroundServices;
using OrderManagement.Infrastructure.EventSourcing;
using OrderManagement.Infrastructure.Persistence;
using OrderManagement.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Controllers & Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CQRS — MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(
        Assembly.Load("OrderManagement.Application"),
        Assembly.Load("OrderManagement.Infrastructure"));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
});

// Validation
builder.Services.AddValidatorsFromAssembly(Assembly.Load("OrderManagement.Application"));

// Databases
var connStr = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' not found.");

builder.Services.AddDbContext<WriteDbContext>(o => o.UseNpgsql(connStr));
builder.Services.AddDbContext<ReadDbContext>(o => o.UseNpgsql(connStr));

// Event Sourcing & Repositories
builder.Services.AddScoped<IEventStore, PostgresEventStore>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();

// Background Services
builder.Services.AddHostedService<OutboxWorker>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.MapControllers();

// Auto-migrate on startup (development only)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var writeDb = scope.ServiceProvider.GetRequiredService<WriteDbContext>();
    var readDb = scope.ServiceProvider.GetRequiredService<ReadDbContext>();
    await writeDb.Database.MigrateAsync();
    await readDb.Database.MigrateAsync();
}

app.Run();
