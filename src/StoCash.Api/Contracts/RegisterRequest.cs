namespace StoCash.Api.Contracts;

/// <param name="Email">Address that becomes the account identity.</param>
/// <param name="Password">Minimum 8 characters, no composition rules.</param>
/// <param name="DisplayName">Optional human-readable name.</param>
public sealed record RegisterRequest(string Email, string Password, string? DisplayName);
