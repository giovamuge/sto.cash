namespace StoCash.Domain.Mailboxes;

/// <summary>
/// What an address delivered to the ingest domain turned out to be. Three
/// outcomes rather than two, because "we issued this once and no longer
/// honour it" and "we never issued this at all" call for different answers:
/// the first names a customer whose setup has to be redone, the second is
/// dictionary traffic against a catch-all.
/// </summary>
public enum IngestAddressStatus
{
	/// <summary>
	/// Not an address StoCash issues — wrong domain, wrong shape, or
	/// characters outside the alphabet. Discard silently.
	/// </summary>
	Unknown,

	/// <summary>
	/// Well-formed, but issued under a key version that has since been
	/// rotated out. Recognisable as ours, no longer trusted.
	/// </summary>
	Retired,

	/// <summary>
	/// Well-formed and current. The local part still has to be looked up
	/// before it names a mailbox — this says only that it is worth looking up.
	/// </summary>
	Resolved,
}

/// <summary>
/// The verdict plus the normalized local part it applies to. A struct because
/// resolving an address happens once per inbound message and has no business
/// allocating.
/// </summary>
public readonly record struct IngestAddressResolution(IngestAddressStatus Status, string LocalPart)
{
	public static IngestAddressResolution Unknown { get; } =
		new(IngestAddressStatus.Unknown, string.Empty);

	public static IngestAddressResolution Retired(string localPart) =>
		new(IngestAddressStatus.Retired, localPart);

	public static IngestAddressResolution Resolved(string localPart) =>
		new(IngestAddressStatus.Resolved, localPart);
}
