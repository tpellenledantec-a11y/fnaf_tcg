using System;

namespace CartesAutomobiles.Api;

public sealed class OfferRecord
{
	public Guid Id { get; set; }

	public Guid CopyId { get; set; }

	public Guid SellerId { get; set; }

	public decimal Price { get; set; }

	public string Status { get; set; } = "active";

	public DateTimeOffset CreatedAt { get; set; }

	public DateTimeOffset UpdatedAt { get; set; }
}
