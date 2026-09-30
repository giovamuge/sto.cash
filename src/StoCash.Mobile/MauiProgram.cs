using Microsoft.Extensions.Logging;
using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.Ui;
using StoCash.Mobile.Ui.Handlers;
using StoCash.Mobile.Ui.Navigation;
using StoCash.Mobile.ViewModels;
using StoCash.Mobile.Views;

namespace StoCash.Mobile;

public static class MauiProgram
{
	/// <summary>
	/// Where the API lives. A constant for now, and the first thing to become
	/// configuration once there is more than one environment to point at.
	/// </summary>
	private const string ApiBaseUrl = "http://localhost:5145";

	/// <summary>
	/// The console's public origin: what payment and profile links point at.
	/// Separate from the API address, which a payer never sees.
	/// </summary>
	private const string WebBaseUrl = "http://localhost:3000";

	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		EntryStyling.Apply();

		builder
			.UseMauiApp<App>()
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
		Factory<PaymentsScreen>(services);
		Factory<PayoutAccountsScreen>(services);
		Factory<LinkScreen>(services);
		Factory<DetectionScreen>(services);
		Factory<SettingsScreen>(services);
		Factory<PaymentDetailScreen>(services);
		Factory<ScheduleScreen>(services);
		Factory<RecurringScreen>(services);
		Factory<ConnectScreen>(services);
		Factory<SourceDetailScreen>(services);
		Factory<RequestSheet>(services);
		Factory<PayoutMethodSheet>(services);

		services.AddSingleton(s => new SessionGate(
			s.GetRequiredService<ISessionStore>(),
			s.GetRequiredService<Func<SignInScreen>>(),
			s.GetRequiredService<Func<PaymentsScreen>>(),
			s.GetRequiredService<Func<PayoutAccountsScreen>>(),
			s.GetRequiredService<Func<LinkScreen>>(),
			s.GetRequiredService<Func<DetectionScreen>>(),
			s.GetRequiredService<Func<SettingsScreen>>()
		));

		services.AddSingleton<ISessionFlow>(s => s.GetRequiredService<SessionGate>());
	}

#if DEBUG
	/// <summary>
	/// Development only: the screens a simulator run can open by name
	/// (STOCASH_DEBUG_ROUTE), so each can be looked at without tapping to it.
	/// </summary>
	internal static Func<string, INavigation, Task> DebugRoutes(IServiceProvider services) =>
		async (route, navigation) =>
		{
			var parts = route.Split(':', 2);
			switch (parts[0])
			{
				case "connect":
					var connect = services.GetRequiredService<ConnectScreen>();
					connect.Start(sourceId: parts.Length > 1 ? Guid.Parse(parts[1]) : null);
					await navigation.PushAsync(connect);
					break;
				case "request":
					await navigation.PushModalAsync(services.GetRequiredService<RequestSheet>());
					break;
				case "recurring":
					await navigation.PushAsync(services.GetRequiredService<RecurringScreen>());
					break;
				case "payment":
					var payment = services.GetRequiredService<PaymentDetailScreen>();
					payment.PaymentId = Guid.Parse(parts[1]);
					await navigation.PushAsync(payment);
					break;
				case "method":
					var sheet = services.GetRequiredService<PayoutMethodSheet>();
					sheet.Prepare(
						Client.Rules.PayoutKind.Bank,
						parts.Length > 1 ? parts[1] : null,
						null,
						"Mario Rossi"
					);
					await navigation.PushModalAsync(sheet);
					break;
			}
		};
#endif

	private static void RegisterViewModels(IServiceCollection services)
	{
		static StoCashApiClient Api(IServiceProvider s) => s.GetRequiredService<StoCashApiClient>();
		static ISessionFlow Flow(IServiceProvider s) => s.GetRequiredService<ISessionFlow>();

		services.AddSingleton(s => new SignInViewModel(
			Api(s),
			s.GetRequiredService<ISessionStore>(),
			Flow(s)
		));
		services.AddSingleton(s => new RegisterViewModel(
			Api(s),
			s.GetRequiredService<ISessionStore>(),
			Flow(s)
		));

		// One per tab: each section keeps its own state while the app runs.
		services.AddSingleton(s => new PaymentsViewModel(Api(s), Flow(s)));
		services.AddSingleton(s => new PayoutAccountsViewModel(Api(s), Flow(s)));
		services.AddSingleton(s => new LinkViewModel(
			Api(s),
			Flow(s),
			s.GetRequiredService<PublicLinks>()
		));
		services.AddSingleton(s => new DetectionViewModel(Api(s), Flow(s)));
		services.AddSingleton(s => new ProfileViewModel(Api(s), Flow(s)));

		// One per push or presentation: a detail screen shows one thing.
		services.AddTransient(s => new PaymentDetailViewModel(
			Api(s),
			Flow(s),
			s.GetRequiredService<PublicLinks>()
		));
		services.AddTransient(s => new RecurringViewModel(Api(s), Flow(s)));
		services.AddTransient(s => new ConnectViewModel(Api(s), Flow(s)));
		services.AddTransient(s => new SourceDetailViewModel(Api(s), Flow(s)));
		services.AddTransient(s => new RequestViewModel(Api(s)));
		services.AddTransient(s => new PayoutMethodViewModel(Api(s)));
	}

	private static void RegisterScreens(IServiceCollection services)
	{
		services.AddSingleton(s => new SignInScreen(
			s.GetRequiredService<SignInViewModel>(),
			s.GetRequiredService<Func<RegisterScreen>>()
		));

		services.AddSingleton(s => new RegisterScreen(s.GetRequiredService<RegisterViewModel>()));

		services.AddSingleton(s => new PaymentsScreen(
			s.GetRequiredService<PaymentsViewModel>(),
			s.GetRequiredService<Func<RequestSheet>>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>(),
			s.GetRequiredService<Func<RecurringScreen>>(),
			s.GetRequiredService<Func<ScheduleScreen>>()
		));

		services.AddSingleton(s => new PayoutAccountsScreen(
			s.GetRequiredService<PayoutAccountsViewModel>(),
			s.GetRequiredService<Func<PayoutMethodSheet>>(),
			s.GetRequiredService<Func<ConnectScreen>>()
		));

		services.AddSingleton(s => new LinkScreen(
			s.GetRequiredService<LinkViewModel>(),
			s.GetRequiredService<Func<PayoutMethodSheet>>()
		));

		services.AddSingleton(s => new DetectionScreen(
			s.GetRequiredService<DetectionViewModel>(),
			s.GetRequiredService<Func<ConnectScreen>>(),
			s.GetRequiredService<Func<SourceDetailScreen>>()
		));

		services.AddSingleton(s => new SettingsScreen(s.GetRequiredService<ProfileViewModel>()));

		services.AddTransient(s => new PaymentDetailScreen(
			s.GetRequiredService<PaymentDetailViewModel>(),
			s.GetRequiredService<Func<ScheduleScreen>>()
		));

		services.AddTransient(s => new ScheduleScreen(
			s.GetRequiredService<RecurringViewModel>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>()
		));

		services.AddTransient(s => new RecurringScreen(
			s.GetRequiredService<RecurringViewModel>(),
			s.GetRequiredService<Func<ScheduleScreen>>()
		));

		services.AddTransient(s => new ConnectScreen(s.GetRequiredService<ConnectViewModel>()));

		services.AddTransient(s => new SourceDetailScreen(
			s.GetRequiredService<SourceDetailViewModel>()
		));

		services.AddTransient(s => new RequestSheet(
			s.GetRequiredService<RequestViewModel>(),
			s.GetRequiredService<ContactPicker>()
		));

		services.AddTransient(s => new PayoutMethodSheet(
			s.GetRequiredService<PayoutMethodViewModel>()
		));
	}

	private static void Factory<T>(IServiceCollection services)
		where T : class
	{
		services.AddSingleton<Func<T>>(s => s.GetRequiredService<T>);
	}
}
