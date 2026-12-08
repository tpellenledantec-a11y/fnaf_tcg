using System;

namespace CartesAutomobiles.Api;

public sealed record UpdateConditionalOrderRequest(decimal? Threshold, DateTimeOffset? ExpiresAt);
