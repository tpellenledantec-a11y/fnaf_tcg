using System;

namespace CartesAutomobiles.Api;

public sealed record QuoteRecord(Guid CardId, decimal Price, decimal Change, string Currency, DateTimeOffset Timestamp, long Version);
