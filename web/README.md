# sto.cash — web

The frontend for the StoCash API. A **separate service**: its own image, its
own container, its own lifecycle. It shares nothing with the API but the HTTP
contract, and it never dictates that contract — the API is the authority and
this adapts to it.

## Stack

Next.js 16 (App Router) · React 19 · TypeScript strict · Tailwind ·
next-intl · Zod. Nine runtime dependencies, no UI framework, no state manager,
no data-fetching library.

## The two decisions that shape everything

**The browser never sees the session token.** Signing in returns an opaque
`st_…` token; it goes straight into an httpOnly cookie and every API call is
made by the Next server on the user's behalf. A cross-site scripting bug
therefore cannot steal the credential — no script ever holds it — and the API
needs no CORS configuration, because no browser ever contacts it. In Docker the
API is not published at all.

**Server Components by default.** Four client components exist in the whole
app, and each is there for a reason the server cannot cover: clipboard access
and three form states. Everything else renders on the server. That is what
keeps the JavaScript payload small enough to be honest on a cheap VPS.

## Running it

```bash
npm install
cp .env.example .env.local     # point STOCASH_API_URL at the API
npm run dev
```

| Script              |                                                    |
| ------------------- | -------------------------------------------------- |
| `npm run dev`       | Development server on :3000                        |
| `npm run build`     | Production build (standalone output)               |
| `npm run typecheck` | `tsc --noEmit`                                     |
| `npm run format`    | Prettier — tabs, no semicolons, 70 columns         |
| `npm run lint`      | ESLint, `next/core-web-vitals` + `next/typescript` |
| `npm test`          | Vitest                                             |

## Configuration

| Variable          |                                                                                                                    |
| ----------------- | ------------------------------------------------------------------------------------------------------------------ |
| `STOCASH_API_URL` | Where the API lives. Server-side only, never inlined into the client bundle, so it may point at a private address. |
| `PUBLIC_URL`      | This service's own public origin, for absolute redirects.                                                          |

For external sign-in the API must be configured with the **same** origin:

```
OAuth__RedirectBaseUrl=http://localhost:3000
```

The provider redirects the browser back _here_, and this service forwards the
code to the API server-side. Both sides rebuild the identical redirect URI, so
a mismatch is refused by the provider — which is the intended failure. This
arrangement exists because the API's callback answers with JSON, which is right
for an API and useless to a browser; adapting here was cheaper and more correct
than bending the API into serving redirects.

## Pages

| Route                                          |                                                                                                           |
| ---------------------------------------------- | --------------------------------------------------------------------------------------------------------- |
| `/signin`, `/signup`                           | Password and external sign-in                                                                             |
| `/verify-email`                                | Both the "check your inbox" screen and the emailed link's landing page                                    |
| `/`                                            | Payment counts by status                                                                                  |
| `/payments`, `/payments/new`, `/payments/[id]` | List with status filter, create, detail with the token to hand to the payer and the manual review actions |
| `/banks`, `/banks/[id]`                        | Add a bank, then its importable filter and notification formats                                           |
| `/settings`                                    | Account, payout accounts, sign out everywhere, API keys                                                   |
| `/pay/[token]`                                 | **Public** — the payer's page: SEPA QR, PayPal, Satispay                                                  |

## Banks: a catalog, not a source of truth

`lib/banks/catalog.ts` holds a curated list of providers. Picking one pre-fills
the create form and nothing more — every field stays editable, and what gets
created is an ordinary notification source with no reference back to the
catalog.

That is deliberate. The API already models everything needed to recognise a
provider's mail; what it cannot supply is _discoverability_, and nobody should
have to know which domain their bank sends from before they can use the
product. Keeping the catalog inert means a wrong or stale entry produces a
wrong _suggestion_, never a wrong record.

When these entries need curating centrally rather than shipping per install,
the file becomes a `banks` table behind `GET /banks` and the shape is already
the payload.

## The payer's page

`/pay/[token]` is the only public page, and the only one a payer ever sees.

The SEPA QR is built and rendered to SVG **on the server** — the QR library
never reaches the browser, there is no second request, and no layout shift
while an image loads. `lib/pay/epc.ts` enforces the EPC069-12 constraints
itself, because a payload that breaks one is not rejected by a banking app; it
is scanned into a wrong transfer.

Two client components exist here, and both are fire-and-forget. `OpenTracker`
holds the app's **only** `useEffect`, and it earns it: "a human looked at this"
is a browser fact a server render cannot know. `MethodTracker` reports the
chosen method with `keepalive`, so the report survives the navigation to PayPal
or Satispay that follows immediately. Neither awaits anything or renders from a
result — analytics must never stand between someone and paying.

## Tests

Vitest, over the logic that is worth testing without a browser:

- **`lib/safe-redirect.test.ts`** — the open-redirect guard on sign-in's `next`
  parameter. It is attacker-supplied, so `//evil.example`, `/\evil.example`
  and a `javascript:` URL each get their own case.
- **`messages/messages.test.ts`** — key parity, no empty strings, and matching
  interpolation placeholders between Italian and English. A missing key does
  not fail the build: next-intl renders the key itself, so the first sign would
  otherwise be a user reading `banks.templates.hint` on a page.
- **`messages/usage.test.ts`** — every literal `t("…")` in `app/` and
  `components/`, resolved through the namespace its file scoped itself to, and
  checked against the arguments the message declares. Parity alone cannot catch
  either failure: a key missing from _both_ languages passes it, and so does a
  message quoting `{{amount}}` as documentation, which ICU reads as an argument
  nobody supplies — and next-intl answers by rendering the key path.
- **`messages/action-errors.test.ts`** — every error key a Server Action can
  return, read out of the action sources rather than a hand-kept list, resolved
  against both catalogues. This is the half `usage.test.ts` cannot see: the key
  arrives in a variable, so nothing static connects `{ error: "…" }` to the
  `FormError` that renders it.
- **`lib/banks/catalog.test.ts`** — unique ids, required fields, and that every
  sender pattern is anchored on a domain rather than a bare word the API would
  match far too widely.
- **`lib/pay/epc.test.ts`** — the QR payload: field order, the token landing in
  the unstructured remittance line, byte-limit enforcement with a multi-byte
  name, truncation of the capped fields, and refusal of an out-of-range amount.

Components are not unit-tested. They render on the server against the real API,
which the backend's own suite and the Postman collection already exercise end to
end; a jsdom copy of that would test the mock.

## Rendering and memoization

There are six client components in the whole app, and between them they use
`useActionState`, `useFormStatus` and two `useState` — no `useEffect`, no
`useMemo`, no `useCallback`. That is not an oversight: there is no derived
state and no list rendering on the client to memoize, because the pages render
on the server.

Memoization is handled by the **React Compiler**, enabled in `next.config.ts`.
It rewrites components at build time to cache what would otherwise recompute,
everywhere, including code written later. Writing `useMemo` by hand on top of
it would add noise the compiler already covers — and in the places where
nothing recomputes, cost rather than saving.

Verified rather than assumed: building with the compiler off and on, the
compiler's `useMemoCache` appears in the client chunk only when it is enabled.

## Known gap

There is no bank _list_: the API exposes `GET /notification-sources/{id}` but
no collection endpoint, unlike payments and API keys which both have one. So
`/banks` is the add flow, and a source is reachable afterwards only by its own
URL. Faking a list client-side — remembering ids in a cookie — would be a
per-browser fiction that breaks on the next device, so it is not done. The page
gains a list the day the endpoint exists, and nothing else changes.

## i18n

Italian and English, `messages/*.json`, key parity enforced by test. The
locale is a cookie rather than a URL segment, so a shared link opens in the
reader's language, not the sharer's. Server Actions return message _keys_, not
sentences, so translation happens where the locale is known.

Those keys are **absolute paths into the catalogue** — `payments.amountPositive`,
`common.genericError` — and `FormError` is the single component that resolves
them, from the root. That is the whole rule, and it exists because the obvious
alternative silently breaks: a form translating `state.error` with its own
namespaced `t` turns `common.genericError` into `payments.common.genericError`,
which next-intl renders verbatim. The user reads a key, and nothing anywhere
reports an error.
