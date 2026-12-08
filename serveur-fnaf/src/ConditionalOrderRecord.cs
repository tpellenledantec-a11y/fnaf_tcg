using System;

namespace CartesAutomobiles.Api;

public sealed class ConditionalOrderRecord
{
	public Guid Id { get; set; }

	public Guid UserId { get; set; }

	public string Type { get; set; } = "buy";

	public Guid CardId { get; set; }

	public Guid? CopyId { get; set; }

	public decimal Threshold { get; set; }

	public int Quantity { get; set; } = 1;

	public DateTimeOffset? ExpiresAt { get; set; }

	public string Status { get; set; } = "active";

	public Guid? TransactionId { get; set; }

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset UpdatedAt { get; set; }
}
