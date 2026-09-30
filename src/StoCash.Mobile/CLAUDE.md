# Mobile app

src/StoCash.Mobile is a .NET MAUI app for iOS and Android, with
src/StoCash.Mobile.Client holding the typed API client it talks through. It
reuses StoCash.Domain for the enums it displays and nothing else from the
backend: a phone has no business referencing EF Core.

Fixed constraints, all deliberate:

- No XAML, and no XML of any kind. Views are C# markup. Android permissions
  are assembly attributes rather than an AndroidManifest, and
  `EnableDefaultXamlItems` is off so the rule is structural rather than a
  habit. The one exception is Platforms/iOS/Info.plist, which the OS reads
  before any managed code runs.
- No Shell, but no custom navigation either. Sections are a TabbedPage of
  NavigationPages — `UITabBarController` holding `UINavigationController`s.
  Shell is the superstructure (its own router, its own rendering);
  NavigationPage and TabbedPage are thin wrappers over the platform's real
  controllers, which is a different thing and the one to prefer.

  This replaced a hand-written Navigator + NavigationHost + SectionBar, about
  490 lines that reimplemented a navigation controller — including a large
  title faded against scroll offset. Everything it did the platform already
  does, and what it could not do at all is the part people notice: the
  interactive swipe-back gesture, the title shrinking into the bar, the
  translucent bar materials.

  TabbedPage's known cost is that it constructs every tab at startup. Screen
  defers building its content to first appearance, which is what removes it.
- Native AOT on iOS (`PublishAot`); Android publishes trimmed with a profiled
  Mono AOT instead, since ILC does not target it.
- Italian and English, from the same key set the web console uses. See
  Ui/Localization/Strings.

## Running it

`scripts/mobile.sh {ios|android} [device] [--logs] [--release]` builds,
installs and launches, booting a simulator or emulator first if none is
running. The VS Code tasks and the two `maui` launch configurations call the
same script rather than restating the commands, so a bare terminal and the
editor cannot drift apart.

## Layout and performance

.NET MAUI's performance guidance is followed literally, and it is narrower
than "prefer Grid": the rules that matter are don't wrap a single child,
don't rebuild a Grid out of stacked layouts, and reduce element count.

- A form is one Grid, a row per line — Forms.Page. A stack of label/field
  stacks is the exact shape the guidance names as wasteful, and it was how
  every form here was written first.
- Spacing is margins, never filler views. A spacer is an element the layout
  pass measures and arranges in order to draw nothing.
- Nothing wraps a single child. The navigation host puts each screen straight
  into its own middle row rather than into a ContentView slot.
- A DataTemplate is worth more than a screen is: it is instantiated per
  visible cell and again on every recycle. PaymentRow and the sources row are
  each one Grid with no nested layout.
- A VerticalStackLayout holding a genuine one-dimensional list stays a
  VerticalStackLayout. Converting those to Grid removes nothing and reads
  worse.

Every binding is a compiled binding (the `static` lambda overload of
SetBinding). String binding paths are reflection and must not appear.

## Large titles

iOS large titles, without a UINavigationController to provide them. The large
title is part of the scrolling content — the first row of Forms.Page, or the
CollectionView's Header — and the compact title in the chrome starts at zero
opacity and is faded in by NavigationHost as the screen scrolls past
Titles.CollapseStart.

Doing it the other way round, with the title in the header and its height
driven by scroll offset, would re-run layout for the whole screen on every
scroll event. Here scrolling moves the large title because it moves the
content, and the only thing the handover changes is one opacity, which
repaints a layer without measuring anything.

The bars take the page's own background, not a tint of their own — with the
title in the content, a differently-coloured strip above it reads as a gap
rather than as chrome. What separates them is a hairline, and the one under the
header fades in with the compact title, for the same reason and off the same
number. The status bar, header, section bar and both safe areas all read
NavigationHost.Chrome, so they cannot drift apart.

A screen with nothing scrollable in it gets no handover events, so its compact
title is shown outright. NavigationHost finds what scrolls by walking the view
by type, before handlers exist and therefore before there is a visual tree to
walk; a horizontally scrolling row of filters is skipped deliberately.

## Composition

MauiProgram registers every type with an explicit factory lambda that names
its dependencies. Type-based registration makes the container find the
constructor by reflection, which costs startup time and gives ILC something
it cannot follow. Writing `new` out also lets the compiler check the graph:
both launch crashes this app has had were an unresolvable constructor in a
build that succeeded.

`Func<T>` is registered explicitly. Microsoft.Extensions.DependencyInjection
does not synthesise it — that is an Autofac feature — and a constructor
asking for one otherwise fails only at runtime.

## Size

Release builds trim (`TrimMode=full`) and drop exception resource strings.
`InvariantGlobalization` is deliberately not set: the UI language comes from
CultureInfo.CurrentUICulture, which under invariant mode reports the
invariant culture on every device and would pin every user to Italian.



## Modals

A modal is a `Sheet` — a ContentPage that declares its own presentation in its
own constructor:

    On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet)

Declared by the page rather than by whoever pushes it, which is the
arrangement trenini-app uses and the safer one: the style is a property of what
the page *is*, so it is set well before .NET MAUI builds the wrapper controller
that reads it, and it cannot be forgotten at one of several call sites.

PageSheet is what produces the depth — the presenting screen scales back and
dims behind the card, and the card can be dragged away. That transition is
UIKit's; nothing here animates anything. FullScreen, which this used first,
removes the presenting views entirely, so there is nothing left to move back.

The grabber is set on the sheet's presentation controller directly, since .NET
MAUI exposes no property for it.

A sheet is given a `Completed` callback by the screen that presents it
(`Screen.Present`), and `CompleteAsync` reports and dismisses in one act, so a
sheet cannot refresh the list underneath without closing or close without
refreshing.


## Parity with the web console

The app offers the same features as the web console and follows the same
design. What keeps the two from drifting:

- **One copy of the words.** Screens the app shares with the console read
  their text from `web/messages/{it,en}.json`, embedded into
  StoCash.Mobile.Client (`MessageCatalog`, via `Strings.Web(key, …)`). Fix a
  wording there and both change. `Ui/Localization/Strings*.cs` is only for
  what exists on the phone alone (signing in, phone-specific hints).
- **One copy of the bank register.** `web/lib/banks/abi.json` is embedded the
  same way (`BankDirectory`).
- **Rules ported, not reinvented.** `StoCash.Mobile.Client/Rules` holds the C#
  twins of the console's TypeScript — amount parsing, paste recognition,
  payment links, link slugs, the connect-flow step resolver, the bank catalog
  — tested with the web tests' own cases (`RulesTests`). Change one side,
  change the other and its tests. IBAN checks reuse the domain's `Iban` and
  `IbanChecksum`, so phone, console and API agree by construction.
- **Links point at the console's origin** (`PublicLinks`, `WebBaseUrl` in
  MauiProgram), never the API's.

Gmail's forwarding settings and filter import exist only on Gmail's website,
so the connect flow says so on a phone and hands the filter file to the share
sheet rather than pretending it can be imported there.

## Looking at a screen without tapping to it

Debug builds only (`#if DEBUG`, never in a release): launch variables open the
app signed in on a tab, optionally with a screen on top.

    SIMCTL_CHILD_STOCASH_DEBUG_TOKEN=<session token> \
    SIMCTL_CHILD_STOCASH_DEBUG_TAB=0..4 \
    SIMCTL_CHILD_STOCASH_DEBUG_ROUTE=connect|request|recurring|payment:<id>|method:<iban> \
    xcrun simctl launch booted cash.sto.app

then `xcrun simctl io booted screenshot shot.png`.
