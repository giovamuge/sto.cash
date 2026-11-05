namespace StoCash.Api.Contracts;

/// <summary>Answer of the e-mail verification link.</summary>
public sealed record VerificationResultResponse(string Status, string Message);

/// <summary>How many sessions a sign-out-everywhere ended.</summary>
public sealed record SignOutEverywhereResponse(int Revoked);

public sealed record WalletStatusResponse(bool Available);

/// <summary>The 401 body of a public profile that is locked behind a passcode.</summary>
public sealed record PasscodeRequiredResponse(bool RequiresPasscode);
