using System;

namespace CartesAutomobiles.Api;

public sealed record CardRecord(Guid Id, string Brand, string Model, string Variant, int Year, string Rarity, int Circulation, string ImageUrl, decimal Price, decimal Change, string Currency, DateTimeOffset QuoteTimestamp, long Version);
