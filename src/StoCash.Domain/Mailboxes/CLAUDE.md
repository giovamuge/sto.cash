# Ingest addresses

ConnectedMailbox owns one derived ingest address per connected mailbox — a
version prefix plus the first eight bytes of HMACSHA256(Ingest:ServerKey,
mailboxId), base32-encoded on the Ingest:Domain catch-all. Nothing is
provisioned; the address is a pure function of the mailbox id and the inbound
direction is an indexed lookup on the stored local part, since an HMAC cannot
be inverted.

IngestAddress.Resolve distinguishes three outcomes and the middle one is the
point: an address issued under a rotated key is Retired, not Unknown, so its
owner can be told to redo the setup rather than have their mail silently
dropped.

The address only has to answer whose message this is; which bank it is is
resolved afterwards, among that account's own sources.

# The sto.cash inbox

InboxEntry is the owner's view of what reached a mailbox's ingest address:
sender, subject, date, kind, and the reconciliation outcome. It is written by
EmailIngestionPipeline for every attributed message (MailboxInbox) and never
for an unattributed one. Only a ProviderMessage keeps its body —
TryKeepBody refuses every other kind, so a bank notification's amounts and
names cannot end up here by mistake. Retention is in the entity (body and
entry expiry). The purge (MailboxInbox.PurgeExpiredAsync) runs once per
ingestion run, up front, and once per relayed message — never per recorded
message and never on an in-process timer. Reading hides what has expired
whether or not it has been purged yet.
The privacy exception this makes is recorded in the root CLAUDE.md.
