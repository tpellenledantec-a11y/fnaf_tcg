using System;

namespace CartesAutomobiles.Api;

public sealed record GiftRequest(Guid CopyId, string RecipientUsername);
