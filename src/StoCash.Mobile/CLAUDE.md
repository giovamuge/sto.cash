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
- No Shell. On iOS the sections are UIKit's own: a UITabBarController of
  UINavigationControllers holding the MAUI pages (`Platforms/iOS/Navigation`:
  NativeRoot, NativeTabs, NativeStack, PageController, NativeModal). Android
  keeps .NET MAUI's TabbedPage of NavigationPages (`Chrome`).

  Why iOS is native: on iOS 26 .NET MAUI's NavigationPage collapses a large
  title and never brings it back (dotnet/maui#33037, fix in #38067,
  unmerged). It was isolated in the simulator — plain UIKit, nested
  controllers, a tab bar, and a MAUI page inside a plain UINavigationController
  all behave; a MAUI NavigationPage, alone or in tabs, does not — before the
  native stack replaced it. Revisit when the fix ships.

  Screens never touch a navigation container: every move goes through `Nav`
  (Push, Pop, PopToRoot, Present, Dismiss), which picks the platform's way.
  `PageController` turns UIKit's appearance callbacks into the page's
  Appearing/Disappearing, which is where every screen loads, and parents each
  page to the window's root so alerts and action sheets still find a window.
- Native AOT on iOS (`PublishAot`); Android publishes trimmed with a profiled
  Mono AOT instead, since ILC does not target it.
- Italian and English, from the same key set the web console uses, Italian
  the default as on the web (Ui/Localization). On iOS the language is the
  system's per-app choice — Info.plist declares both, so Settings › sto.cash ›
  Language exists, and the app's Language row opens it (HIG: no picker of the
  app's own). Elsewhere the row chooses and the next launch applies it.

## Design

Apple's Human Interface Guidelines, distilled to the rules that apply to this
app, are in `src/StoCash.Mobile/DESIGN.md`, with an audit of where the app
stands. Read it before changing any screen, and record a deliberate departure
there rather than leaving it implicit.

## Running it

`scripts/mobile.sh {ios|android} [device] [--logs] [--release]` builds,
installs and launches, booting a simulator or emulator first if none is
running. `scripts/mobile.sh ios-device` does the same on the paired iPhone:
the build points at this Mac's LAN address (`StoCashHost`, assembly metadata
read once in MauiProgram), so the API must listen on it
(`--urls http://0.0.0.0:5145`); Info.plist allows plain HTTP to the local
network only. The VS Code tasks and the two `maui` launch configurations call the
same script rather than restating the commands, so a bare terminal and the
editor cannot drift apart.

## Brand

One coin everywhere, from one source: `docs/brand/coin.png` (512 px,
transparent). The app icon is it on the page colour (MauiIcon,
Resources/AppIcon — opaque for iOS, inside Android's adaptive safe zone),
`brand_coin.png` beside the name on sign-in; the console has it as favicon,
home-screen icon and in `Wordmark`; the Wallet pass as icon and logo.

Info.plist edits reach the build because the csproj lists the file as an
input of the SDK's `_CompileAppManifest`; without that, an edit alone left
the old manifest in obj/ for good.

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

UIKit's own, on the native stacks: large titles on section roots, compact on
pushed details (`Chrome.Detail`, read by PageController), no hairline under
the bar. The bar's appearances are set once, before it is shown
(`NativeStack.Dress`), and never edited afterwards — editing them while a page
appeared made the large title vanish.

A screen whose root is a ScrollView runs edge to edge and UIKit alone insets it
for the bars (`EdgeToEdge`, `ScrollStyling`): .NET MAUI resets an edge-to-edge
scroll view's adjustment to Never, which leaves the content behind the bar, so
it is set back to Automatic after MAUI's pass. The scroll view must be the
page's root; Requests is a ScrollView with a bindable stack for that reason,
with the Add button in the bar and UIKit's own refresh control on that scroll
view (`PullToRefresh`) rather than a RefreshView around it.

## Composition

MauiProgram registers every type with an explicit factory lambda that names
its dependencies. Type-based registration makes the container find the
constructor by reflection, which costs startup time and gives ILC something
it cannot follow. Writing `new` out also lets the compiler check the graph:
both launch crashes this app has had were an unresolvable constructor in a
build that succeeded.

Lifetimes follow the sign-in boundary. Screens and view models are scoped,
and SessionGate opens a new scope each time the boundary is crossed (sign
in, sign up, sign out, an expired session) and disposes the old one once its
pages are off screen. As singletons, an account's Home stayed in memory and
showed its accounts, for a moment, to the next account signing in on the
same phone. Only infrastructure (session store, HTTP, API client, links) is
a singleton. `Func<T>` factories are scoped too, so a factory resolved
inside a session hands out that session's pages.

`Func<T>` is registered explicitly. Microsoft.Extensions.DependencyInjection
does not synthesise it — that is an Autofac feature — and a constructor
asking for one otherwise fails only at runtime.

## Size

Release builds trim (`TrimMode=full`) and drop exception resource strings.
`InvariantGlobalization` is deliberately not set: the UI language comes from
CultureInfo.CurrentUICulture, which under invariant mode reports the
invariant culture on every device and would pin every user to Italian.



## Home and lists

The first tab is Home, titled with a greeting rather than the app's name: the
payout accounts as swipeable cards, each saying whether its payments are read
on their own ("Connected", "Finish setup", "Not connected") — the scan code
(`PayoutCode`, shared with the Wallet pass) is on the account's page, full
size, not on the card; what is to collect and what came in over thirty days; the three
actions used most; and
the latest requests and recurring ones, each with "See all" to the full
ledger (PaymentsScreen, pushed, on that filter).

The ledger loads 30 rows at a time and asks for the next page when the scroll
is ~600 pt from the end (`PaymentsViewModel.LoadMoreAsync`). Rows live in an
ObservableCollection, so a page adds its rows and redraws nothing on screen;
a visit that finds the same first page keeps every page already loaded.

On iOS an account's page carries Apple's own "Add to Apple Wallet" button
(PKAddPassButton, `WalletButtonHandler`), shown only when the device can hold
passes and `GET /wallet/status` says the server can sign them; the system's
add-pass sheet does the rest.

Detection belongs to an account, not beside it: reading a bank's emails only
exists to recognise payments into one account, so each account page has its
own "Automatic detection" row — off, it asks which email the bank writes to
(or starts connecting one for that account) and turns it on; on, it opens the
detection's page. Banks never appear as things of their own. Mail is one
screen under Settings, the console's Posta (`MailScreen`): the connected
emails (accounts linked to each, sending the test again, disconnecting),
"Connect email" — the forwarding setup — and below them everything
forwarded.

## Modals

A modal is a plain `ContentPage` that declares its own presentation in its
constructor — `On<iOS>().SetModalPresentationStyle(UIModalPresentationStyle.PageSheet)`
— opened with `Nav.PresentAsync(from, page, hasChanges)` and closed with
`Nav.DismissAsync(page)`. On iOS it goes in its own native stack, presented in
the style the page declared (NativeModal; .NET MAUI itself ignores a style set
on a page wrapped in a NavigationPage, dotnet/maui#20284 — reproduced by the
`maui-sheet` debug routes). The app's modals are page sheets: the task's name as
a compact title, the system Cancel on the leading edge, swipe down to close —
refused, and answered with the discard action sheet, while something typed
would be lost. Pages pushed inside the sheet (Add account → its form) use
`Nav.PushAsync` like anywhere else. Android wraps the page in a MAUI
NavigationPage with a Cancel toolbar item (`ModalBar.Wrap`).

On iOS 26 the system page sheet no longer pushes the screen behind it back —
checked in plain UIKit on 26.2 and 26.5, with and without detents, from a
navigation controller, and even with UIDesignRequiresCompatibility (debug
route `uikit-sheet`). `SheetBackdrop` draws it: the window's root view
scales to 0.92 with rounded corners over black, animated alongside UIKit's
own transition so it follows a swipe and reverses when the swipe is let go.

A sheet leaves the page underneath on screen, so UIKit sends it no appearance
callbacks; NativeModal tells it itself — Disappearing when the sheet opens,
Appearing when it closes, however it closed. Nothing is handed back: the
screen underneath reloads in `OnShownAsync` and reads what the modal created
from the modal's view model (`RequestPage.Model` → `PaymentsScreen` opens the
new payment).

`iOSSpecific` declares its own `ScrollView`, `DatePicker`, `Page`… (they carry
the platform extensions), so a file that imports it aliases the controls it
uses rather than dropping the import.

## Parity with the web console

The app offers the same features as the web console and follows the same
design. What keeps the two from drifting:

- **One copy of the words.** Screens the app shares with the console read
  their text from `web/messages/{it,en}.json`, embedded into
  StoCash.Mobile.Client (`MessageCatalog`, via `Strings.Web(key, …)`). Fix a
  wording there and both change. `Ui/Localization/Strings*.cs` is only for
  what exists on the phone alone (signing in, phone-specific hints).
- **One copy of the bank register and the bank catalog.**
  `web/lib/banks/abi.json` (`BankDirectory`) and `web/lib/banks/catalog.json`
  (`BankCatalog`) are embedded the same way, so the console and the phone
  cannot recognise or offer different banks.
- **Rules ported, not reinvented.** `StoCash.Mobile.Client/Rules` holds the C#
  twins of the console's TypeScript, each naming its twin in its summary —
  amount parsing, paste recognition, payment links, link slugs
  (`web/lib/link/slug.ts`), the connect-flow step resolver
  (`web/lib/mailboxes/resolve-step.ts`), the kind an account is shown as, the
  probe's keyword limits (`probe-keywords.ts`), and the inbox's outcome and
  unknown-sender rules with the anchored sender match (`inbox.ts`) — tested
  with the web tests' own cases (`RulesTests`, `ConnectFlowTests`). Change one
  side, change the other and its tests. IBAN checks reuse the domain's `Iban` and
  `IbanChecksum`, so phone, console and API agree by construction.
- **Links point at the console's origin** (`PublicLinks`, `WebBaseUrl` in
  MauiProgram), never the API's.

Gmail's forwarding settings exist only on Gmail's website, so the connect
flow says so on a phone. The filter is written by hand; the optional
ready-made Gmail file goes to the share sheet rather than pretending it can be
imported there.

## Looking at a screen without tapping to it

Debug builds only (`#if DEBUG`, never in a release): launch variables open the
app signed in on a tab, optionally with a screen on top.

    SIMCTL_CHILD_STOCASH_DEBUG_TOKEN=<session token> \
    SIMCTL_CHILD_STOCASH_DEBUG_TAB=0..2 \   # Home, Accounts, Profile
    SIMCTL_CHILD_STOCASH_DEBUG_ROUTE=connect|request[:<amount>]|request-cycle|ledger|uikit-sheet|add|account:<id>|mail|link-edit|codes|code:<CODE or new>|maui-sheet|maui-sheet-nav|payment:<id>|method:<iban>|switch:<token>|tabs \
    SIMCTL_CHILD_STOCASH_DEBUG_SCROLL=300,0,end \ # scroll to each offset in turn; end = the bottom
    xcrun simctl launch booted cash.sto.app

then `xcrun simctl io booted screenshot shot.png`.
