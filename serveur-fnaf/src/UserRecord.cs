using System;

namespace CartesAutomobiles.Api;

public sealed class UserRecord
{
	public Guid Id { get; set; }

	public string Username { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public string PasswordHash { get; set; } = "";

	public decimal Balance { get; set; }
    public StarterGrantRecord? StarterGrant { get; set; }
    public BoosterAccountState? Boosters { get; set; }
}
