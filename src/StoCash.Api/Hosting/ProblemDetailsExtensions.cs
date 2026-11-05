namespace StoCash.Api.Hosting;

/// <summary>
/// One error model for the whole API: an RFC 9457 problem document
/// (<c>application/problem+json</c>) with <c>status</c>, <c>title</c>,
/// <c>detail</c> and a stable machine-readable <c>code</c> (see ApiProblem).
/// An error nobody handled is the same document with status 500 and no
/// internals, instead of an empty body.
/// </summary>
public static class ProblemDetailsExtensions
{
	public static IServiceCollection AddStoCashProblems(this IServiceCollection services)
	{
		services.AddProblemDetails();
		return services;
	}

	public static WebApplication UseStoCashProblems(this WebApplication app)
	{
		app.UseExceptionHandler();
		return app;
	}
}
