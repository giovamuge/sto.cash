namespace StoCash.Api.Hosting;

/// <summary>
/// Marks a route whose error statuses stay bare on purpose, with no problem
/// document: a caller that is a machine with its own handling for them (the
/// inbound relay) and must learn nothing from a body.
/// </summary>
public sealed class EmptyErrorBody
{
	internal static readonly EmptyErrorBody Instance = new();

	private EmptyErrorBody() { }
}

public static class EmptyErrorBodyExtensions
{
	public static TBuilder WithEmptyErrorBody<TBuilder>(this TBuilder builder)
		where TBuilder : IEndpointConventionBuilder =>
		builder.WithMetadata(EmptyErrorBody.Instance);
}
