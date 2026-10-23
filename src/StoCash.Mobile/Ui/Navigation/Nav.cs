namespace StoCash.Mobile.Ui.Navigation;

/// <summary>
/// Every move between screens, in one place. On iOS the stacks are native
/// UINavigationControllers holding MAUI pages (see PageController for why);
/// elsewhere they are .NET MAUI's NavigationPage, as before. Screens say where
/// they are going and from which page; they never reach for a navigation
/// container themselves.
/// </summary>
internal static class Nav
{
	internal static Task PushAsync(Page from, Page to)
	{
#if IOS
		PageController
			.Of(from)
			?.NavigationController?.PushViewController(new PageController(to), true);
		return Task.CompletedTask;
#else
		return from.Navigation.PushAsync(to);
#endif
	}

	internal static Task PopAsync(Page from)
	{
#if IOS
		PageController.Of(from)?.NavigationController?.PopViewController(true);
		return Task.CompletedTask;
#else
		return from.Navigation.PopAsync();
#endif
	}

	internal static Task PopToRootAsync(Page from)
	{
#if IOS
		PageController.Of(from)?.NavigationController?.PopToRootViewController(true);
		return Task.CompletedTask;
#else
		return from.Navigation.PopToRootAsync();
#endif
	}

	/// <summary>A modal task with its own bar and Cancel; see <see cref="ModalBar"/>.</summary>
	/// <param name="hasChanges">Whether cancelling now would throw away input.</param>
	/// <param name="done">
	/// The task's confirming action (Save), on the trailing edge of the same bar
	/// as Cancel — the two ends of one row, as Apple's own sheets have them.
	/// </param>
	internal static Task PresentAsync(
		Page from,
		ContentPage page,
		Func<bool>? hasChanges = null,
		(string Label, Func<Task> Run)? done = null
	)
	{
#if IOS
		return NativeModal.PresentAsync(page, hasChanges, done);
#else
		var stack = ModalBar.Wrap(page, hasChanges ?? (static () => false));
		if (done is { } action)
		{
			page.ToolbarItems.Add(
				new ToolbarItem(action.Label, null, async () => await action.Run())
			);
		}
		return from.Navigation.PushModalAsync(stack);
#endif
	}

	/// <summary>Closes the modal the page belongs to.</summary>
	internal static Task DismissAsync(Page page)
	{
#if IOS
		return NativeModal.DismissAsync(page);
#else
		return page.Navigation.PopModalAsync();
#endif
	}

	/// <summary>Switches to one of the sections of the tab bar.</summary>
	internal static void SelectTab(int index)
	{
#if IOS
		if (NativeRoot.Current?.Child is UIKit.UITabBarController tabs)
		{
			tabs.SelectedIndex = index;
		}
#else
		if (
			Application.Current?.Windows is [{ Page: TabbedPage tabs }, ..]
			&& index < tabs.Children.Count
		)
		{
			tabs.CurrentPage = tabs.Children[index];
		}
#endif
	}
}
