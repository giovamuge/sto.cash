using System.Globalization;
using System.Net.Http.Json;
using StoCash.Application.Banking;

namespace StoCash.Banking.EnableBanking;

/// <summary>Opening the session a consent grants, and closing it.</summary>
internal sealed partial class EnableBankingClient
{
	public async Task<BankSession?> OpenSessionAsync(
		string code,
		CancellationToken cancellationToken = default
	)
	{
		SessionResponse session;
		try
		{
			session = await SendAsync(
				HttpMethod.Post,
				"sessions",
				JsonContent.Create(
					new SessionRequest(code),
					EnableBankingJsonContext.Default.SessionRequest
				),
				EnableBankingJsonContext.Default.SessionResponse,
				cancellationToken
			);
		}
		catch (EnableBankingException ex) when ((int)ex.Status is >= 400 and < 500)
		{
			return null;
		}

		if (
			!DateTimeOffset.TryParse(
				session.Access.ValidUntil,
				CultureInfo.InvariantCulture,
				DateTimeStyles.AssumeUniversal,
				out var validUntil
			)
		)
		{
			return null;
		}

		var bank = session.Aspsp ?? new AuthAspsp("Bank", "");
		return new BankSession(
			session.SessionId,
			new BankInstitution(bank.Name, bank.Country, null),
			validUntil,
			session
				.Accounts.Select(account => new BankAccount(
					account.Uid,
					account.AccountId?.Iban,
					account.Name,
					account.Currency
				))
				.ToList()
		);
	}

	public async Task CloseSessionAsync(
		string sessionId,
		CancellationToken cancellationToken = default
	)
	{
		try
		{
			using var request = Request(
				HttpMethod.Delete,
				$"sessions/{Uri.EscapeDataString(sessionId)}",
				null
			);
			using var response = await http.SendAsync(request, cancellationToken);
		}
		catch (HttpRequestException)
		{
			// Best effort: the consent ends at its date anyway.
		}
		catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested) { }
	}
}
