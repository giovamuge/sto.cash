using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Client.Json;

namespace StoCash.Mobile.Client;

/// <summary>Due dates, reminders, settling by hand, and recurring requests.</summary>
public sealed partial class StoCashApiClient
{
	/// <summary>Paid in cash, or into an account nothing watches.</summary>
	public Task<PaymentResponse> MarkPaidAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		PostAsync(
			$"/payments/{id}/mark-paid",
			StoCashJsonContext.Default.PaymentResponse,
			cancellationToken
		);

	/// <summary>The emails this payment caused, oldest first.</summary>
	public Task<IReadOnlyList<PaymentNoticeResponse>> ListNoticesAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/payments/{id}/notices",
			StoCashJsonContext.Default.IReadOnlyListPaymentNoticeResponse,
			cancellationToken
		);

	public Task<ScheduleResponse> CreateScheduleAsync(
		CreateScheduleRequest request,
		CancellationToken cancellationToken = default
	) =>
		WriteAsync(
			HttpMethod.Post,
			"/schedules",
			request,
			StoCashJsonContext.Default.CreateScheduleRequest,
			StoCashJsonContext.Default.ScheduleResponse,
			cancellationToken
		);

	public Task<IReadOnlyList<ScheduleResponse>> ListSchedulesAsync(
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			"/schedules",
			StoCashJsonContext.Default.IReadOnlyListScheduleResponse,
			cancellationToken
		);

	/// <summary>One page of the recurring requests, by the API's cursor.</summary>
	public Task<Page<ScheduleResponse>> ListSchedulesPageAsync(
		ListPage page,
		CancellationToken cancellationToken = default
	) =>
		GetPageAsync(
			page.Cursor is null
				? $"/schedules?limit={page.Limit}"
				: $"/schedules?limit={page.Limit}&cursor={Uri.EscapeDataString(page.Cursor)}",
			StoCashJsonContext.Default.IReadOnlyListScheduleResponse,
			cancellationToken
		);

	public Task<ScheduleResponse> GetScheduleAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/schedules/{id}",
			StoCashJsonContext.Default.ScheduleResponse,
			cancellationToken
		);

	/// <summary>The instalments issued so far, most recent first.</summary>
	public Task<IReadOnlyList<PaymentResponse>> ListScheduleOccurrencesAsync(
		Guid id,
		CancellationToken cancellationToken = default
	) =>
		GetAsync(
			$"/schedules/{id}/payments",
			StoCashJsonContext.Default.IReadOnlyListPaymentResponse,
			cancellationToken
		);

	public Task ChangeScheduleAsync(
		Guid id,
		ScheduleChange change,
		CancellationToken cancellationToken = default
	) =>
		CommandAsync(
			HttpMethod.Post,
			$"/schedules/{id}/{change switch
			{
				ScheduleChange.Pause => "pause",
				ScheduleChange.Resume => "resume",
				_ => "end",
			}}",
			null,
			cancellationToken
		);
}

public enum ScheduleChange
{
	Pause,
	Resume,
	End,
}
