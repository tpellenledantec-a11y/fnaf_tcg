using System;

namespace CartesAutomobiles.Api;

public sealed class ReservationRecord
{
	public Guid Id { get; set; }

	public Guid OfferId { get; set; }

	public Guid BuyerId { get; set; }

	public string Status { get; set; } = "active";

	public DateTimeOffset ExpiresAt { get; set; }
}
