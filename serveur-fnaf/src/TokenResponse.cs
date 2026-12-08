namespace CartesAutomobiles.Api;

public sealed record TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn, object User);
