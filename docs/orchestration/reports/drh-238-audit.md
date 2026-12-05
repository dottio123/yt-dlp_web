# DRH-238 visual audit

## Recommended

1. **BUG** Unlabeled URL field and preview thumbnail has empty alternative text -> give the field a programmatic label and make preview content accessible [S] [impact high] [source] `Components/Pages/Home.razor`.
2. History chevron is already a keyboard-operable `<button aria-expanded>`; play/delete handlers on the row do not stop propagation, so action clicks also toggle expansion -> stop propagation on row actions [M] [impact high] [source] `Components/Pages/History.razor`.
3. History action controls use tiny icons and title-only names -> provide visible or screen-reader labels and consistent 40px mobile targets [S] [impact high] [source] `Components/Pages/History.razor`, `wwwroot/app.css`.
4. At 390px History toolbar select/delete/search controls share a cramped row, search is visibly clipped, and sort/filter controls wrap below -> stack select/search and give search full width [S] [impact med] [seen] `Components/Pages/History.razor`, `wwwroot/app.css`.
5. Light `--text-muted` #94a3b8 on #f8fafc measures 2.56:1 (WCAG AA needs 4.5:1) -> darken token [S] [impact high] [source] `wwwroot/app.css`.
6. Reduced-motion handling only disables sidebar transitions; progress, pulse, shimmer, and modal animations still run -> disable nonessential animations/transitions under reduced motion [S] [impact med] [source] `wwwroot/app.css`.
7. Several pages use inline hard-coded red/white/black colors and repeated arbitrary spacing/style values -> route colors through shared tokens and consolidate repeated rules [M] [impact med] [source] `Components/Pages/Home.razor`, `Components/Pages/History.razor`, `wwwroot/app.css`.

## Rendered pass\n\nInspected Home, History, Logs, and Cookies in dark/light at 1280px and 390px (16 route/theme/viewport combinations). All loaded with HTTP 200; document width matched viewport in all captures. Screenshots were kept in the temp audit directory and removed after inspection. History showed clear toolbar crowding/clipped search at 390px; Logs filter pills exceed the viewport horizontally at 390px. Fixture log JSONL did not match the UI model and rendered the default 0001 timestamp, so log-row visual details are not representative. About/media modals and download progress/result/error states require interaction and were source-reviewed only.\n\n## Download

1. URL input has no `for`/`id` label association -> add stable input id and connect existing label [S] [impact high] [source] `Components/Pages/Home.razor`.
2. Preview title/channel can overflow beside thumbnail for long text -> add `min-width: 0` and truncation or wrapping to the text column [S] [impact med] [source] `Components/Pages/Home.razor`, `wwwroot/app.css`.
3. Preview failure is a quiet muted sentence without recovery hint -> offer a concise retry/paste guidance message [S] [impact low] [source] `Components/Pages/Home.razor`.
4. Options toggle's chevron rotation has inline transition without reduced-motion handling; nested options labels lack consistent `for` links -> centralize motion and associate labels [S] [impact med] [source] `Components/Pages/Home.razor`, `wwwroot/app.css`.
5. Busy/progress and error feedback rely on color and small muted status text -> improve status hierarchy and ensure live announcements for state changes [M] [impact med] [source] `Components/Pages/Home.razor`.

## History`n`n1. At 390px action/selection toolbar is visibly cramped and search clipped; table remains within document width but only Download and Type columns are visible in the captured viewport -> prioritize the main title/actions on mobile [M] [impact high] [seen] `Components/Pages/History.razor`, `wwwroot/app.css`.

1. Chevron button is keyboard-operable, but row action handlers bubble to the `<tr>` toggle -> stop propagation for play/delete actions [S] [impact med] [source] `Components/Pages/History.razor`.
2. Icon-only refresh, delete, play, and file actions depend on `title` tooltips -> add accessible names and normalize tap targets to 40px [S] [impact high] [source] `Components/Pages/History.razor`, `wwwroot/app.css`.
3. Toolbar search has inline 210px minimum width and controls wrap inconsistently on phones -> make search fluid and arrange filter/sort/select actions in a predictable mobile stack [S] [impact med] [source] `Components/Pages/History.razor`, `wwwroot/app.css`.
4. Dense table columns and nested file table require horizontal scrolling on narrow screens -> prioritize title/actions on mobile or use a compact card presentation [M] [impact med] [source] `Components/Pages/History.razor`, `wwwroot/app.css`.
5. Select checkboxes are reduced to 16px with only a 36px narrow column -> enlarge hit area while preserving the narrow visual column [S] [impact med] [source] `wwwroot/app.css`.

## Logs`n`n1. At 390px filter tabs extend past the viewport (Errors tab clipped) despite no document-level horizontal overflow -> allow horizontal scrolling or wrap tabs [S] [impact med] [seen] `Components/Pages/Logs.razor`, `wwwroot/app.css`.

1. Filter controls and log-row metadata use small uppercase/muted text with uneven spacing -> align labels and establish a clearer type/spacing hierarchy [S] [impact med] [source] `Components/Pages/Logs.razor`, `wwwroot/app.css`.
2. Long log messages/client metadata can widen rows on mobile -> wrap long values and keep actions/filter controls within viewport [S] [impact med] [source] `Components/Pages/Logs.razor`, `wwwroot/app.css`.
3. Empty and filtered-empty states are visually similar -> distinguish “no logs yet” from “no matches” and offer a clear filter reset [S] [impact low] [source] `Components/Pages/Logs.razor`.

## Cookies

1. Upload/instructions page presents long explanatory copy and browser requirements as dense text -> break into scannable steps with consistent heading hierarchy [S] [impact med] [source] `Components/Pages/Cookies.razor`.
2. Upload status/success/error states do not share a consistent visual and announcement pattern -> use a uniform status treatment with live announcements [S] [impact med] [source] `Components/Pages/Cookies.razor`, `Components/CookieUpload.razor`.
3. Small upload/remove controls and status actions have inconsistent sizing -> align button heights and mobile tap targets [S] [impact med] [source] `Components/Pages/Cookies.razor`, `Components/CookieUpload.razor`, `wwwroot/app.css`.

## Shared/nav/modals

1. Collapsed icon rail hides navigation labels and depends on hover titles -> expose accessible names and verify focus indication/tooltips in collapsed state [S] [impact high] [source] `Components/Layout/NavMenu.razor`, `Components/Layout/NavMenu.razor.css`.
2. Header/sidebar and page content use different padding rhythms between desktop and mobile -> align shell gutters and heading spacing at 1280px/390px [M] [impact med] [source] `Components/Layout/MainLayout.razor.css`, `wwwroot/app.css`.
3. Theme toggle has hover styling but no explicit focus-visible rule -> add a consistent high-contrast keyboard focus ring [S] [impact high] [source] `wwwroot/app.css`.
4. About and media modals animate and use custom backdrop but do not honor reduced motion; modal keyboard focus treatment is inconsistent -> suppress motion and standardize focus/close affordances [S] [impact med] [source] `Components/AboutModal.razor`, `Components/MediaPlayerModal.razor`, `wwwroot/app.css`.
5. Modal content can exceed short/mobile viewports -> constrain height and allow internal scrolling with close control reachable [S] [impact med] [source] `wwwroot/app.css`.

## CSS hygiene

1. CSS mixes design tokens with literal red, black, white, and danger colors -> replace repeated literals with theme tokens where they represent UI surfaces/text [M] [impact med] [source] `wwwroot/app.css`.
2. Global stylesheet includes dense one-line preview rules and scattered page-specific exceptions -> format and group shared component rules by component [S] [impact low] [source] `wwwroot/app.css`.
3. Global reduced-motion block covers only nav transitions, while multiple keyframe effects remain active -> add a shared reduced-motion override for decorative motion [S] [impact med] [source] `wwwroot/app.css`.

Total: 25 items.

