namespace StoCash.Domain.Identity;

/// <summary>
/// An external identity provider a user can sign in through. Stored by name
/// rather than by number, so the database stays readable and adding a provider
/// never renumbers the existing ones.
/// </summary>
public enum AuthProvider
{
	Google = 0,
	GitHub = 1,
	Apple = 2,
}
