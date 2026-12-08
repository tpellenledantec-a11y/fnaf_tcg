using System;

namespace CartesAutomobiles.Api;

public sealed class TransactionRecord
{
	public Guid Id { get; set; }

	public string Type { get; set; } = "buy";

	public Guid? BuyerId { get; set; }

	public Guid? SellerId { get; set; }

	public Guid CardId { get; set; }

	public Guid CopyId { get; set; }

	public decimal Amount { get; set; }

	public string Currency { get; set; } = "CRD";

	public string Status { get; set; } = "succeeded";

	public string IdempotencyKey { get; set; } = "";

	public DateTimeOffset CreatedAt { get; set; }
}
