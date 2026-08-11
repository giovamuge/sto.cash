namespace StoCash.Application.Messaging;

/// <summary>
/// Fixed subject marker included as an OR condition in every generated
/// filter, so a verification probe reaches StoCash's ingestion mailbox
/// through the same filter that will later carry real notifications,
/// regardless of the source's own sender pattern.
/// </summary>
public static class FilterMarker
{
	public const string VerifyMarker = "[StoCash-Verify]";
}
