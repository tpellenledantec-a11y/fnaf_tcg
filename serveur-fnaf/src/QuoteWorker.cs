using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CartesAutomobiles.Api;

public sealed class QuoteWorker(MarketStore store, IHubContext<MarketHub> hub, IConfiguration configuration, ILogger<QuoteWorker> logger) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		int num = Math.Clamp(configuration.GetValue("Market:QuoteIntervalSeconds", 10), 2, 300);
		using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(num));
		while (await timer.WaitForNextTickAsync(stoppingToken))
		{
			try
			{
				await hub.PublishAsync(store.Tick());
			}
			catch (Exception exception)
			{
				logger.LogError(exception, "Market tick failed for group {Group}", store.Group);
			}
		}
	}
}
