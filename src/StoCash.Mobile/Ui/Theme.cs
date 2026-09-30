namespace StoCash.Mobile.Ui;

/// <summary>
/// The console's palette, taken from web/tailwind.config.ts without
/// reinterpretation. Names describe the material rather than the use, so a
/// token can move between components without its name becoming a lie — the
/// same rule the web theme states, kept here so the two cannot drift into
/// looking like two products.
/// </summary>
internal static class Theme
{
	public static class Paper
	{
		public static readonly Color P50 = Color.FromArgb("#fffbf3"); // card
		public static readonly Color P100 = Color.FromArgb("#f8f0e2"); // page, inputs
		public static readonly Color P200 = Color.FromArgb("#f1e0c4"); // strips, headers
		public static readonly Color P300 = Color.FromArgb("#ecdcc0"); // row rule
		public static readonly Color P400 = Color.FromArgb("#ddc7a0"); // dashed rule
		public static readonly Color P500 = Color.FromArgb("#c9b896"); // label on dark
		public static readonly Color P600 = Color.FromArgb("#a9906f"); // placeholder
	}

	public static class Ink
	{
		public static readonly Color Default = Color.FromArgb("#2b1d12"); // text, borders
		public static readonly Color I700 = Color.FromArgb("#5a4a38"); // secondary text
		public static readonly Color I600 = Color.FromArgb("#7a6a55"); // micro-labels
	}

	public static readonly Color Ember = Color.FromArgb("#c1502f"); // accent, CTA shadow

	// review, destructive
	public static readonly Color Ember600 = Color.FromArgb("#c1442c");
	public static readonly Color Honey = Color.FromArgb("#ffc94d"); // headers, hover
	public static readonly Color Moss = Color.FromArgb("#5c8a3d"); // paid, connected

	/// <summary>
	/// Border weight and corner radii, matching the web theme's borderWidth.3
	/// and its section/card radii.
	/// </summary>
	public static class Metric
	{
		public const double Border = 3;
		public const double BorderThin = 2;
		public const double RadiusSection = 20;
		public const double RadiusCard = 24;
		public const double RadiusControl = 12;
		public const double RadiusPill = 999;
		public const double Gutter = 16;
	}

	/// <summary>
	/// Space Grotesk and JetBrains Mono, the same two faces the web console
	/// loads — taken from its own build output, so the two products cannot end
	/// up on different type.
	///
	/// Weights are separate registered families rather than FontAttributes.Bold:
	/// synthesised bold is a smeared version of the regular face, and these are
	/// static instances cut at 400 and 700 from the variable originals.
	/// </summary>
	public static class Type
	{
		public const string Sans = "SpaceGrotesk";
		public const string SansBold = "SpaceGroteskBold";
		public const string Mono = "JetBrainsMono";
		public const string MonoBold = "JetBrainsMonoBold";
	}

	/// <summary>
	/// The status colours the ledger uses. Kept as one switch so a new payment
	/// state fails to compile here rather than rendering as an untinted row.
	/// </summary>
	public static Color ForStatus(Domain.Payments.PaymentStatus status) =>
		status switch
		{
			Domain.Payments.PaymentStatus.Paid => Moss,
			Domain.Payments.PaymentStatus.NeedsReview => Ember600,
			Domain.Payments.PaymentStatus.Expired => Ink.I600,
			Domain.Payments.PaymentStatus.Failed => Ember600,
			Domain.Payments.PaymentStatus.Pending => Honey,
			_ => Ink.I600,
		};
}
