using StoCash.Domain.Identity;

namespace StoCash.Api.Contracts;

/// <summary>
/// An account as the API reports it. Carries no password material of any kind,
/// not even its presence in hashed form.
/// </summary>
public sealed record UserResponse(
	Guid Id,
	string Email,
	string? DisplayName,
	bool EmailVerified,
	bool CanSignInWithPassword,
	string? DefaultCallbackUrl
)
{
	public static UserResponse FromDomain(User user) =>
		new(
			user.Id,
			user.Email,
			user.DisplayName,
			user.IsEmailVerified,
			user.CanSignInWithPassword,
			user.DefaultCallbackUrl
		);
}
