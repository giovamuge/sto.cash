namespace StoCash.Api.Contracts;

/// <param name="Keywords">
/// The words the owner's own filter looks for, copied into every probe. Empty
/// when the filter matches the [StoCash-Verify] marker instead.
/// </param>
public sealed record ProbeKeywordsRequest(IReadOnlyList<string>? Keywords);
