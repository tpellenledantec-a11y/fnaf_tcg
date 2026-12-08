namespace CartesAutomobiles.Api;

public sealed record AdminUpdateUserRequest(string Username, string DisplayName, decimal Balance, string? Password = null);
