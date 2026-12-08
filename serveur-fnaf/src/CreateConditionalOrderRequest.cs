using System;

namespace CartesAutomobiles.Api;

public sealed record CreateConditionalOrderRequest(string Type, Guid CardId, Guid? CopyId, decimal Threshold, int Quantity = 1, DateTimeOffset? ExpiresAt = null);
