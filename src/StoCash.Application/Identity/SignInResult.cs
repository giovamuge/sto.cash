namespace StoCash.Application.Identity;

public enum SignInResult
{
	Success = 0,

	/// <summary>
	/// Covers every failure — unknown address, wrong password, or an account
	/// that holds no password at all. They are deliberately indistinguishable.
	/// </summary>
	InvalidCredentials = 1,
}
