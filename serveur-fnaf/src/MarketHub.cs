using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CartesAutomobiles.Api;

[Authorize]
public sealed class MarketHub : Hub
{
	public Task SubscribeCard(Guid cardId)
	{
		return Groups.AddToGroupAsync(Context.ConnectionId, $"card:{cardId}");
	}

	public Task UnsubscribeCard(Guid cardId)
	{
		return Groups.RemoveFromGroupAsync(Context.ConnectionId, $"card:{cardId}");
	}
}
