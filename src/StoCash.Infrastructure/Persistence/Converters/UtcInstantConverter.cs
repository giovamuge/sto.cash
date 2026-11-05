using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StoCash.Infrastructure.Persistence.Converters;

/// <summary>
/// Stores a <see cref="DateTimeOffset"/> as an integer, so SQLite can compare,
/// sort and index it. As text it cannot: every date filter or ordering had to
/// load the rows and apply itself in memory, which grows with the table.
///
/// The value is the instant, in units of 1000 ticks (a tenth of a
/// millisecond), shifted left by 11 bits. That is the layout of EF Core's own
/// <see cref="DateTimeOffsetToBinaryConverter"/>, which keeps the offset in the
/// low 11 bits — but EF packs the <i>local</i> clock, so two instants written
/// with different offsets compare in the wrong order. Writing the UTC instant
/// leaves those bits zero and makes the integer order the time order. Reading
/// still honours the offset bits, so rows written by the built-in converter
/// (the inbox's, before this one) decode to the same instant.
///
/// Anything finer than a tenth of a millisecond is dropped; nothing here
/// depends on it.
/// </summary>
public sealed class UtcInstantConverter()
	: ValueConverter<DateTimeOffset, long>(value => ToStored(value), stored => FromStored(stored))
{
	private const int OffsetBits = 11;
	private const long TicksPerUnit = 1000;

	private static long ToStored(DateTimeOffset value) =>
		(value.UtcTicks / TicksPerUnit) << OffsetBits;

	private static DateTimeOffset FromStored(long stored)
	{
		var offsetMinutes = (stored << (64 - OffsetBits)) >> (64 - OffsetBits);
		return new DateTimeOffset(
			(stored >> OffsetBits) * TicksPerUnit,
			TimeSpan.FromMinutes(offsetMinutes)
		);
	}
}
