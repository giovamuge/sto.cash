using StoCash.Mobile.Views;

namespace StoCash.Mobile;

// The screens other screens open: each asks for a factory, not for the screen.
public static partial class MauiProgram
{
	private static void RegisterFactories(IServiceCollection services)
	{
		Factory<SignInScreen>(services);
		Factory<RegisterScreen>(services);
		Factory<ForgotPasswordScreen>(services);
		Factory<PaymentsScreen>(services);
		Factory<HomeScreen>(services);
		Factory<PayoutAccountsScreen>(services);
		Factory<PublicProfileScreen>(services);
		Factory<ProfileEditPage>(services);
		Factory<MailScreen>(services);
		Factory<SettingsScreen>(services);
		Factory<PaymentDetailScreen>(services);
		Factory<ScheduleScreen>(services);
		Factory<ConnectScreen>(services);
		Factory<SourceDetailScreen>(services);
		Factory<RequestPage>(services);
		Factory<PayoutMethodPage>(services);
		Factory<AddAccountPage>(services);
		Factory<AccountScreen>(services);
		Factory<ProfileScreen>(services);
		Factory<DevelopersScreen>(services);
		Factory<CodesScreen>(services);
		Factory<CodeEditPage>(services);
	}

	/// <summary>
	/// Scoped like what it builds: resolved inside a session's scope, the
	/// factory hands out that session's screens and nobody else's.
	/// </summary>
	private static void Factory<T>(IServiceCollection services)
		where T : class
	{
		services.AddScoped<Func<T>>(s => s.GetRequiredService<T>);
	}
}
