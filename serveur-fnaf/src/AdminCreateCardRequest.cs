namespace CartesAutomobiles.Api;

public sealed record AdminCreateCardRequest(string Name, string Model, string Variant, string Rarity, int Circulation, string ImageUrl, decimal Price, string Currency = "CRD");
