using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.ViewModels;
using StoCash.Mobile.Views;

namespace StoCash.Mobile;

/// <summary>The screens, each with its dependencies named — see <see cref="Register"/>.</summary>
public static partial class MauiProgram
{
	private static void RegisterScreens(IServiceCollection services)
	{
		services.AddScoped(s => new SignInScreen(
			s.GetRequiredService<SignInViewModel>(),
			s.GetRequiredService<Func<RegisterScreen>>(),
			s.GetRequiredService<Func<ForgotPasswordScreen>>()
		));
		services.AddTransient(s => new ForgotPasswordScreen(
			s.GetRequiredService<ForgotPasswordViewModel>()
		));

		services.AddScoped(s => new RegisterScreen(s.GetRequiredService<RegisterViewModel>()));

		services.AddScoped(s => new HomeScreen(
			s.GetRequiredService<HomeViewModel>(),
			s.GetRequiredService<Func<PaymentsScreen>>(),
			s.GetRequiredService<Func<AccountScreen>>(),
			s.GetRequiredService<Func<AddAccountPage>>(),
			s.GetRequiredService<Func<RequestPage>>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>(),
			s.GetRequiredService<Func<ScheduleScreen>>()
		));

		services.AddScoped(s => new PaymentsScreen(
			s.GetRequiredService<PaymentsViewModel>(),
			s.GetRequiredService<Func<RequestPage>>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>(),
			s.GetRequiredService<Func<ScheduleScreen>>(),
			s.GetRequiredService<Func<AddAccountPage>>(),
			s.GetRequiredService<Func<ConnectScreen>>()
		));

		services.AddScoped(s => new PayoutAccountsScreen(
			s.GetRequiredService<PayoutAccountsViewModel>(),
			s.GetRequiredService<Func<AddAccountPage>>(),
			s.GetRequiredService<Func<AccountScreen>>()
		));

		services.AddScoped(s => new PublicProfileScreen(
			s.GetRequiredService<LinkViewModel>(),
			s.GetRequiredService<Func<ProfileEditPage>>(),
			s.GetRequiredService<Func<SettingsScreen>>(),
			s.GetRequiredService<Func<AddAccountPage>>(),
			s.GetRequiredService<Func<CodesScreen>>()
		));
		services.AddTransient(s => new ProfileEditPage(s.GetRequiredService<LinkViewModel>()));

		// The list and its sheet share one view model: the sheet edits the
		// draft the list opened it with.
		services.AddTransient(s => new CodesScreen(
			s.GetRequiredService<CodesViewModel>(),
			s.GetRequiredService<Func<CodeEditPage>>()
		));
		services.AddTransient(s => new CodeEditPage(s.GetRequiredService<CodesViewModel>()));

		// Transient: pushed from Settings, like any other detail.
		services.AddTransient(s => new MailScreen(
			s.GetRequiredService<MailViewModel>(),
			s.GetRequiredService<Func<ConnectScreen>>(),
			s.GetRequiredService<Func<SourceDetailScreen>>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>()
		));

		// Transient: pushed from the Profile tab's gear, not a tab of its own.
		services.AddTransient(s => new SettingsScreen(
			s.GetRequiredService<ProfileViewModel>(),
			s.GetRequiredService<Func<ProfileScreen>>(),
			s.GetRequiredService<Func<DevelopersScreen>>(),
			s.GetRequiredService<Func<MailScreen>>()
		));

		services.AddTransient(s => new ProfileScreen(s.GetRequiredService<ProfileViewModel>()));
		services.AddTransient(s => new DevelopersScreen(s.GetRequiredService<ProfileViewModel>()));

		services.AddTransient(s => new AccountScreen(
			s.GetRequiredService<PayoutAccountsViewModel>(),
			s.GetRequiredService<Func<PayoutMethodPage>>(),
			s.GetRequiredService<Func<ConnectScreen>>(),
			s.GetRequiredService<Func<SourceDetailScreen>>(),
			s.GetRequiredService<BankConsent>()
		));

		services.AddTransient(s => new PaymentDetailScreen(
			s.GetRequiredService<PaymentDetailViewModel>(),
			s.GetRequiredService<Func<ScheduleScreen>>()
		));

		services.AddTransient(s => new ScheduleScreen(
			s.GetRequiredService<RecurringViewModel>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>()
		));

		services.AddTransient(s => new ConnectScreen(
			s.GetRequiredService<ConnectViewModel>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>()
		));

		services.AddTransient(s => new SourceDetailScreen(
			s.GetRequiredService<SourceDetailViewModel>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>()
		));

		services.AddTransient(s => new RequestPage(
			s.GetRequiredService<RequestViewModel>(),
			s.GetRequiredService<ContactPicker>()
		));

		services.AddTransient(s => new PayoutMethodPage(
			s.GetRequiredService<PayoutMethodViewModel>()
		));

		services.AddTransient(s => new AddAccountPage(
			s.GetRequiredService<Func<PayoutMethodPage>>()
		));
	}
}
