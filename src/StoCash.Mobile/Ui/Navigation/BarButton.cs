#if IOS
using UIKit;
#endif

namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// A button on the trailing edge of the navigation bar: the system's own Add
/// (the screen's primary action — HIG: at most one prominent action there),
/// an SF Symbol such as the settings gear, or a word — a task's next step,
/// in the accent, disabled until the task can take it. The screen's words go
/// to VoiceOver. Built once per screen and only shown, hidden or enabled
/// afterwards.
/// </summary>
internal sealed class BarButton
{
	private readonly ContentPage _page;
	private readonly string _label;
	private readonly Func<Task> _action;
	private readonly string? _symbol;
	private readonly bool _text;
	private bool _visible = true;
	private bool _enabled = true;
#if IOS
	private UIBarButtonItem? _item;
#else
	private readonly ToolbarItem _item;
#endif

	/// <param name="symbol">An SF Symbol name; null for the system Add button.</param>
	/// <param name="text">The label itself, as the bar's prominent word (Next, Create).</param>
	internal BarButton(
		ContentPage page,
		string label,
		Func<Task> action,
		string? symbol = null,
		bool text = false
	)
	{
		_page = page;
		_label = label;
		_action = action;
		_symbol = symbol;
		_text = text;
#if IOS
		page.Appearing += (_, _) => page.Dispatcher.Dispatch(Attach);
#else
		_item = new ToolbarItem(label, null, async () => await action());
		page.ToolbarItems.Add(_item);
#endif
	}

	internal bool IsVisible
	{
		get => _visible;
		set
		{
			_visible = value;
#if IOS
			Attach();
#else
			if (value && !_page.ToolbarItems.Contains(_item))
			{
				_page.ToolbarItems.Add(_item);
			}
			else if (!value)
			{
				_page.ToolbarItems.Remove(_item);
			}
#endif
		}
	}

	internal bool IsEnabled
	{
		get => _enabled;
		set
		{
			_enabled = value;
#if IOS
			if (_item is not null)
			{
				_item.Enabled = value;
			}
#else
			_item.IsEnabled = value;
#endif
		}
	}

#if IOS
	/// <summary>
	/// Set on the item .NET MAUI's wrapper controller shows, after it has been
	/// laid out — the same seam as the modal Cancel (<see cref="ModalBar"/>).
	/// </summary>
	private void Attach()
	{
		if (_page.Handler is not IPlatformViewHandler { ViewController: { } controller })
		{
			return;
		}

		var owner =
			controller.ParentViewController is { } parent && parent is not UINavigationController
				? parent
				: controller;
		_item ??= Create();
		_item.AccessibilityLabel = _label;
		_item.Enabled = _enabled;
		owner.NavigationItem.RightBarButtonItem = _visible ? _item : null;
	}

	private UIBarButtonItem Create()
	{
		if (_text)
		{
			return new UIBarButtonItem(
				_label,
				UIBarButtonItemStyle.Done,
				async (_, _) => await _action()
			)
			{
				TintColor = Microsoft.Maui.Platform.ColorExtensions.ToPlatform(Theme.Role.Accent),
			};
		}

		return _symbol is null
			? new UIBarButtonItem(UIBarButtonSystemItem.Add, async (_, _) => await _action())
			: new UIBarButtonItem(
				UIImage.GetSystemImage(_symbol) ?? new UIImage(),
				UIBarButtonItemStyle.Plain,
				async (_, _) => await _action()
			);
	}
#endif
}
