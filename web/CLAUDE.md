@AGENTS.md

# UI rules (every change)

Tokens, not literals:

- colours, radii, font sizes and spacing come from tailwind.config.ts; no
  `text-[Npx]`, `rounded-[Npx]`, `tracking-[…]`, hex or one-off spacing in
  components. Layout geometry is not a token: grid templates, `ch` reading
  widths, percentages, `em` and fixed sizes such as a QR code stay inline;
- text is at least 12px, uppercase labels at least 11px, inputs 16px below
  `sm` (iOS zooms into smaller ones);
- every text/background pair is at least 4.5:1 (3:1 for 18px+ or bold 14px+).

Components before markup: reuse components/ui (Button, ButtonLink, Badge,
Tag, pillClasses, Field, Section, FormError/FormSuccess). A pattern written
twice becomes a component; never copy a class string. A new font-size token
is also added to the list in lib/cn.ts, or tailwind-merge drops it.

Every screen and action has its states:

- every segment with a page has a `loading.tsx` built on
  components/ui/skeleton (the nearest boundary to the segment that changes is
  the one a navigation shows); errors are caught by `(app)/error.tsx` inside
  the console and `app/error.tsx` everywhere else; unknown ids call
  `notFound()`, rendered by `(app)/not-found.tsx` or `app/not-found.tsx`;
- every submit shows pending and blocks double submit (useFormStatus);
- lists have an empty state with the next action; disabled controls say why
  — better, stay enabled and show the error on the field (`Field error`).

Accessibility:

- one `<h1>` per page, sections titled with `<h2>`;
- every control has a label; hints and errors are wired with
  `aria-describedby` and `aria-invalid`; errors name the field;
- buttons with the same text carry distinct accessible names;
- focus is visible and moved deliberately when a step hides the focused
  element; touch targets at least 44px on public pages;
- status changes (copied, saved) are announced (`role="status"`).

Next/React:

- internal navigation through `next/link` (ButtonLink included), never `<a>`;
- Server Components by default; "use client" only for browser APIs or state,
  as low in the tree as possible; no manual useMemo/useCallback (React
  Compiler);
- new client strings live in a namespace passed to `<Messages>`.

Verify before done: `npm test`, `npm run lint`, `npm run typecheck`,
`npm run e2e`. A visual change updates the snapshots on purpose
(`npm run e2e -- --update-snapshots`) and the diff is reviewed; the axe
summaries may only shrink.
