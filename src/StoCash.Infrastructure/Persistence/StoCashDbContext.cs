using Microsoft.EntityFrameworkCore;
using StoCash.Domain.Banking;
using StoCash.Domain.Codes;
using StoCash.Domain.Mailboxes;
using StoCash.Domain.Notifications;
using StoCash.Domain.Payments;
using StoCash.Domain.Payouts;
using StoCash.Domain.Plans;
using StoCash.Domain.Profiles;
using StoCash.Domain.Schedules;
using StoCash.Infrastructure.Persistence.Configurations;
using StoCash.Infrastructure.Persistence.Converters;

namespace StoCash.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context for StoCash. Per-entity mapping lives in
/// <see cref="IEntityTypeConfiguration{TEntity}"/> classes under
/// Configurations/ rather than inline here, so this file stays a table of
/// contents and each entity's mapping is independently readable.
///
/// Configurations are registered explicitly instead of via
/// ApplyConfigurationsFromAssembly: assembly scanning is reflection the
/// trimmer cannot see through, and the explicit list costs nothing.
/// </summary>
public sealed class StoCashDbContext(DbContextOptions<StoCashDbContext> options)
	: DbContext(options)
{
	public DbSet<Payment> Payments => Set<Payment>();
	public DbSet<NotificationSource> NotificationSources => Set<NotificationSource>();
	public DbSet<ConnectedMailbox> ConnectedMailboxes => Set<ConnectedMailbox>();
	public DbSet<MailboxCheckpoint> MailboxCheckpoints => Set<MailboxCheckpoint>();
	public DbSet<ExtractionTemplate> ExtractionTemplates => Set<ExtractionTemplate>();
	public DbSet<PayoutAccount> PayoutAccounts => Set<PayoutAccount>();
	public DbSet<PaymentLinkEvent> PaymentLinkEvents => Set<PaymentLinkEvent>();
	public DbSet<PayeeProfile> PayeeProfiles => Set<PayeeProfile>();
	public DbSet<ProfileAvatar> ProfileAvatars => Set<ProfileAvatar>();
	public DbSet<PaymentNotice> PaymentNotices => Set<PaymentNotice>();
	public DbSet<PaymentSchedule> PaymentSchedules => Set<PaymentSchedule>();
	public DbSet<MailboxCredential> MailboxCredentials => Set<MailboxCredential>();
	public DbSet<InboxEntry> InboxEntries => Set<InboxEntry>();
	public DbSet<PaymentCode> PaymentCodes => Set<PaymentCode>();
	public DbSet<Subscription> Subscriptions => Set<Subscription>();
	public DbSet<BankConnection> BankConnections => Set<BankConnection>();
	public DbSet<BankAuthorization> BankAuthorizations => Set<BankAuthorization>();
	public DbSet<BankCreditSeen> BankCreditsSeen => Set<BankCreditSeen>();

	/// <summary>
	/// Every date is an instant stored as an integer (<see cref="UtcInstantConverter"/>),
	/// by rule rather than column by column, so a new date column cannot be
	/// the one that falls back to text and cannot be sorted in the database.
	/// </summary>
	protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
		configurationBuilder.Properties<DateTimeOffset>().HaveConversion<UtcInstantConverter>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfiguration(new PaymentConfiguration());
		modelBuilder.ApplyConfiguration(new BankConnectionConfiguration());
		modelBuilder.ApplyConfiguration(new BankAuthorizationConfiguration());
		modelBuilder.ApplyConfiguration(new BankCreditSeenConfiguration());
		modelBuilder.ApplyConfiguration(new NotificationSourceConfiguration());
		modelBuilder.ApplyConfiguration(new ConnectedMailboxConfiguration());
		modelBuilder.ApplyConfiguration(new MailboxCheckpointConfiguration());
		modelBuilder.ApplyConfiguration(new ExtractionTemplateConfiguration());
		modelBuilder.ApplyConfiguration(new PayoutAccountConfiguration());
		modelBuilder.ApplyConfiguration(new PaymentLinkEventConfiguration());
		modelBuilder.ApplyConfiguration(new PayeeProfileConfiguration());
		modelBuilder.ApplyConfiguration(new ProfileAvatarConfiguration());
		modelBuilder.ApplyConfiguration(new PaymentNoticeConfiguration());
		modelBuilder.ApplyConfiguration(new PaymentScheduleConfiguration());
		modelBuilder.ApplyConfiguration(new MailboxCredentialConfiguration());
		modelBuilder.ApplyConfiguration(new InboxEntryConfiguration());
		modelBuilder.ApplyConfiguration(new PaymentCodeConfiguration());
		modelBuilder.ApplyConfiguration(new SubscriptionConfiguration());
	}
}
