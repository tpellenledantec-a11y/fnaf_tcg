using System.Collections.Generic;

namespace CartesAutomobiles.Api;

public sealed record OperationResult<T>(T Value, IReadOnlyList<MarketEvent> Events);
