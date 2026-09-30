using StoCash.Mobile.Client;
using StoCash.Mobile.Client.Contracts;
using StoCash.Mobile.Services;

namespace StoCash.Mobile.ViewModels;

/// <summary>Every recurring request, and one of them in detail with its instalments.</summary>
internal sealed class RecurringViewModel(StoCashApiClient api, ISessionFlow flow)
{
	public IReadOnlyList<ScheduleResponse> Schedules { get; private set; } = [];

	public ScheduleResponse? Schedule { get; private set; }

	public IReadOnlyList<PaymentResponse> Occurrences { get; private set; } = [];

	public string? Error { get; private set; }

	public Task LoadListAsync() => RunAsync(async () => Schedules = await api.ListSchedulesAsync());

	public Task LoadAsync(Guid id) =>
		RunAsync(async () =>
		{
			var schedule = api.GetScheduleAsync(id);
			var occurrences = api.ListScheduleOccurrencesAsync(id);
			await Task.WhenAll(schedule, occurrences);
			Schedule = await schedule;
			Occurrences = await occurrences;
		});

	public async Task ChangeAsync(ScheduleChange change)
	{
		if (Schedule is not { } schedule)
		{
			return;
		}

		await RunAsync(() => api.ChangeScheduleAsync(schedule.Id, change));
		await LoadAsync(schedule.Id);
	}

	private async Task RunAsync(Func<Task> work)
	{
		Error = null;
		try
		{
			await work();
		}
		catch (ApiException failure) when (failure.IsUnauthorized)
		{
			await flow.LeftAsync();
		}
		catch (ApiUnavailableException)
		{
			Error = "common.unavailableBody";
		}
		catch (Exception)
		{
			Error = "common.genericError";
		}
	}
}
