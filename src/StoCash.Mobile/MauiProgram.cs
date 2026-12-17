using System.Reflection;
using Microsoft.Extensions.Logging;
using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Handlers;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;
using StoCash.Mobile.Views;

namespace StoCash.Mobile;

public static partial class MauiProgram
{
	/// <summary>
	/// Where the API lives: set at build time (StoCashHost in the csproj), so
	/// the same source runs in the simulator and on a phone on the same Wi-Fi.
	/// </summary>
	private static readonly string ApiBaseUrl = Setting("StoCash.ApiBaseUrl");

	/// <summary>
	/// The console's public origin: what payment and profile links point at.
	/// Separate from the API address, which a payer never sees.
	/// </summary>
	private static readonly string WebBaseUrl = Setting("StoCash.WebBaseUrl");

	/// <summary>An attribute read once at startup — not reflection on any hot path.</summary>
	private static string Setting(string key) =>
		typeof(MauiProgram)
			.Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.First(attribute => attribute.Key == key)
			.Value!;

	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		Ui.Localization.AppLanguage.ApplySaved();
		EntryStyling.Apply();
		ScrollStyling.Apply();
		Ui.Behaviors.NativePress.Register();

		builder
			.UseMauiApp<App>()
			.ConfigureMauiHandlers(handlers =>
			{
#if IOS
				handlers.AddHandler<
					Ui.Components.WalletButton,
					Platforms.iOS.Wallet.WalletButtonHandler
				>();
#endif
			})
			.ConfigureFonts(fonts =>
			{
				// Each weight is its own alias, and each file's internal family
				// name is that same alias — CoreText resolves by the name in
				// the font, so an alias that does not match it silently falls
				// back to the system face and everything just looks wrong.
				fonts.AddFont("SpaceGrotesk.ttf", Theme.Type.Sans);
				fonts.AddFont("SpaceGroteskBold.ttf", Theme.Type.SansBold);
				fonts.AddFont("JetBrainsMono.ttf", Theme.Type.Mono);
				fonts.AddFont("JetBrainsMonoBold.ttf", Theme.Type.MonoBold);
			});

		Register(builder.Services);

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

	/// <summary>
	/// Every type is constructed by a lambda that names its dependencies, not
	/// by the container working them out.
	///
	/// .NET MAUI's performance guidance is blunt about the cost: "Registering
	/// and resolving types with a container has a performance cost because of
	/// the container's use of reflection for creating each type", and it names
	/// factories as the alternative. Writing the `new` out is also the only
	/// form ILC can follow all the way through — a constructor discovered by
	/// reflection is a constructor the trimmer has to be told about.
	///
	/// It costs one line per type and the compiler checks every one of them,
	/// which a container cannot do until the app is already running: the two
	/// launch crashes this app has had were both an unresolvable constructor
	/// that built perfectly.
	/// </summary>
	private static void Register(IServiceCollection services)
	{
		services.AddSingleton<ISessionStore>(_ => new SecureSessionStore());
		services.AddSingleton(_ => new ContactPicker());
		services.AddSingleton(_ => new GmailConsent());
		services.AddSingleton(_ => new BankConsent());
		services.AddSingleton(s => new ProviderSignIn(s.GetRequiredService<StoCashApiClient>()));
		services.AddSingleton(_ => new PublicLinks(WebBaseUrl));

		services.AddSingleton(_ => new HttpClient
		{
			BaseAddress = new Uri(ApiBaseUrl),
			Timeout = TimeSpan.FromSeconds(20),
		});

		services.AddSingleton(s => new StoCashApiClient(
			s.GetRequiredService<HttpClient>(),
			s.GetRequiredService<ISessionStore>()
		));

		RegisterViewModels(services);
		RegisterScreens(services);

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

		services.AddSingleton(s => new SessionGate(
			s.GetRequiredService<ISessionStore>(),
			s.GetRequiredService<IServiceScopeFactory>()
		));

		services.AddSingleton<ISessionFlow>(s => s.GetRequiredService<SessionGate>());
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
