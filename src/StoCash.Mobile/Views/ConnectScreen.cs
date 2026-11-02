using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Behaviors;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Connecting an email, one step per screenful: the email, its banks,
/// Google's confirmation, one filter for all of them, the probe. The steps
/// that wait on something outside the phone — Google's message arriving, a
/// probe coming back — re-read the server every few seconds while visible, so
/// the next step appears on its own.
/// </summary>
internal sealed partial class ConnectScreen(
	ConnectViewModel model,
	Func<PaymentDetailScreen> payment
) : Screen
{
	private readonly ContentView _body = new();
	private bool _visible;

	/// <summary>The step last drawn, so a change of step slides and a reload does not.</summary>
	private ConnectStep? _drawn;

	protected override string? Heading => Strings.Web("email.connect");

	/// <summary>Called by whoever pushes the screen, before it appears.</summary>
	internal void Start(Guid? mailboxId = null, Guid? accountId = null, bool adding = false) =>
		model.Reset(mailboxId, accountId, adding);

	protected override View Build() =>
		new ScrollView
		{
			Content = _body,
			Padding = new Thickness(Theme.Metric.Gutter, 8, Theme.Metric.Gutter, 32),
		};

	internal override async ValueTask OnShownAsync()
	{
		_visible = true;
		await ReloadAsync();
		Dispatcher.StartTimer(TimeSpan.FromSeconds(4), Poll);
	}

	protected override void OnDisappearing()
	{
		_visible = false;
		base.OnDisappearing();
	}

	/// <summary>Keeps ticking only while the screen is on and a step is waiting.</summary>
	private bool Poll()
	{
		if (!_visible)
		{
			return false;
		}

		var waiting =
			(
				model.Step == ConnectStep.Forward
				&& model.Mailbox
					is { ForwardingConfirmationCode: null, ForwardingConfirmationUrl: null }
			)
			|| model.Step == ConnectStep.Verify;

		if (waiting)
		{
			_ = ReloadAsync();
		}

		return true;
	}

	private async Task ReloadAsync(string? error = null)
	{
		var failure = await model.LoadAsync();
		Render(error ?? failure);
	}

	/// <summary>Runs an action and redraws, with its failure shown above the step.</summary>
	private async Task DoAsync(Func<Task<string?>> action)
	{
		var failure = await action();
		if (failure is not null)
		{
			Render(failure);
			return;
		}

		await ReloadAsync();
	}

	private void Render(string? error = null)
	{
		var step = model.Step;
		var steps = model.Steps;
		var key = step.ToString().ToLowerInvariant();

		var page = new VerticalStackLayout
		{
			Spacing = 16,
			Children =
			{
				Steps.Bar(
					[
						.. steps.Select(entry =>
							Strings.Web(
								$"connect.steps.{entry.ToString().ToLowerInvariant()}.label"
							)
						),
					],
					step == ConnectStep.Done ? steps.Count : Math.Max(0, IndexOf(steps, step))
				),
				Typography.Title2(Strings.Web($"connect.steps.{key}.title")),
				Typography.Subhead(Strings.Web($"connect.steps.{key}.subtitle")),
			},
		};

		if (error is not null)
		{
			page.Children.Add(Notices.Error(Strings.Web(error)));
		}

		page.Children.Add(
			step switch
			{
				ConnectStep.Email => EmailStep(),
				ConnectStep.Banks => BanksStep(),
				ConnectStep.Forward => ForwardStep(),
				ConnectStep.Filter => FilterStep(),
				ConnectStep.Verify => VerifyStep(),
				_ => DoneStep(),
			}
		);

		if (_drawn is { } previous && previous != step)
		{
			StepTransition.Play(_body, forward: step > previous);
		}
		_drawn = step;
		_body.Content = page;
	}
}
