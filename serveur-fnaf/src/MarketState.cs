using System.Collections.Generic;

namespace CartesAutomobiles.Api;

public sealed class MarketState
{
	public int SchemaVersion { get; set; } = 1;

	public string Group { get; set; } = "local";

	public List<UserRecord> Users { get; set; } = new List<UserRecord>();

	public List<CardRecord> Cards { get; set; } = new List<CardRecord>();

	public List<CopyRecord> Copies { get; set; } = new List<CopyRecord>();

	public List<OfferRecord> Offers { get; set; } = new List<OfferRecord>();

	public List<ReservationRecord> Reservations { get; set; } = new List<ReservationRecord>();

	public List<TransactionRecord> Transactions { get; set; } = new List<TransactionRecord>();

	public List<ConditionalOrderRecord> ConditionalOrders { get; set; } = new List<ConditionalOrderRecord>();

	public List<NotificationRecord> Notifications { get; set; } = new List<NotificationRecord>();

	public List<QuoteRecord> Quotes { get; set; } = new List<QuoteRecord>();
}
