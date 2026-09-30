using StoCash.Mobile.Client.Rules;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Components;
using StoCash.Mobile.Ui.Localization;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;

namespace StoCash.Mobile.Views;

/// <summary>
/// Connecting a bank, one step per screenful, in the order Google imposes. The
/// steps that wait on something outside the phone — Google's code arriving, a
/// probe coming back — re-read the server every few seconds while visible, so
/// the next step appears on its own.
/// </summary>
internal sealed partial class ConnectScreen(ConnectViewModel model) : Screen
{
	private readonly ContentView _body = new();
	private bool _visible;

	protected override string? Heading => Strings.Web("banks.connect");

	/// <summary>Called by whoever pushes the screen, before it appears.</summary>
	internal void Start(Guid? sourceId = null, Guid? mailboxId = null, Guid? accountId = null) =>
		model.Reset(sourceId, mailboxId, accountId);

	protected override View Build() =>
		new ScrollView
		{
			Content = _body,
			Padding = new Thickness(Forms.Gutter, 8, Forms.Gutter, 32),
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
			(model.Step == ConnectStep.Forward && model.Mailbox?.ForwardingConfirmationCode is null)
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
			Spacing = 14,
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
				new Label
				{
					Text = Strings.Web($"connect.steps.{key}.title"),
					TextColor = Theme.Ink.Default,
					FontFamily = Theme.Type.SansBold,
					FontSize = 24,
				},
				Forms.Note(Strings.Web($"connect.steps.{key}.subtitle")),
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
				ConnectStep.Forward => ForwardStep(),
				ConnectStep.Bank => BankStep(),
				ConnectStep.Filter => FilterStep(),
				ConnectStep.Verify => VerifyStep(),
				_ => DoneStep(),
			}
		);

		_body.Content = page;
	}

	private static int IndexOf(IReadOnlyList<ConnectStep> steps, ConnectStep step)
	{
		for (var index = 0; index < steps.Count; index++)
		{
			if (steps[index] == step)
			{
				return index;
			}
		}
		return 0;
	}
}
