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
