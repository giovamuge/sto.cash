using Microsoft.AspNetCore.Diagnostics;

namespace StoCash.Api.Hosting;

/// <summary>
/// One error model for the whole API: an RFC 9457 problem document
/// (<c>application/problem+json</c>) with <c>status</c>, <c>title</c>,
/// <c>detail</c> and a stable machine-readable <c>code</c> (see ApiProblem).
///
/// Three things feed it. A refusal an endpoint writes itself carries its own
/// code. An error nobody handled is the same document with status 500 and no
/// internals. And a bare status — the 401 of a missing credential, the 403 of
/// a missing scope, a 404, the rate limiter's 429 — has no body at all, so the
/// status-code pages fill it in, with a code the status implies. A route that
/// answers a bare status on purpose opts out with <see cref="EmptyErrorBody"/>.
/// </summary>
public static class ProblemDetailsExtensions
{
	public static IServiceCollection AddStoCashProblems(this IServiceCollection services)
	{
		services.AddProblemDetails(options =>
			options.CustomizeProblemDetails = context =>
				context.ProblemDetails.Extensions.TryAdd(
					Endpoints.ApiProblem.CodeMember,
					CodeFor(
						context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode
					)
				)
		);
		return services;
	}

	public static WebApplication UseStoCashProblems(this WebApplication app)
	{
		app.UseExceptionHandler();
		app.UseStatusCodePages(WriteAsync);
		return app;
	}

	/// <summary>
	/// The code a bare status carries. Stable like every other code: clients
	/// branch on it, so a status keeps its word for good.
	/// </summary>
	internal static string CodeFor(int status) =>
		status switch
		{
			StatusCodes.Status400BadRequest => "bad_request",
			StatusCodes.Status401Unauthorized => "unauthorized",
			StatusCodes.Status403Forbidden => "forbidden",
			StatusCodes.Status404NotFound => "not_found",
			StatusCodes.Status405MethodNotAllowed => "method_not_allowed",
			StatusCodes.Status409Conflict => "conflict",
			StatusCodes.Status413PayloadTooLarge => "payload_too_large",
			StatusCodes.Status415UnsupportedMediaType => "unsupported_media_type",
			StatusCodes.Status429TooManyRequests => "rate_limited",
			StatusCodes.Status501NotImplemented => "not_implemented",
			>= 500 => "internal_error",
			_ => "error",
		};

	private static async Task WriteAsync(StatusCodeContext context)
	{
		var http = context.HttpContext;
		if (http.GetEndpoint()?.Metadata.GetMetadata<EmptyErrorBody>() is not null)
		{
			return;
		}

		var problems = http.RequestServices.GetRequiredService<IProblemDetailsService>();
		await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = http });
	}
}
