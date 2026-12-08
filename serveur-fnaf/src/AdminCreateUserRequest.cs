namespace CartesAutomobiles.Api;

public sealed record AdminCreateUserRequest(string Username, string DisplayName, string Password, decimal Balance = 25000m);
