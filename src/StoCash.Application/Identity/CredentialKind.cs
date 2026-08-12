namespace StoCash.Application.Identity;

/// <summary>Which kind of credential a request presented.</summary>
public enum CredentialKind
{
	/// <summary>A signed-in user, from the browser or first-party client.</summary>
	Session = 0,

	/// <summary>An API key, from a script or third-party service.</summary>
	ApiKey = 1,
}
