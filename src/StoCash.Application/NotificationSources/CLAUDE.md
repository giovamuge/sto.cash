# Notification sources (detection behind payout accounts)

A NotificationSource is one bank's sender on one ConnectedMailbox. The owner
never meets it as such: web and mobile show only payout accounts, and turn
detection on per account (PUT/DELETE /payout-accounts/{id}/detection,
AccountDetectionService). The link is PayoutAccount.NotificationSourceId —
many accounts, one source — because a bank's notification rarely says which
of two accounts there the money reached. Sources are unique per (mailbox,
sender): enabling detection on a second account at the same bank finds and
shares the existing one; the source goes when its last account lets go of it.
Nothing in reconciliation reads the link.

Folder direction inside Application: NotificationSources uses Mailboxes (the
mailbox a source hangs on, its ingest address), never the reverse. Anything
Mailboxes needs about a source's world - MessageAttribution, the verification
probe - therefore lives in Mailboxes/.

Per-source extraction labels and ExtractionTemplates are in
src/StoCash.Email/Parsing/CLAUDE.md; the generated Gmail/Sieve filter formats
in src/StoCash.Email/Filters/CLAUDE.md.

## The owner's filter, and the probe (Cloud mode)

The owner writes the forwarding filter by hand in their own mail. A generated
one (GET /connected-mailboxes/{id}/filter, every sender ORed with the
[StoCash-Verify] marker, Gmail's with shouldNeverSpam — Gmail silently never
forwards mail it filed as spam) is an optional tool, not a step: importing
Gmail's XML failed for the owner, so nothing may depend on it.

Verification is an active OTP self-test, not a wait for real traffic, and it
belongs to the mailbox, not to a bank: ConnectedMailbox carries the code
(VerificationCode) and the words the owner's filter looks for
(ProbeKeywords). POST /connected-mailboxes/{id}/send-probe mints a fresh code
and mails the probe — marker and code in the subject, the declared words in
the body — to the owner's own address; if their filter forwards it, it lands
on the ingest address, MailboxVerificationService (in Mailboxes/, with VerificationProbeSender and
MessageAttribution: the verification belongs to the mailbox) finds the code
among that account's mailboxes before payment parsing runs, and connects the
mailbox and every bank on it. A mailbox with no bank can be proven.

The probe comes from sto.cash, never from the bank, so it can only pass a
filter that matches words (the owner declares them, PUT
/connected-mailboxes/{id}/probe-keywords, and the probe carries them) or one
that also lets the marker through as an OR. The words go to an address the
owner typed and nobody verified: at most 5 single-line phrases of 60
characters, and send-probe is rate limited — keep it that way, or the probe
becomes a relay.

The probe is sent when the owner says the filter is in place, never at
creation. The sequence Google imposes: create the ConnectedMailbox → the owner
adds its ingest address in Gmail → Google mails a confirmation to it, which
ForwardingConfirmationService intercepts and stores on the mailbox → the owner
confirms in Gmail and declares so in the client (nothing on our side can see
it; the client says what is being declared and whose the responsibility is)
→ the owner writes the filter → send-probe. A bank added to a connected
mailbox is Connected at once; what no probe proves is the bank's own sender,
which FirstNotificationAt (its first real message) shows.

Gmail only executes forwardTo for a destination address already verified
through that flow, so the confirmation is a hard prerequisite rather than a
nicety. A Workspace tenant may forbid external forwarding outright, in which
case the confirmation never arrives and nothing fails visibly; a mailbox
Pending past IngestOptions.ForwardingConfirmationTimeout is reported as
forwardingBlocked rather than left Pending for ever.

Google's confirmation runs before source matching and never reaches
reconciliation: it is Google talking about a mailbox, not a bank talking
about money.

## SelfHosted mode

A source is created already Connected and no probe email is sent — there is
no untrusted forwarding hop to prove, since the operator's own IMAP
credentials already establish mailbox access. ConnectedMailboxService
.SendProbeAsync is a no-op in this mode, as it is for a direct connection.
