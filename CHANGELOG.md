# Changelog

All notable changes to this project are documented in this file.
Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
Versioning: [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-12-08 — first public GitHub release

### Fixed (folded in before the first public release)
- **Portable build ships as one truly standalone file.** A self-contained WPF publish keeps five
  native libraries beside the exe (`wpfgfx_cor3.dll`, `PresentationNative_cor3.dll`,
  `D3DCompiler_47_cor3.dll`, `PenImc_cor3.dll`, `vcruntime140_cor3.dll`); a zip that carried only
  the exe launched nothing at all. Publishing now uses
  `-p:IncludeNativeLibrariesForSelfExtract=true`, so the 71 MB executable carries them and
  extracts them on first run.
- **Startup crash log:** `AppDomain.UnhandledException` appends to
  `%LOCALAPPDATA%\GtaVPlayApp\startup-error.log`, so a silent "it does not open" is diagnosable.

This is the release number the project ships publicly (the internal 1.6.x line is folded in).

### Added
- **Chart windows up to two years:** 7 days · 30 days · 90 days · **9 months** · **1 year** ·
  **2 years**, with bucket widths from one day to 60 days and labels that switch from weekday
  names to `dd/MM` to `MM/yy` as the window grows.
- **Chart metric switch:** the same bars can now measure **play time**, **session count** or
  **average per day**; the peak read-out follows the active metric, and the choice is persisted.
- **Waiting banner on launch:** from the click until the game window is actually up, the shell
  shows a spinner strip — “Setting the clock and opening the game — please wait”.
- **docs/TROUBLESHOOTING.md, docs/SEO-KEYWORDS.md, docs/GITHUB-PUBLISH.md, LICENSE (MIT)** and
  **GitHub issue templates** (error report / feature request), so people searching the failure
  land on a page that answers them.

### Changed
- **The launcher never vanishes on startup.** "Start minimized" now collapses to the taskbar
  instead of hiding to the tray, so the user always sees a window button while it opens.
- **Auto-tray waits 3.5 s** after the game window is detected before hiding — the transition is
  visible instead of looking like a crash.
- **README rewritten for discovery:** the error phrasings (EN + FA) people actually search are the
  first table on the page.

## [1.6.3] - 2026-12-08
### Changed — full sub-pixel text rendering (Persian and Latin)
- **ClearType is back on, on top of `TextFormattingMode="Ideal"`.** 1.6.2 fell back to grayscale
  antialiasing to kill the colour fringe, which made every glyph soft. The fringe was never
  ClearType's fault — it was the translucent surfaces underneath it. With the card borders, the
  header plate and the canvas now opaque, ClearType renders at full quality again.
- **`RenderOptions.ClearTypeHint="Enabled"`** on the window root and on `PanelHeaderBar`: WPF now
  composites those subtrees onto an opaque surface, so ClearType keeps working even where a
  gradient or an image sits behind the text — no fallback to grey, no halo.
- **`Ideal` hinting instead of `Display`.** Display snaps glyph edges to whole pixels, which
  squares off Persian letter joins and Latin curves; Ideal keeps the real outline, so text reads
  as one continuous stroke at 11–13px.
- **Typography baseline in `App.xaml`:** an implicit `TextBlock`/`Label` style applies the
  rendering settings and weight **Medium** everywhere, so no individual control can drop back to
  washed-out Regular by accident.

## [1.6.2] - 2026-12-08
### Fixed — text no longer looks shadowed
- **ClearType turned off, Display hinting on.** Sub-pixel antialiasing over translucent gradient
  layers produced a coloured fringe around every glyph, which read as a blur or a shadow on
  Inter and Estedad. Text now renders in **grayscale with `TextFormattingMode="Display"`** —
  crisp edges on both scripts, both themes.
- **Card borders flattened.** The 1px card border faded from 20% white (top-left) to 3%
  (bottom-right), so every card looked lit from above — a bevel that read as a drop shadow.
  The border is now one uniform 1px tone.
- **Section headers rebuilt flat.** Removed the accent wash overlay, the 2px colour rule and the
  second border ring from `PanelHeaderBar`; what remains is one plate, one hairline, one icon
  chip and the title. Title gradients were narrowed to a single hue family (e.g. `#FFD666 →
  #F5B301` instead of cream → gold) so the word reads as one colour with a sheen, not two.

### Fixed — the log severity chip follows the language
- **INFO / DONE / WARNING / ERROR never translated.** `LogEntry` raised change notifications for
  `Time` and `Message` only, so the chip kept the language of the moment the line was written.
  It now raises `nameof(Level)` too: switching to Persian turns every existing line's chip into
  «اطلاع / انجام شد / هشدار / خطا» instantly, and back again. The chip is also one step larger
  (10px, roomier padding) now that it has to be readable in two scripts.

## [1.6.1] - 2026-12-08
### Redesigned — one header structure for the whole app
- **New `PanelHeaderBar` control** (`Controls/PanelHeaderBar.xaml`): a tinted band with a
  2px accent rule, an icon in a rounded squircle, a gradient title, a muted one-line
  subtitle and a trailing actions slot. **All 16 card headers** now use it, so every page
  has the same anatomy instead of seven different ones.
- **Every card gained a subtitle** ("Where PlayGTAV.exe lives", "Charts, ranges and every
  number behind them", "How the window and the tray behave", …) — 12 new bilingual
  strings, so a header now explains itself.
- **Action tiles** (`ActionTile`): 54px tall gradient cards with an icon chip and a
  two-line label. Support & maintenance is **four on top, four below**, and the developer
  contact row uses the same tile anatomy — no more squeezed 38px boxes.

### Fixed
- **"Startup behavior" appeared twice** in Tools — the two cards are now one card with all
  five switches (start minimised, always on top, tray notifications, close after restore,
  light theme) in a single column with icon-led rows.
- **The shared page wallpaper is gone.** The content canvas is a single clean gradient
  again; identity now comes from each card header's hue instead of one image behind
  every page.

## [1.6.0] - 2026-12-08
### Redesigned — flat, layered, deeper art
- **Flat everywhere**: no shadows, no glows. Depth comes from a two-stop card gradient,
  a 1px hairline and a layered canvas.
- **Layered canvas**: the content area is a gradient wash with GTA artwork bleeding in
  from one corner under a soft mask, so pages are no longer flat dead panels.
- **Hero is now full-bleed**: GTA V key art fills the card under a four-stop scrim, with
  a tagline badge, title, justified subtitle and the action row floating on top.
- **Gradient section titles**: every page heading ("Game statistics", "This month vs last
  month", "Support & maintenance", …) is rendered as gradient type with a hue-matched
  marker bar — five title gradients, one per section.
- **Support & maintenance rebuilt**: eight gradient tiles, four on the top row and four
  below, dark-on-gradient labels for real contrast (the muddy text is gone).
- **Text fields revived**: gradient field surface, tighter metrics (34px tall, 12px text,
  11/7 padding) — no more black rectangles in dark mode.

### Changed
- **System date shows the date only** — the clock is gone from that tile.
- **Smoother wheel scrolling**: one window-level handler animates a short eased travel
  (~190ms, 96px per notch) in whichever pane the pointer is over — page, log, history —
  instead of WPF's jumpy three-line steps.
- **Language switch is now instant**: text flips in the first frame; charts, heatmap and
  history rebuild afterwards at background dispatcher priority.

### Added — advanced analytics
- **Trend sparkline** — a 480×110 incident polyline with a gradient area fill, projected
  from the active range and scalable to any width.
- **12-week activity heatmap** — 84 day-cells shaded in four quartile steps, each with a
  date + duration tooltip.
- **Developer page** — DeZ4p identity (Telegram, GitHub, email) with gradient contact
  buttons, stack notes, `Ctrl+6` shortcut, and a whitelist that only opens https/mailto.

## [1.5.0] - 2026-12-08
### Fixed
- **Game status now updates instantly and never goes stale.** The dashboard status pill,
  the status line and the session clock are re-raised on the 1-second clock tick, so a
  notification that arrived while a page was being re-templated can no longer leave a
  stale "closed" state until you switched tabs two or three times.
- **Restore is now a background operation with its own busy ring** — a dashed emerald
  ring spins around the button while the clock is put back, exactly like the launch flow,
  and the button is disabled for that window.

### Changed — colour discipline (calmer, not colourless)
- **Card surfaces are neutral again.** Page-level tints and card tints were removed; the
  dark glass card is the base everywhere.
- **Colour is now reserved for meaning**: section hues in the rail, one hue per chart
  series, coloured metric values with a small dot, tinted action buttons, and the
  severity chip in the log. No rainbow wallpaper.
- **Buttons are smaller and consistent**: primary 40px, secondary 36px, tinted 38px,
  ghost 6px padding — the oversized CTAs are gone.

### Changed — typography default
- **The default interface font is now the Latin face (Inter)**, with Estedad picked up
  per glyph for any Persian text. Choosing Persian switches the whole window to Estedad
  and that choice is persisted, so it stays Persian on every later launch.

### Added — the five premium upgrades
1. **Light theme** — a full second swatch dictionary (`Themes/LightTheme.xaml`) with the
   same 54 tokens; every colour is a DynamicResource, so flipping the toggle repaints the
   whole window instantly. The choice persists.
2. **Chart range selector** — 7 / 30 / 90 days as chips in the weekly chart header;
   the range is persisted and the buckets scale (1-day, 3-day, weekly).
3. **Column entrance animation** — each bar fades and grows from its baseline (280ms /
   340ms CubicEase) when the chart is generated, respecting a reduced-motion mindset
   (single, non-looping, transform-only).
4. **Month-over-month chart** — five weekly buckets comparing this month with the
   previous one as paired columns.
5. **Log severity lock** — every entry carries an info / done / warning / error level
   derived from its semantic brush and shows a coloured severity chip, so the same kind
   of event is always the same colour.

## [1.4.0] - 2026-12-08
### Removed
- **Scheduled launch is gone** (5/15/30-minute timers, countdown and cancel). It was
  noise: the launcher does one thing, and a timer was not part of it. The status bar
  chip, the log keys and the whole VM surface were deleted with it.

### Changed — a colourful, flatter design
- **New vibrant palette**: violet, indigo, sky, cyan, teal, emerald, lime, amber,
  orange, rose and pink tokens, each with a flat tinted surface and matching hairline.
- **Flat is the default now**: card shadows, the gold CTA glow and the rail glow are
  all gone. Depth comes from colour and 1px hairlines, not from blur.
- **Every section owns one hue** — dashboard amber, settings sky, tools violet,
  history emerald, about rose — in the rail glyph, the active pill and the section
  marker bar, so navigation reads by colour alone.
- **Dashboard tiles are colour-coded** (date sky, target amber, game emerald,
  session violet) instead of four identical glass cards.
- **Hero** uses a violet → teal → amber mesh with a soft violet aura.
- **Support & maintenance** rebuilt: eight colour-coded buttons (backup sky, import
  emerald, export cyan, copy indigo, diagnostics violet, data folder amber, settings
  orange, factory reset rose) laid out on an equal-width two-column grid — perfectly
  aligned at any window size.

### Changed — charts, properly designed
- **Weekly chart** is now a real column chart: one hue per day, gradient caps with
  rounded tops, a faint track behind each column, baseline rule, and value labels.
- **Completion ring gauge** — the arc length is bound to the true completion rate,
  with the percentage in the middle (no chart library, pure WPF geometry).
- **Recent sessions** became horizontal gradient progress rows with date, bar and
  duration, so eight sessions fit in one glance.
- **Twelve metric tiles** recoloured: launches amber, sessions sky, total violet,
  average cyan, longest emerald, shortest teal, completion emerald, restored teal,
  never-started orange, today pink, week indigo, active days lime.

## [1.3.1] - 2026-12-08
### Removed
- **The yellow active-item bar on the side rail is gone.** The active section is now
  expressed by the gold gradient pill, its border and its glow alone — no marker
  rectangle, no border-right stripe.
- **Auto-detect is deleted entirely** (command, XAML buttons, log keys). You always
  pick the game folder yourself; nothing guesses behind your back any more.

### Changed — readability
- **Rail labels 13 → 14 px and glyphs 16 → 19 px**, with wider padding (15,11) and a
  taller pill, so the menu reads at the same weight as the rest of the app. The rail
  itself widened 184 → 208 px to keep labels on one line.

### Added — statistics
- **Two live bar charts** (last 7 days, and the last 12 sessions) drawn with bound
  heights — no chart library, no extra dependency.
- **A 13-tile metric grid**: launches, sessions, total play, average, longest,
  shortest, completion rate, restorations, sessions where the game never started,
  today, last 7 days, active days, first session.
- **Copy statistics** to the clipboard as plain text for bug reports and posts.

### Added — 10 quality-of-life features
1. **Log search** — instantly filters the log with live match feedback.
2. **Weekly bar chart** (7 days).
3. **Recent-session bar chart** (12 sessions).
4. **Copy statistics** button.
5. **Scheduled launch** — 5 / 15 / 30 minutes, with a live countdown and cancel.
6. **Always on top** toggle.
7. **Tray notifications** toggle (balloon on restore / on error).
8. **Close after restoring the clock** — the app tidies up and quits by itself.
9. **Open data folder** from the Tools page.
10. **Open settings file** for manual backup or hand-editing.

### Added — legal
- **Copyright and font licences** — the About page credits now carry © 2026, the
  Rockstar disclaimer, and the OFL 1.1 notices for Estedad, Inter and Vazirmatn.

### Changed — details
- Session history cap raised 20 → 60 records for the charts.
- Live session clock mirrored into the window title while a session runs.

## [1.3.0] - 2026-12-08
### Changed — typography
- **Persian UI now ships with Estedad** (v8.5, SIL OFL) — a modern geometric Persian
  face built for interfaces — with Vazirmatn kept as a safety fallback.
- **Latin UI now ships with Inter** (v4.1, SIL OFL), the reference UI typeface for
  Latin text, numerals and the English locale.
- The face is chosen **per language at runtime** (`ApplyUiFont`): Estedad for
  `fa`, Inter for `en`, so mixed text never depends on glyph-fallback luck.

### Changed — visual design
- **Primary action** is now a warm gold gradient capsule with a soft glow instead of
  a flat fill.
- **Side rail** gained a vertical gradient, a brand aura behind the header, and a
  glowing gold-tinted active pill with a gradient border.
- **Hero** now layers a blurred gold aura behind the copy and fades the artwork
  into the card with a symmetric opacity mask (RTL-safe).
- **Cards** use a gradient hairline border and pointer-over highlight; panel headers
  use a subtle top-down gradient; stat squircles gained a light inner edge.
- **Crisper rendering:** ClearType text rendering and layout rounding enabled on the
  window, so 1px edges and glyphs stay sharp at 100% and 125% scaling.

## [1.2.3] - 2026-12-08
### Fixed
- **CRITICAL startup crash (`InvalidOperationException`, “A TwoWay or OneWayToSource
  binding cannot work on the read-only property…”):** the dashboard meta line used
  `<Run Text="{Binding …}"/>`. `Run.Text` is **TwoWay by default**, so binding it to
  the read-only `Loc[…]` indexer and to `LastPlayedText` / `LaunchesText` threw at
  load and produced stacked error dialogs. The line is now a single `TextBlock`
  bound (explicitly `Mode=OneWay`) to one formatted `DashboardMetaText` property.
- **Error dialog storm:** the global handler now shows at most one dialog per run
  and traces the rest, so a single defect can never bury the UI in modal boxes.

### Added
- `tools/binding-audit.py` — static guard that resolves the ViewModel’s read-only
  members (expression-bodied or non-public setters) and fails when a
  TwoWay-by-default target (`TextBox.Text`, `Run.Text`, `ToggleButton.IsChecked`,
  …) binds to one without an explicit `Mode`. Verified to catch this exact
  regression; the current codebase passes with 52 members checked.

## [1.2.2] - 2026-12-08
### Changed
- **One typography scale for the whole app (six steps):** micro 11 · label 12 ·
  body 13 · title 15 · numeral 20 · display 26, with icons normalised to
  10 (caption buttons) / 14 (inline) / 16 (rail and squircles). Every stray value
  (9.5, 11.5, 12.5, 13.5, 17, 19, 21, 27) was folded into that scale, in the XAML
  and in the control styles, so no screen runs small or oversized any more.
- **Dashboard upgraded:** new page header (section title, last-launch and launch
  counters, live status pill), the hero gained a secondary shortcut row
  (auto-detect · check installation · open folder) so the first screen can do
  every common job, the game-path card moved under the log, and stat cards share
  one internal padding rhythm.
- **Polished surfaces:** cards highlight their border on pointer-over, chips and
  pills share the 12px radius family, and snap-to-pixel is on for crisp edges.

## [1.2.1] - 2026-12-08
### Changed
- **About is now a section, not a window:** the separate About dialog
  (`AboutWindow`) was removed; “About” lives in the same shell as every other
  rail item, keeps the active-marker styling, and `Ctrl+5` jumps to it. The tray
  “About” entry now reveals the window on the About section.

### Fixed
- **Hero overlap:** the dashboard hero had a fixed 216px height with content that
  needed more, so the title/tagline/actions collided. It now sizes to its content
  (`MinHeight`), the text zone is a single vertical stack, and the Launch/Restore
  actions sit in a `WrapPanel` that flows onto a second line on narrow widths
  instead of overlapping. Artwork became an inset rounded tile that mirrors
  correctly under RTL.
- **Caption buttons no longer mirror in Persian:** the titlebar is pinned to
  `LeftToRight`, so Minimize / Maximize / Close stay on the right in Windows order
  in both languages.
- **Dark scrollbars:** added themed `ScrollBar` + thumb templates (thin, rounded,
  gold while dragging) so no light-grey OS scrollbar appears inside the dark UI.

## [1.2.0] - 2026-12-08
### Added — ten new capabilities
1. **Auto-detect installation** — scans the Rockstar registry keys and the usual
   Rockstar / Epic / Steam folders for `PlayGTAV.exe` / `GTA5.exe` and adopts the
   first hit (no more typing the path by hand).
2. **Copy game path** to the clipboard.
3. **Export the activity log** to a `.txt` file (timestamped file name).
4. **Copy the whole activity log** to the clipboard.
5. **Play statistics card** — lifetime launches, total play time, last launch.
6. **Average session length** computed from the recorded session history.
7. **Back up settings** to a JSON file.
8. **Restore settings** from a JSON file (every field validated before use).
9. **Copy a diagnostics report** (version, OS, runtime, path, counters, settings
   path) for support — no personal data.
10. **Start minimized to tray** (opt-in) plus **factory reset** of settings,
    statistics, history and log behind a confirmation dialog.

### Changed
- **Side rail redesigned to match the reference layout:** the rail is now 184px
  wide, every item shows the glyph **and** its localized label on one line
  (icon → label, RTL-mirrored), the brand block carries the wordmark and the
  live version, and a fifth item (“Tools”) was added. `Ctrl+1…4` jump to
  Dashboard / Settings / Tools / Log.
- Auto-detect and copy-path buttons joined the game-path card; the log header now
  offers Export / Copy / Clear; all new strings ship in both English and Persian
  (169 keys each, verified parity).

### Fixed
- Nothing carried over — the 1.1.1 layout guard (`tools/xaml-layout-audit.py`)
  passes on the new section.

## [1.1.1] - 2026-12-08
### Fixed
- **CRITICAL — empty dashboard:** the three body sections (Dashboard, Settings,
  Log & History) were `Grid` containers with no `RowDefinitions`, so every card
  was laid out in the same (0,0) cell and the last one painted over the rest.
  The dashboard therefore looked empty — no Launch button, no game path, no log.
  The sections are now `StackPanel`s, so cards stack properly and everything is
  reachable again.
- **Dashboard priority order:** the three actions users look for first now sit at
  the top — hero with the gold Launch capsule, then the game-path card, then the
  activity log — followed by the status bento, quick controls and history. Hero
  trimmed to 216px and the dashboard log to 300px so less scrolling is needed.

### Added
- `tools/xaml-layout-audit.py` — a small guard that fails the build review when a
  `Grid` has overlapping unplaced children (the exact defect above) or an
  out-of-range `Grid.Row`/`Grid.Column`; run it before every release.

## [1.1.0] - 2026-12-08
### Added
- **Native Windows Fluent shell:** custom 40px caption titlebar (drag,
  double-click maximize, Minimize/Maximize/Restore/Close caption buttons with
  system-matched glyphs and hover states) drawn with `WindowChrome`; the app
  keeps the OS dark titlebar accent on the frame.
- **Work-area-aware maximize:** a `WM_GETMINMAXINFO` hook clamps maximized
  windows to the monitor work area, so the chromeless window never covers the
  taskbar; the maximize glyph swaps between Maximize and Restore live.
- **Window geometry persistence:** size, position and maximized state are saved
  on close and restored on start — validated against the virtual screen so the
  window can never reopen off-screen; five new settings fields back it.
- **Game folder actions:** new “Open folder” button (Explorer, guarded, localized
  failure logging) and a “Check installation” verification that detects
  `PlayGTAV.exe` / `GTA5.exe` on disk and explains the Defender-quarantine cause
  when neither is present.
- **Keyboard navigation:** `Ctrl+1` / `Ctrl+2` / `Ctrl+3` jump to Dashboard,
  Settings and Log & History.
- **Designed empty state** for the activity log (bilingual, explains what to do
  next) instead of a blank list.

### Changed
- **Full design-system rewrite (`App.xaml`):** aurora/gradient-mesh background,
  glass surfaces (`GlassBrush`/`GlassAltBrush`), 16px rounded cards with soft
  depth, gold capsule primary button (23px radius) with drop shadow, secondary
  (21px) and ghost (14px) variants, icon squircles for stats, animated
  toggle switches (150ms knob transition), pill progress bar, panel headers with
  rounded top corners, and refined list styling. Retired the flat checkbox,
  flat progress bar and stat caption/value styles; `FlatProgress` became
  `PillProgress`.
- **Dashboard rebuilt as a bento grid:** gradient-mesh hero with eyebrow, title,
  gold rule, tagline, chip, Launch capsule + Restore glass button and
  proper-cropped artwork on the right (RTL-mirrored); icon-squircle stat strip;
  live status card with pill badge plus warning banner and artwork tile beside
  it; path card with four actions; quick-controls card with pill toggles;
  activity log and history cards — all five original dashboard elements kept.
- **Icon rail navigation:** 92px rail with brand mark and glyph+label items
  (Home / Settings / History / About) and a gold active marker; version moved to
  the status bar, which now also carries the live status, date and language
  switch.
- **Bilingual parity:** six new localization keys (buttons, path verification,
  empty log state, folder error) added to both English and Persian dictionaries
  — 137 keys each, no gaps.

## [1.0.8] - 2026-12-08
### Fixed
- **Dashboard content restored per user feedback:** full-height (230px) hero
  artwork with the Launch/Restore actions back inside the hero; the game path
  panel (path box, Browse/Save, live status) back on the dashboard; the
  activity log (fixed-height list) and the history card back on the dashboard;
  the live status pill moved into the status panel header.
- Side-rail navigation and the switchable Settings / Log & History pages are
  retained as focused views; quick controls and the four stat cards unchanged.

## [1.0.7] - 2026-12-08
### Changed
- **UI structure redesigned (Phoenix-style layout reference from tweakfa.com):**
  side navigation rail with active-state marker (Dashboard / Settings / Log &
  History / About + language & version pinned at the rail bottom); the single
  scrollable body now hosts three switchable sections instead of one long page.
- **Dashboard section:** slim hero banner, four big-number stat cards (system
  date, target date, game status color-coded, session time), action card with
  launch/restore buttons and a live status pill, status panel + side stack
  (system warning + artwork), and a quick-controls card with divider-separated
  rows (auto-start / tray / hotkey) — matching the reference's list-row style.
- **Settings section:** game path card (path box, Browse/Save, status line) and
  settings card (editable target date + the three toggles) as a focused page.
- **Log & History section:** activity log (fixed-height list, severity bars)
  and history card with empty state, as a dedicated page.
- System title bar kept (no custom chrome); gold accent + flat-only design
  language retained throughout.

## [1.0.6] - 2026-12-08

### Changed
- Bolder visual direction (user-selected): deeper background (#06070A), stronger panel
  borders, brighter muted text; hero title raised to 34px with a 5px gold rule and a
  bordered gold status chip; stats numbers 24px in accent gold; thicker section-title
  markers and panel-header separators; larger primary button (16px/50px); header and
  About titles bumped; log timestamps brightened.

## [1.0.5] - 2026-12-08

### Fixed
- Dead buttons: the redesigned window tag lost `Loaded="OnWindowLoaded"` (and
  `Closing`/`Closed`), so the tray icon, global hotkey, session subscriptions, and the
  About-window hook (`RequestShowAbout`) were never wired — About silently did nothing.
  Restored all three event bindings plus `Icon`.
- Restored the Browse / Save Path buttons dropped in the redesign
  (`BrowsePathCommand` / `SavePathCommand`).

### Changed
- Body is now a vertical ScrollViewer — long settings/log/history content scrolls
  instead of being clipped; log list and art panel got fixed heights with internal scroll.
- Window defaults restored to the original 1240×840 (min 1040×700) so more of the
  dashboard fits at once.

## [1.0.4] - 2026-12-08

### Fixed
- Startup crash: the hero accent bar used `HorizontalAlignment="Start"`, which is not a
  WPF value (valid values are Left/Right/Center/Stretch) — XAML enums are only validated
  at runtime, so the build stayed green while every launch threw. Replaced with `Left`
  (mirrors correctly under RTL FlowDirection).

### Changed
- Added a static pre-delivery rule to the project checklist: reject `Start`/`End` in
  alignment attributes across all XAML files.

## [1.0.3] - 2026-12-08

### Fixed
- Startup crash (`TypeConverterMarkupExtension` XamlParseException): the redesigned
  main window referenced five resources that do not exist — `InputBox`, `SettingRow`,
  `SettingLabel`, `StatusBrush`, `PathOkBrush`. Rebound to the real design-system keys
  and VM brush properties (`PathTextBox`, `DarkCheckBox`, `PathStatusBrush`, `StatusBrush`).
- Main-window bindings realigned to the actual ViewModel surface (status, progress,
  warning, stats, settings, history, footer, header clock) — several labels would have
  rendered empty even after the crash was fixed.
- Window `FlowDirection` now uses `Loc.IsRtl` + `BoolToFlowDir` (same as the About
  window) instead of a non-existent `AppDirection` property; the header Exit button was
  removed (no such command exists — exiting stays in the tray menu as before).
- Error dialogs now include the full exception chain, so the root cause (missing
  resource name, XAML line) is visible directly.

### Changed
- Settings panel restored the editable game-date field (`TargetDateInput`); status panel
  shows auto-time / game-process / session-time rows; history panel regained its clear
  action and empty state; footer restored the `Footer.Auto` / `Footer.Tray` texts.

## [1.0.2] - 2026-12-08

### Fixed
- Startup crash on first launch: the main window referenced image paths that do not
  exist (`Assets/logo.png`, `Assets/hero.jpg`, `Assets/michael.jpg`). Restored the
  working assets — `WindowIcon` binding for the header, `Assets/Images/hero-gta5.jpg`,
  `Assets/Images/michael-sunset.jpg` — and the shared `VazirFont` resource.
- Restored the static window title (`GTA V Play App`) that single-instance window
  activation depends on; the previous binding targeted a non-existent `WindowTitle` property.
- A failed startup now shuts the app down instead of lingering invisibly while holding
  the single-instance mutex — which made every later launch exit silently with no window.

## [1.0.1] - 2026-12-08

### Added
- Justified text alignment for the long-form About sections.

### Fixed
- The activity log now re-renders in the active language on every language switch —
  previously written lines (including localized digits in dates and timestamps) update live.
- Version bumped to 1.0.1 so this build cannot be confused with the pre-release 1.0.0 package.

### Changed
- Structural UI redesign: full-width hero, dedicated action bar (Start / Restore), unified
  full-width stats strip, and panel header bars carrying titles and in-panel actions.

## [1.0.0] - 2026-12-08

First official release: complete flat design-system redesign on top of the full feature set.

### Added

- One-click launch flow: disable automatic time sync, set the system date to the game date (default `2017-10-18`, editable in Settings), start `PlayGTAV.exe`.
- Sub-second process watcher (500 ms poll, 30 s startup grace, 1.5 s absent threshold) — the clock comes back within **~2 seconds** of game exit, including Task Manager kills.
- Automatic clock restore: monotonic elapsed-time estimate, exact `w32time\Start` restoration, service restart, forced NTP resync.
- Crash-safe pending-restore snapshot written before any clock mutation; startup health check; launch-failure rollback.
- Complete **English/Persian localization** (default English) with a persistent language choice and live RTL/LTR switching.
- Professional **NSIS installer** with Add/Remove Programs entry and an uninstaller (optional settings wipe).
- **About window** with the exact Error Code 0 explanation and a GitHub link.
- Session history (last 20), start with Windows, auto-tray on game start + auto-show after restore, `Ctrl+Alt+L` launch hotkey.
- Flat dark **design system**: deep palette + gold accent, type scale, gold section markers, integrated stats strip, LED status pill, flat activity bar, severity-barred activity log.

### Fixed

- Disposed tray-icon crash (`ObjectDisposedException: Object name: 'Icon'`) via a private tray icon clone and correct disposal order.
- Global error dialog is now localized with actionable next-step copy.
- Tray icon falls back to the launcher's own icon when the game path is invalid at startup.

### Pre-release development history

Internal iterations that led to this release (superseded, kept here for honesty):

- **1.1.1** — tray-icon fix, localized error dialog, microcopy and alignment pass.
- **1.1.0** — bilingual localization, installer, About window, five new features, sub-2 s restore, flat-UI mandate.
- **1.0.0 (dev)** — initial internal build.
