#if DEBUG
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.Views;

namespace StoCash.Mobile;

public static partial class MauiProgram
{
	/// <summary>
	/// Development only: the screens a simulator run can open by name
	/// (STOCASH_DEBUG_ROUTE), on top of the page showing in the chosen tab, so
	/// each can be looked at without tapping to it.
	/// </summary>
	internal static Func<string, Page, Task> DebugRoutes(Func<IServiceProvider> session) =>
		async (route, top) =>
		{
			// The signed-in session's own services, so a route opens the same
			// view models the tabs show.
			var services = session();
			var parts = route.Split(':', 2);
			switch (parts[0])
			{
				case "connect":
					var connect = services.GetRequiredService<ConnectScreen>();
					connect.Start(parts.Length > 1 ? Guid.Parse(parts[1]) : null);
					await Nav.PushAsync(top, Chrome.Detail(connect));
					break;
				case "tabs":
					// Through every tab and back, as a thumb would: the bar's
					// handover between sections, on video.
					foreach (var index in new[] { 1, 2, 0, 2, 0 })
					{
						await Task.Delay(2500);
						Nav.SelectTab(index);
					}
					break;
				case "switch":
					// switch:<token> — sign-out then sign-in as another account,
					// without the forms: what a shared phone does.
					await Task.Delay(1500);
					await services.GetRequiredService<Client.ISessionStore>().ClearAsync();
					await services
						.GetRequiredService<Client.ISessionStore>()
						.WriteTokenAsync(parts[1]);
					await services.GetRequiredService<Services.ISessionFlow>().EnteredAsync();
					break;
				case "request":
					// request:<amount> goes on to the second page with that amount.
					var request = services.GetRequiredService<RequestPage>();
					request.Model.Amount = parts.Length > 1 ? parts[1] : "";
					await request.ShowAsync(top);
					if (parts.Length > 1)
					{
						await Task.Delay(800);
						await Nav.PushAsync(
							request,
							new RequestDetailsPage(
								request.Model,
								services.GetRequiredService<Services.ContactPicker>()
							)
						);
					}
					break;
				case "ledger":
					await Nav.PushAsync(
						top,
						Chrome.Detail(
							services
								.GetRequiredService<PaymentsScreen>()
								.Showing(ViewModels.Ledger.All)
						)
					);
					break;
				case "request-cycle":
					// Opens the sheet and closes it again: the backdrop's way back.
					var cycle = services.GetRequiredService<RequestPage>();
					await cycle.ShowAsync(top);
					await Task.Delay(2000);
					await Nav.DismissAsync(cycle);
					break;
				case "add":
					await services.GetRequiredService<AddAccountPage>().ShowAsync(top, null);
					break;
				case "account":
					var account = services.GetRequiredService<AccountScreen>();
					account.AccountId = Guid.Parse(parts[1]);
					await Nav.PushAsync(top, Chrome.Detail(account));
					break;
				case "codes":
					await Nav.PushAsync(
						top,
						Chrome.Detail(services.GetRequiredService<CodesScreen>())
					);
					break;
				case "code":
					var codes = services.GetRequiredService<ViewModels.CodesViewModel>();
					await codes.LoadAsync();
					codes.Edit(codes.Codes.FirstOrDefault(code => code.Code == parts[1]));
					await services.GetRequiredService<CodeEditPage>().ShowAsync(top);
					break;
				case "link-edit":
					await services.GetRequiredService<ProfileEditPage>().ShowAsync(top);
					break;
#if IOS
				case "uikit-sheet":
					SheetProbe.Show();
					break;
#endif
				case "maui-sheet":
					await MauiSheetRepro.ShowAsync(top, onNavigationPage: false);
					break;
				case "maui-sheet-nav":
					await MauiSheetRepro.ShowAsync(top, onNavigationPage: true);
					break;
				case "mail":
					await Nav.PushAsync(
						top,
						Chrome.Detail(services.GetRequiredService<MailScreen>())
					);
					break;
				case "payment":
					var payment = services.GetRequiredService<PaymentDetailScreen>();
					payment.PaymentId = Guid.Parse(parts[1]);
					await Nav.PushAsync(top, Chrome.Detail(payment));
					break;
				case "method":
					var sheet = services.GetRequiredService<PayoutMethodPage>();
					sheet.Prepare(
						Client.Rules.PayoutKind.Bank,
						parts.Length > 1 ? parts[1] : null,
						null,
						"Mario Rossi"
					);
					await sheet.ShowAsync(top);
					break;
			}
		};
}
#endif
