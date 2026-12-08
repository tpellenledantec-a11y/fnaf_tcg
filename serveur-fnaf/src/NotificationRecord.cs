using System;

namespace CartesAutomobiles.Api;

public sealed class NotificationRecord
{
	public Guid Id { get; set; }

	public Guid UserId { get; set; }

	public string Type { get; set; } = "";

	public string Message { get; set; } = "";

	public DateTimeOffset CreatedAt { get; set; }

	public bool IsRead { get; set; }

	public Guid? TransactionId { get; set; }
}
