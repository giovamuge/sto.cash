# Notification sources (bank/provider onboarding)

Endpoints under /notification-sources let a user register a source, get a
ready-to-import filter for their own mailbox, and verify it actually works,
without StoCash ever touching that mailbox via API/OAuth.

Per-source extraction labels and ExtractionTemplates are in
src/StoCash.Email/Parsing/CLAUDE.md; the generated Gmail/Sieve filter formats
in src/StoCash.Email/Filters/CLAUDE.md. Every generated filter matches the
source's sender OR the [StoCash-Verify] marker, and the Gmail one must set
shouldNeverSpam — Gmail silently never forwards mail it filed as spam.

## OTP self-test (Cloud mode)

Verification is an active OTP self-test, not a wait for real traffic. A random
code is sent as a probe email (marker + code) to the mailbox the source
belongs to; if the filter works, it round-trips back to StoCash's own IMAP
mailbox; EmailIngestionPipeline checks every incoming message for a pending
code before payment parsing runs, and flips the source to Connected on match.

The probe is sent by POST /notification-sources/{id}/send-probe, not by
create. Order is the whole point: at creation the user has not been shown
the filter, let alone imported it, so a probe sent then is never forwarded
and verification hangs — which is what the default path used to do. The
sequence Google imposes is: create the ConnectedMailbox (no probe) → user
adds its ingest address in Gmail → Google mails a confirmation code to that
address, which ForwardingConfirmationService intercepts and stores on the
mailbox so it can be shown to the right person → user pastes it into Gmail
→ user imports the filter → send-probe. Steps up to the paste happen once
per mailbox.

The probe proves the mailbox, not one bank: its forwarding, and the marker
half every filter for that mailbox carries. Banks chosen together get one
rule (GET /connected-mailboxes/{id}/filter, every sender ORed with the
marker), and the probe connects the mailbox and every bank on it. A bank
added to a connected mailbox is Connected at once with no probe of its own —
another would prove nothing more. What no probe proves is the bank's own
sender half; FirstNotificationAt, set by the first message from that sender,
is what the client shows for it ("waiting for the first notification").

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

NotificationSourceService skips all of this: a source is created already
Connected and no probe email is sent — there is no untrusted forwarding hop to
prove, since the operator's own IMAP credentials already establish mailbox
access. SendProbeAsync is a no-op in this mode.
