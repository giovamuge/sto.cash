using StoCash.Mobile.Client;
using StoCash.Mobile.Services;
using StoCash.Mobile.ViewModels;
using StoCash.Mobile.Views;

namespace StoCash.Mobile;

/// <summary>The view models, each with its dependencies named — see <see cref="Register"/>.</summary>
public static partial class MauiProgram
{
	private static void RegisterViewModels(IServiceCollection services)
	{
		static StoCashApiClient Api(IServiceProvider s) => s.GetRequiredService<StoCashApiClient>();
		static ISessionFlow Flow(IServiceProvider s) => s.GetRequiredService<ISessionFlow>();

		services.AddScoped(s => new SignInViewModel(
			Api(s),
			s.GetRequiredService<ISessionStore>(),
			Flow(s),
			s.GetRequiredService<ProviderSignIn>()
		));
		services.AddScoped(s => new RegisterViewModel(
			Api(s),
			s.GetRequiredService<ISessionStore>(),
			Flow(s)
		));
		// A fresh one each time: a link asked for earlier is not this visit's state.
		services.AddTransient(s => new ForgotPasswordViewModel(Api(s)));

		// One per tab: each section keeps its own state while the app runs.
		services.AddScoped(s => new PaymentsViewModel(Api(s), Flow(s)));
		services.AddScoped(s => new HomeViewModel(
			Api(s),
			Flow(s),
			s.GetRequiredService<PublicLinks>()
		));
		services.AddScoped(s => new PayoutAccountsViewModel(Api(s), Flow(s)));
		services.AddScoped(s => new LinkViewModel(
			Api(s),
			Flow(s),
			s.GetRequiredService<PublicLinks>()
		));
		services.AddScoped(s => new MailViewModel(Api(s), Flow(s)));
		services.AddScoped(s => new ProfileViewModel(Api(s), Flow(s)));

		// One per push or presentation: a detail screen shows one thing.
		services.AddTransient(s => new PaymentDetailViewModel(
			Api(s),
			Flow(s),
			s.GetRequiredService<PublicLinks>()
		));
		services.AddTransient(s => new RecurringViewModel(Api(s), Flow(s)));
		services.AddScoped(s => new CodesViewModel(
			Api(s),
			Flow(s),
			s.GetRequiredService<PublicLinks>()
		));
		services.AddTransient(s => new ConnectViewModel(Api(s), Flow(s)));
		services.AddTransient(s => new SourceDetailViewModel(Api(s), Flow(s)));
		services.AddTransient(s => new RequestViewModel(Api(s)));
		services.AddTransient(s => new PayoutMethodViewModel(Api(s)));
	}
}
