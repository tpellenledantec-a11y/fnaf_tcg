using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;

namespace CartesAutomobiles.Api;

public static class MarketEventExtensions
{
	public static async Task PublishAsync(this IHubContext<MarketHub> hub, IEnumerable<MarketEvent> events)
	{
		foreach (MarketEvent @event in events)
		{
			await hub.Clients.All.SendAsync(@event.Name, @event.Payload);
		}
	}
}
