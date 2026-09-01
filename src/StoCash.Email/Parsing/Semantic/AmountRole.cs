namespace StoCash.Email.Parsing.Semantic;

/// <summary>
/// What a number found in a notification is actually for. A bank email
/// routinely quotes three or four amounts and only one of them is the movement
/// being announced; telling them apart is the whole point of reading the words
/// around each number instead of taking the first one that parses.
/// </summary>
internal enum AmountRole
{
	Unknown,
	Transaction,
	Balance,
	Fee,
	Other,
}

/// <summary>
/// Whether a date belongs to the movement itself or to something else in the
/// mail.
/// </summary>
internal enum DateRole
{
	Unknown,
	Transaction,
	Other,
}
