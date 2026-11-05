namespace StoCash.Api.Endpoints;

/// <summary>
/// The refusals the API gives, as problem documents. Every one carries a
/// stable <c>code</c> extension member (snake_case, never reworded) that
/// clients branch on; <c>detail</c> is human text that may change and is only
/// ever shown, never matched.
/// </summary>
internal static class ApiProblem
{
	internal const string CodeMember = "code";

	/// <summary>The code for input a domain guard refused; the guard's words are the detail.</summary>
	internal const string InvalidRequest = "invalid_request";

	internal static IResult BadRequest(string code, string? detail = null) =>
		Create(StatusCodes.Status400BadRequest, code, detail);

	internal static IResult Forbidden(string code, string? detail = null) =>
		Create(StatusCodes.Status403Forbidden, code, detail);

	internal static IResult Conflict(string code, string? detail = null) =>
		Create(StatusCodes.Status409Conflict, code, detail);

	/// <summary>A caller's input that a use case refused.</summary>
	internal static IResult Invalid(string? problem) => BadRequest(InvalidRequest, problem);

	internal static IResult Create(
		int status,
		string code,
		string? detail = null,
		string? type = null
	) =>
		TypedResults.Problem(
			detail: detail,
			statusCode: status,
			type: type,
			extensions: new Dictionary<string, object?> { [CodeMember] = code }
		);
}
