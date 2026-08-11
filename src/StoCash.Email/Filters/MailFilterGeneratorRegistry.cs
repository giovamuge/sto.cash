using System.Collections.Frozen;
using StoCash.Application.Abstractions;
using StoCash.Domain.Notifications;

namespace StoCash.Email.Filters;

/// <summary>
/// Resolves the <see cref="IMailFilterGenerator"/> for a source's configured
/// <see cref="FilterFormat"/>, so callers never switch on the enum themselves
/// and adding a format means adding one class plus its registration.
///
/// Registered as a singleton over a <see cref="FrozenDictionary{TKey,TValue}"/>
/// built once at startup: lookups are read-only and on the request path.
/// </summary>
public sealed class MailFilterGeneratorRegistry
{
	private readonly FrozenDictionary<FilterFormat, IMailFilterGenerator> _byFormat;

	public MailFilterGeneratorRegistry(IEnumerable<IMailFilterGenerator> generators)
	{
		_byFormat = generators.ToFrozenDictionary(generator => generator.Format);
	}

	/// <summary>
	/// Falls back to the manual instructions when a format has no generator
	/// registered, so an unmapped format degrades to guidance rather than a
	/// server error.
	/// </summary>
	public IMailFilterGenerator For(FilterFormat format) =>
		_byFormat.TryGetValue(format, out var generator)
			? generator
			: _byFormat[FilterFormat.Manual];
}
