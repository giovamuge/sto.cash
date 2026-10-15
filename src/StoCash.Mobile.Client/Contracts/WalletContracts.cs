namespace StoCash.Mobile.Client.Contracts;

/// <summary>Whether the API can sign Wallet passes at all.</summary>
public sealed record WalletStatusResponse(bool Available);
