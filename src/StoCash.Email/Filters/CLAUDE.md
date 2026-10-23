# Mail filter generators

Loaded when working on the generated Gmail/Sieve/manual filters.

Two importable filter formats, chosen deliberately because neither needs
OAuth against the end user's mailbox:

- Gmail — GmailFilterXmlGenerator builds an Atom feed (Settings → Filters
  → Import filters). Schema verified against a real, confirmed-working
  Gmail export: id/updated required at both feed and entry level, plus an
  author block — Atom (RFC 4287) requires them, and Gmail's import
  silently rejects a file missing them.
- Sieve (RFC 5228) — SieveFilterGenerator builds a plain-text script for
  self-hosted/Sieve-capable providers (e.g. Dovecot+ManageSieve, Fastmail).
- Any other provider — plain-text manual instructions (criteria + forward
  address), no generated file.

Every generated filter matches the source's own sender pattern OR a fixed
subject marker ([StoCash-Verify]) — same filter, two ways in. The Gmail
filter also sets shouldNeverSpam, and that is not optional: Gmail does not
forward a message it filed as spam and reports nothing when it doesn't, so
without it a bank notification classified as spam silently never arrives —
and neither does the verification probe, so the source never connects to
reveal the problem. Optional
ContentKeywords narrow the sender match further (sender AND any of these
keywords in the body) for banks whose notifications need more than a bare
domain match; Gmail expresses this via a hasTheWord query, Sieve via the
RFC 5173 body extension (only required when keywords are set).

Keep the Gmail hasTheWord query as short as valid Gmail search syntax
allows: {a b c} is documented shorthand for (a OR b OR c) — use it instead
of spelling out OR between every keyword — and from:@domain needs no
parentheses around a single value. Only quote a keyword if it's a
multi-word phrase. XML attributes here are single-quote delimited, so
escape only &, <, >, and ' — not " (double quotes stay raw and unescaped,
matching real Gmail exports; they're not the attribute delimiter).
