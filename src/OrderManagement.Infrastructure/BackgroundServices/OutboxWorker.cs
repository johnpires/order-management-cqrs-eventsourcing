using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Infrastructure.BackgroundServices;

public class OutboxWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxWorker> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    public OutboxWorker(IServiceScopeFactory scopeFactory, ILogger<OutboxWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxWorker started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "OutboxWorker error in processing cycle.");
            }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WriteDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var messages = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.RetryCount < 5)
            .OrderBy(m => m.OccurredAt)
            .Take(50)
            .ToListAsync(ct);

        if (!messages.Any()) return;

        _logger.LogInformation("OutboxWorker: processing {Count} pending messages.", messages.Count);

        foreach (var msg in messages)
        {
            try
            {
                var clrType = Type.GetType(msg.EventType)
                    ?? throw new InvalidOperationException($"Type {msg.EventType} not found.");

                var evt = (INotification)JsonSerializer.Deserialize(msg.EventData, clrType)!;
                await publisher.Publish(evt, ct);

                msg.ProcessedAt = DateTime.UtcNow;
                _logger.LogDebug("OutboxWorker: published {EventType} id={Id}", msg.EventType, msg.Id);
            }
            catch (Exception ex)
            {
                msg.RetryCount++;
                msg.Error = ex.Message[..Math.Min(ex.Message.Length, 500)];
                _logger.LogWarning(ex, "OutboxWorker: failed to publish {EventType} (retry {Retry})",
                    msg.EventType, msg.RetryCount);
            }

            await db.SaveChangesAsync(ct);
        }
    }
}
