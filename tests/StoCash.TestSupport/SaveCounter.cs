using Microsoft.EntityFrameworkCore.Diagnostics;

namespace StoCash.TestSupport;

/// <summary>Counts the SaveChanges that wrote something, for tests about how often a job saves.</summary>
public sealed class SaveCounter : SaveChangesInterceptor
{
	public int Saves { get; private set; }

	public override ValueTask<int> SavedChangesAsync(
		SaveChangesCompletedEventData eventData,
		int result,
		CancellationToken cancellationToken = default
	)
	{
		if (result > 0)
		{
			Saves++;
		}

		return base.SavedChangesAsync(eventData, result, cancellationToken);
	}

	public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
	{
		if (result > 0)
		{
			Saves++;
		}

		return base.SavedChanges(eventData, result);
	}
}
