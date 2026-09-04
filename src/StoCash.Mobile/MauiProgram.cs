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

		// Microsoft.Extensions.DependencyInjection does not synthesise Func<T>
		// factories — that is an Autofac feature — so a constructor asking for
		// one fails to resolve at runtime with nothing caught at build time.
		// A screen needs a fresh sheet per presentation, so the factory is
		// registered explicitly rather than the dependency being smuggled in
		// as an IServiceProvider.
		Factory<SignInScreen>(services);
		Factory<RegisterScreen>(services);
		Factory<PaymentsScreen>(services);
		Factory<PayoutAccountsScreen>(services);
		Factory<SourcesScreen>(services);
		Factory<SettingsScreen>(services);
		Factory<PaymentDetailScreen>(services);
		Factory<SourceDetailScreen>(services);
		Factory<CreatePaymentSheet>(services);
		Factory<CreatePayoutAccountSheet>(services);
		Factory<CreateSourceSheet>(services);

		services.AddSingleton(s => new SessionGate(
			s.GetRequiredService<ISessionStore>(),
			s.GetRequiredService<Func<SignInScreen>>(),
			s.GetRequiredService<Func<PaymentsScreen>>(),
			s.GetRequiredService<Func<PayoutAccountsScreen>>(),
			s.GetRequiredService<Func<SourcesScreen>>(),
			s.GetRequiredService<Func<SettingsScreen>>()
		));

		services.AddSingleton<ISessionFlow>(s => s.GetRequiredService<SessionGate>());
	}

	private static void RegisterViewModels(IServiceCollection services)
	{
		services.AddSingleton(s => new SignInViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionStore>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddSingleton(s => new RegisterViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionStore>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddSingleton(s => new PaymentsViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddSingleton(s => new PayoutAccountsViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddSingleton(s => new SourcesViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddSingleton(s => new ProfileViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddTransient(s => new SourceDetailViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddTransient(s => new PaymentDetailViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ISessionFlow>()
		));

		services.AddTransient(s => new CreatePaymentViewModel(
			s.GetRequiredService<StoCashApiClient>(),
			s.GetRequiredService<ContactPicker>()
		));

		services.AddTransient(_ => new CreateSourceViewModel());

		services.AddTransient(s => new CreatePayoutAccountViewModel(
			s.GetRequiredService<StoCashApiClient>()
		));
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
			s.GetRequiredService<Func<CreatePaymentSheet>>(),
			s.GetRequiredService<Func<PaymentDetailScreen>>()
		));

		services.AddSingleton(s => new PayoutAccountsScreen(
			s.GetRequiredService<PayoutAccountsViewModel>(),
			s.GetRequiredService<Func<CreatePayoutAccountSheet>>()
		));

		services.AddSingleton(s => new SourcesScreen(
			s.GetRequiredService<SourcesViewModel>(),
			s.GetRequiredService<Func<CreateSourceSheet>>(),
			s.GetRequiredService<Func<SourceDetailScreen>>()
		));

		services.AddSingleton(s => new SettingsScreen(s.GetRequiredService<ProfileViewModel>()));

		services.AddTransient(s => new SourceDetailScreen(
			s.GetRequiredService<SourceDetailViewModel>()
		));

		services.AddTransient(s => new PaymentDetailScreen(
			s.GetRequiredService<PaymentDetailViewModel>()
		));

		services.AddTransient(s => new CreatePaymentSheet(
			s.GetRequiredService<CreatePaymentViewModel>()
		));

		services.AddTransient(s => new CreatePayoutAccountSheet(
			s.GetRequiredService<CreatePayoutAccountViewModel>()
		));

		services.AddTransient(s => new CreateSourceSheet(
			s.GetRequiredService<SourcesViewModel>(),
			s.GetRequiredService<CreateSourceViewModel>()
		));
	}

	/// <summary>
	/// Registers `Func&lt;T&gt;` as a resolve of T, deferred to the moment it is
	/// called. Generic over a type named at the call site, so ILC generates the
	/// instantiation ahead of time and nothing is discovered at runtime.
	/// </summary>
	private static void Factory<T>(IServiceCollection services)
		where T : class
	{
		services.AddSingleton<Func<T>>(s => s.GetRequiredService<T>);
	}
}
