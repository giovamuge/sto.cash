using StoCash.Domain.Notifications;

namespace StoCash.Api.Contracts;

/// <param name="Address">
/// The caller's own mailbox, the one their forwarding filter runs in. StoCash
/// never connects to it — it is here to tell connected mailboxes apart and to
/// show the forwarding confirmation to the right person.
/// </param>
/// <param name="Provider">Which filter format that mailbox needs.</param>
public sealed record CreateConnectedMailboxRequest(string Address, FilterFormat Provider);
