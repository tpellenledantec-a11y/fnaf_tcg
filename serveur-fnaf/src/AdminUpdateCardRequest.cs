namespace CartesAutomobiles.Api;

public sealed record AdminUpdateCardRequest(string Name, string Model, string Variant, string Rarity, int Circulation, string ImageUrl, decimal Price, string Currency = "CRD");
