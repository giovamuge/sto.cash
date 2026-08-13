namespace StoCash.Api.Contracts;

/// <summary>
/// The parts of an account its owner may change themselves.
///
/// Both fields are nullable and both mean "clear it": there is no way to
/// express "leave this alone", because a partial update over two optional
/// fields cannot distinguish absent from deliberately blank without a wrapper
/// type per field. The client sends the whole profile it is displaying, which
/// is what a settings form naturally submits anyway.
///
/// The email address is deliberately absent. Changing it invalidates the
/// verification that proves possession, so it needs its own flow rather than
/// riding along with a display name.
/// </summary>
public sealed record UpdateProfileRequest(string? DisplayName, string? DefaultCallbackUrl);
