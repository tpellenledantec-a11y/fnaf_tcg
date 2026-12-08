using System;

namespace CartesAutomobiles.Api;

public sealed record CreateOfferRequest(Guid CopyId, decimal Price);
