# Apple Human Interface Guidelines — the iPhone rules StoCash follows

Distilled on 2026-10-01 from the full HIG (developer.apple.com/design/
human-interface-guidelines, read through its DocC JSON: 69 iOS-relevant pages —
foundations, patterns, components, inputs — in full, platform tables aside).
The HIG was last revised in September 2026 and assumes iOS 26 and Liquid Glass.

These are rules to apply, not a summary to admire. Where StoCash deliberately
departs from one, the departure is written down in the audit at the end, with
its reason. A departure nobody wrote down is a bug.

## Principles (the HIG's own eight, in one line each)

Purpose — make the core task great. Agency — no locked flows, everything
escapable and recoverable. Responsibility — transparent, minimal data.
Familiarity — system patterns, consistent behaviour. Flexibility — Dynamic
Type, Dark Mode, VoiceOver, every input. Simplicity — every element earns its
place. Craft — details. Delight — never at the cost of the task.

## Layout and touch

- Most important content top and leading; group with space, shapes or
  separators; progressive disclosure over everything-at-once.
- Respect safe areas. Content extends under bars; controls float above it on
  Liquid Glass, separated by the system **scroll edge effect** — not by a
  solid or tinted bar background.
- Decide layout by size class, never by device or orientation. Keep
  functionality identical across sizes.
- Hit targets at least **44×44 pt**. Space between controls matters as much:
  ~12 pt around bezeled elements, ~24 pt around unbezeled ones.
- Reachability: primary controls in the middle or bottom of the screen;
  support swipe-back and swipe actions in rows.

## Typography and Dynamic Type

- iOS default body 17 pt, minimum 11 pt. Avoid Ultralight/Thin/Light.
- Few typefaces. A custom brand font is fine for headings; system font for
  body and captions is the safer default. A custom font must implement
  Dynamic Type and Bold Text exactly like the system font.
- Layout must survive every text size up to AX5: rows grow instead of
  clipping, side-by-side items stack, truncation stays minimal, hierarchy
  stays the same. Test with Larger Accessibility Sizes on.
- Interface icons that carry meaning scale with text.

## Color, Dark Mode, materials

- Never use one color for two meanings; never rely on color alone (add text,
  shape or symbol).
- Every custom color needs light, dark and increased-contrast variants.
  Contrast at least 4.5:1, aim for 7:1 for small text.
- People expect apps to follow the system appearance. **No app-specific
  appearance setting.** Prefer system background/label colors, which also
  handle base vs elevated backgrounds in modals.
- Accent/brand color sparingly: primary actions, status, the selected tab.
  Brand color belongs in the content layer, scrolling under the glass.
- Liquid Glass is for the control layer only (bars, sheets' controls) — never
  in content. Don't tint bars or toolbars; don't color their labels like the
  content beneath.

## Icons

- SF Symbols first: consistent weight with adjacent text, automatic Dynamic
  Type, Dark Mode and RTL. Tab bars prefer the **filled** variant; toolbars
  the outline one. Don't supply selected-state icons for standard bars.
- Custom icons: vector (SVG/PDF), consistent stroke and optical size,
  optically centered, and an accessibility label.

## Navigation

- **Tab bar** = navigation between top-level sections, never actions. Always
  visible (except under a modal). Few tabs, one-word labels, no disabled or
  hidden tabs (explain an empty section instead). Badges only for critical
  information.
- **Navigation bar / toolbar**: title under ~15 characters, never the app
  name. Large title on top-level screens, collapsing on scroll. Standard Back
  and Close symbols — no "Back"/"Close" text labels. At most one prominent
  (primary) action, on the trailing side. Prefer borderless system symbols.
- **Search**: if important, give it a primary place (tab, bottom toolbar, or
  inline above the list it filters).

## Modality

- Modal only with a clear benefit; short and simple; never an app within the
  app; one modal at a time, never a modal on a modal.
- Always an obvious way out: on iPhone a button in the top bar and swipe
  down. If dismissing loses entered content, confirm with an action sheet
  offering to keep it.
- Name the modal's task in its title.
- **Sheets** for scoped tasks: **Cancel on the leading edge, Done on the
  trailing edge** of the top bar; never Done alone; never all three of
  Cancel/Done/Back. Support swipe to dismiss; include a grabber if resizable;
  consider the medium detent for progressive disclosure.
- **Full screen** for complex multistep tasks or immersive media.
- **Alerts**: sparingly, for critical actionable information only; never at
  launch; not for undoable everyday actions. Title says what happened;
  buttons are verbs ("Delete", "Send"), "Cancel" for cancel, "OK" only in
  purely informational alerts; destructive style only for a destruction the
  person did not deliberately choose.
- **Action sheets**, not alerts and not menus, for choices about an action
  the person started; destructive choices on top, Cancel at the bottom; never
  scrolling.
- No popovers in compact width — use a sheet.

## Controls

- **Buttons**: one or two prominent buttons per view at most; distinguish the
  preferred choice by style, not size; verb labels; every custom button has a
  pressed state; slow actions show an activity indicator inside the button.
  Never give the primary role to a destructive action.
- **Switches only in list rows**; elsewhere use a button that toggles.
- **Text fields**: label plus placeholder hint; the right keyboard and
  content type (email, number, one-time code…); validate as soon as it makes
  sense and show the error next to the field, saying how to fix it; secure
  fields for secrets; never prefill a password; a Clear button.
- Prefer choices over typing; accept paste; enable Next only once required
  data is present.
- **Pickers** in context (compact date picker when space is tight);
  **segmented controls** ≤ 5 segments on iPhone, all text or all symbols,
  noun labels; **pull-down buttons** for ≥ 3 related commands.
- **Lists**: text in lists, images in collections; brief selection
  highlight; disclosure indicator to drill down; refresh control plus
  automatic refresh.
- **Context menus**: few, relevant items, also reachable elsewhere;
  destructive items last and marked.

## Feedback, loading, motion, haptics

- Show something immediately (placeholders), never a blank wait. Determinate
  progress when the duration is known; avoid vague "Loading…".
- Status feedback inline near what it describes; confirm only significant
  completions; explain why something can't be done.
- Motion only with purpose; nothing frequent animated; never make people
  wait for an animation; honour Reduce Motion (fades instead of movement).
- Haptics: system patterns for their documented meaning, consistently,
  sparingly, complementing visuals (success/warning/error notification
  haptics fit payment outcomes).

## Writing

- Plain, direct, action-oriented; verbs on buttons; consistent capitalization
  per element type; say "tap", never "click".
- Address people as "you"; avoid "we" — especially in errors ("Unable to load
  payments", not "We're having trouble…"). No "Oops".
- Errors: next to the problem, no blame, say how to fix it.
- Empty states: explain, and offer the button that fills them.
- Multistep flows: consistent Next/Continue, finish with Done.

## Accounts, privacy, notifications

- Explain why an account is needed; delay sign-in where possible; label each
  method explicitly ("Continue with Google"). Prefer passkeys / Sign in with
  Apple over passwords; never call an app credential a "passcode".
- **If people can create an account in the app, they must be able to delete
  it in the app** (not just deactivate), with clear status of the deletion.
- Ask for permissions only when the feature needs them, with a specific
  purpose string; a pre-alert screen has exactly one button ("Continue").
- Secrets in the Keychain only.
- Notifications: concise, no sensitive data in the preview, honest
  interruption level (payment received = Active; Time Sensitive only for
  events within the hour), never marketing without opt-in, manageable from
  in-app settings. Errors are alerts, not notifications.

## Accessibility

- VoiceOver labels on every icon-only control and meaningful image;
  decorative images hidden; unique screen titles and section headings;
  related elements grouped; layout changes announced.
- Dynamic Type to at least 200 %; Bold Text; Increase Contrast; Reduce
  Motion; Reduce Transparency; Voice Control labels; Full Keyboard Access.
- Every gesture has an on-screen alternative; no time-boxed UI.

---

## StoCash audit

Last reviewed 2026-10-01, after the redesign of every tab and every screen behind them.

In line with the HIG:

- Native tab bar and navigation stacks (UIKit's own on iOS): swipe-back,
  large titles collapsing on scroll and coming back at the top, Liquid Glass
  bars with the system scroll edge effect.
- Three tabs for what is used often — Home, Accounts, Profile — none hidden
  or disabled; SF Symbols on iOS, filled variants at body size
  (`NativeTabs`). Settings are the gear at the top right of Profile, as in
  most iOS apps, not a tab. Detection is part of each account (its own row),
  and the connected mailboxes are under Settings.
- **Profile** is the owner as payers see them: photo (tap to choose or
  remove, scaled to 512 px JPEG on the phone), name, the link once — in the
  share card while the page is visible — then two switches saved as they
  change (page visible; ask for a code, which prompts for its six digits)
  and Edit profile, a sheet with Cancel and Save at the two ends of its bar.
- **Account deletion in the app**: Settings → Delete account (web and phone),
  `DELETE /auth/me` — deletes everything the account owns, revokes Gmail
  grants, ends every session; refused to an API key.
- **Modals** are page sheets with the screen behind stepping back (drawn by
  the app since iOS 26 stopped doing it), with their own bar naming the task,
  the system Cancel on the leading edge and swipe down to close; closing
  with typed input asks first with an action sheet (keep editing / discard
  changes), whether by Cancel or by swipe.
- **Native navigation on iOS**: tab bar and stacks are UIKit's own, so
  large titles collapse into the bar and come back, swipe-back and the bar
  materials are the system's.
- VoiceOver: decorative method marks hidden, section titles and screen titles
  are headings, step dots read "2/3 · Who", the QR and tiles are described.
- Dynamic Type: labels scale (MAUI's `FontAutoScalingEnabled`, on by
  default); buttons, fields and chips use minimum heights, so text grows
  instead of clipping. Interactive controls are at least 44 pt.
- Switches only in label-plus-switch rows; the due date is a button that
  toggles ("Add a due date" / "Remove the due date").
- Copy addresses "you" and names sto.cash instead of "we" (shared strings in
  `web/messages`).
- Lists are inset-grouped rows (`Rows`): a header outside, hairlines inset
  from the leading edge, a chevron where a row drills in, actions as rows in
  the accent and destructive ones in red, alone in their group. No bordered
  card per item, no button bar per item: what can be done to an account or a
  key is on its own page, a tap away.
- Text uses Apple's iOS sizes (`Theme.TextSize`, `Typography`): LargeTitle
  34 down to Caption 12, body 17. Nothing smaller than 12.
- Color carries one meaning each (`Theme.Role`): accent = action, green =
  money in / connected, amber = waiting, red = destruction and attention,
  and every status also has a word or a symbol.
- One prominent action per screen; buttons spring and give a light haptic,
  tappable rows dim while pressed (`NativePress`, Core Animation objects
  built once per view, Reduce Motion respected).
- Onboarding is the work itself: a new owner's Requests shows three steps
  (add an account → detection, optional → first request), each opening its
  flow and ticked when done. Adding an account is a two-step modal flow
  (kind, then details).
- New request is two pages of one sheet, the way Apple Cash and Calendar's
  New Event are: the amount at display size with the keypad up and one
  "What for?" line, Next in the bar disabled until there is an amount; then,
  pushed (Back is the only step indicator), an inset-grouped list titled
  with the amount — who pays and their email as fields in rows, Repeat, Due
  date (a switch revealing the date), Pay into, Payer's IBAN, each a row
  with its value — and Create in the bar. No labels above fields, no hints
  under them, no step bar.
- Other multistep flows (connect a bank) ask one thing
  per step; instructions that can be done from the phone are tappable
  numbered rows, values to paste elsewhere copy on a tap, one-of-several
  choices are rows with a checkmark, and rarely needed fields (BIC, payer's
  IBAN, a bank's sender details) wait behind a text button.
- A screen's first load arrives in one piece: the large title at once, the
  content hidden until its data is in — never an empty state that the data
  then contradicts — the system spinner centred if that takes over 250 ms,
  then a 180 ms fade (a cut under Reduce Motion). Later visits refresh in
  place, silently, once the tab's or push's transition has finished
  (`ViewDidAppear` → `Screen.Appeared`), and Home redraws only when the read
  brought something new — a rebuild mid-crossfade is what made the bar
  stutter on a phone (`Screen`, `LoadingIndicator`). Launch is the page colour,
  not white (`LaunchBackground` in Assets.xcassets).
- No hairline under the navigation bar: the bar wears the page's colour,
  so title and page read as one surface.
- Home is titled with a greeting, never the app name, and opens on where things stand, the way finance apps do: accounts as
  cards to swipe (each with its connection state; the scan code full size
  on the account page), two neutral totals, three round
  actions with SF Symbols, then the latest requests and recurring ones with
  "See all". Long lists load as they scroll, with the system spinner at the
  end.
- Wallet: Apple's own "Add to Apple Wallet" button, unaltered, only where it
  works; the pass is generic (a ticket with the QR), never styled as a card.
- Language follows the system's per-app setting; the in-app row opens it.
- Requests is one list: the filter (All, Pending, Paid, Recurring) changes
  what it shows; requests issued by a recurring one carry ↻. The primary
  action is the system Add button in the bar. Refreshing on appearance is
  silent, and nothing is rebuilt when the ledger did not change.
- One choice of several is a list of radio rows (provider, protection,
  account); several choices are rows with checkmarks; segmented controls
  only for short noun labels (filters).
- Forms keep one vertical rhythm (`Forms.Stack`): 8 from label to field,
  6 to its hint, 22 to the next subject, 28 above a filled button.
- Steps of the connect flow slide (Core Animation push transition, back
  slides the other way, Reduce Motion cross-fades); the step dots stay put.
- A row without a leading icon starts its text at the inset, level with the
  hairline above it.
- A payment's page leads with its amount at display size, and states where
  it stands as a sentence — "● Pending · Expires 31 October" — in the
  state's colour, rather than as a pill.
- Destructive actions confirmed with an action sheet; share sheet for
  sharing; pull-to-refresh plus refresh on appearance.

Deliberate departures, each with its reason:

1. **Light appearance only.** `UIUserInterfaceStyle = Light` (Info.plist)
   and `UserAppTheme = Light`. The brand palette (`Ui/Theme`, shared with the
   web console, which has no dark mode either) has no dark variants, and a
   light app inside dark system controls is worse than a light app. Lifting
   it means designing dark tokens for every color, on both clients.
2. **Brand typeface, Apple sizes.** Space Grotesk (shared with the web
   console) instead of SF Pro, at the HIG's text-style sizes.
3. **Destructive red is the phone's own** (`Theme.Crimson`): the console's
   Ember600 is too close to the Ember accent to tell "Sign out" from
   "Delete account".
4. **iOS navigation is not .NET MAUI's.** Tabs and stacks are UIKit
   controllers holding the MAUI pages, because MAUI's NavigationPage loses
   the large title on iOS 26 (dotnet/maui#33037). Revisit when MAUI ships
   the fix.
5. **Android keeps the bundled tab icons** drawn from the web console's; SF
   Symbols are iOS-only.

### Third-party sign-in (open)

The sign-in screen offers "Continue with Google / GitHub / Apple" for each
provider the API has configured, through the system's authentication sheet
(`ProviderSignIn`). App Review guideline 4.8 then requires Sign in with Apple
whenever Google is offered: configure Apple alongside Google before shipping.
The buttons are the app's own Outline buttons with the console's wording;
the HIG asks for Apple's styled button (logo, black or white) for Apple —
replace that one with `ASAuthorizationAppleIDButton` when Apple is enabled
in a release, and consider the native Apple flow then.
