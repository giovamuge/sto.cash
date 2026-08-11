namespace StoCash.TestSupport;

public sealed class FakeTimeProvider(DateTimeOffset now) : TimeProvider
{
	private DateTimeOffset _now = now;

	public override DateTimeOffset GetUtcNow() => _now;

	public void SetUtcNow(DateTimeOffset value) => _now = value;

	public void Advance(TimeSpan delta) => _now += delta;
}
