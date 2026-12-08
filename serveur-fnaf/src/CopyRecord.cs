using System;

namespace CartesAutomobiles.Api;

public sealed class CopyRecord
{
	public Guid Id { get; set; }

	public Guid CardId { get; set; }

	public Guid OwnerId { get; set; }

	public string State { get; set; } = "owned";

	public decimal AcquisitionCost { get; set; }
}
