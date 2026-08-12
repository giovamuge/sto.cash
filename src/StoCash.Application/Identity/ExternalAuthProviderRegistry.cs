using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using StoCash.Application.Abstractions;
using StoCash.Domain.Identity;

namespace StoCash.Application.Identity;

/// <summary>
/// Resolves the adapter for an <see cref="AuthProvider"/>, so callers never
/// switch on the enum and adding a provider means adding one class plus its
/// registration.
///
/// Unlike the mail filter registry there is no fallback: an unconfigured
/// provider must fail closed. Silently substituting another provider's
/// adapter would sign someone in through a service they did not choose.
/// </summary>
public sealed class ExternalAuthProviderRegistry
{
	private readonly FrozenDictionary<AuthProvider, IExternalAuthProvider> _byProvider;

	public ExternalAuthProviderRegistry(IEnumerable<IExternalAuthProvider> providers)
	{
		_byProvider = providers.ToFrozenDictionary(provider => provider.Provider);
	}

	/// <summary>Which providers this deployment actually offers.</summary>
	public IReadOnlyCollection<AuthProvider> Available => _byProvider.Keys;

	public bool TryGet(
		AuthProvider provider,
		[NotNullWhen(true)] out IExternalAuthProvider? adapter
	) => _byProvider.TryGetValue(provider, out adapter);
}
