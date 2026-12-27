// This file is part of Keepass2Android, Copyright 2025 Philipp Crocoll.
//
//   Keepass2Android is free software: you can redistribute it and/or modify
//   it under the terms of the GNU General Public License as published by
//   the Free Software Foundation, either version 3 of the License, or
//   (at your option) any later version.
//
//   Keepass2Android is distributed in the hope that it will be useful,
//   but WITHOUT ANY WARRANTY; without even the implied warranty of
//   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//   GNU General Public License for more details.
//
//   You should have received a copy of the GNU General Public License
//   along with Keepass2Android.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics;
using Android.OS;
using Android.Preferences;
using Android.Runtime;
using Android.Text;
using Android.Text.Method;
using Android.Text.Util;
using Android.Util;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using AndroidX.Core.Content;
using Google.Android.Material.Dialog;
using keepass2android;

namespace keepass2android
{
  public static class ChangeLog
  {
    public static void ShowChangeLog(Context ctx, Action onDismiss)
    {
      MaterialAlertDialogBuilder builder = new MaterialAlertDialogBuilder(ctx);
      builder.SetTitle(ctx.GetString(Resource.String.ChangeLog_title));
      List<string> changeLog = new List<string>{
        BuildChangelogString(ctx, new List<int>{Resource.Array.ChangeLog_1_16}, "1.16"),
                // Fork (白い熊 鍵暗号): BEGIN generated from CHANGELOG-shiroikuma.md by build-scripts/fork-changelog.py — do not edit by hand
                BuildForkChangelogString("1.16-r2+012", "2026-12-27", new[]{
                    "A short vibration when a held filter chip or group heading is ready to move — the system’s long-press tick, once, when the drag starts. A plain tap does not vibrate, nor does the explanation that opens when a held chip is let go without moving.",
                    "The measures of the filter look are settings of the UI page, under “Measures” in the section “Filters”: the frame of a chip that is off (1.25 dp) and that is on (3 dp), the glow’s width (3 dp) and strength (100 %), the badge’s size (16 dp) and its number (10 sp), and the fold-under’s corner radius (14 dp). Each list offers “Default” first. They travel in the export with the colours.",
                    "鍵暗号 no longer wakes ten times a second while nobody uses it. When the random number generator was first used — on opening a database — it read the app’s own process handle for extra entropy. On Android, .NET then watches for the app’s own exit by checking every 100 ms, for as long as the app lives. That was the whole background load: about 23 timer wake-ups a second and nearly seven hours of processor time in a week. The handle is no longer read; the other sources of entropy and the system’s random number generator stay.",
                    "Found with the new timer trace (below), which named the waiting loop in its first look.",
                    "The screen that switches to the 鍵暗号 keyboard no longer leaves a timer behind. It checked twice a second whether the keyboard had been switched, and went on checking for the life of the app after it had closed; every switch added another check. The check now runs only while that screen is in front, and stops when it closes.",
                    "Opening an entry with TOTP again and again no longer stacks background refreshes of its code — the newest one replaces the one before.",
                    "The TOTP countdown of an entry runs once, also when the entry is left and opened again within a second.",
                    "A new switch “Timer trace” on the UI page, under Diagnostics, off by default. While it is on, the app writes once a minute every timer it has running — what it runs, what it belongs to, how often — and how much work it did in the background, to files/diag/kagiango-timers_<date>.txt. It is there to find what keeps the app busy while nobody uses it."}),
                BuildForkChangelogString("1.16-r2+008", "2026-12-20", new[]{
                    "The search field is always there, under the title row of every group and of the search results — no longer behind the magnifier. The round search button is gone with it, and what the title row’s ⋮ held is behind the ⋮ inside the field.",
                    "Search results: the query is in the field, with the count — found and all entries, as “214 / 1,832” — and the list narrows while the query is typed. The title is “Search results” alone.",
                    "Under the field, the filter row shows what is on as tokens, each with a ✕ that switches it off; while nothing is on, it shows the pinned filters as thin chips. The round button at its right, with the number of things that are on, opens the fold-under.",
                    "The fold-under has one line per group: “Show only” (Exclude expired), “Search in” (name, URL, user name, password, notes, other fields, tags, group name) and “Sort by” on the search results; “Sort by” alone on a group. “All” in its foot shows every chip at once, “Less” one line per group; “Clear” and the ✕ beside the count switch everything back. It stays open until it is folded, also after the app was closed, and scrolls away with the list.",
                    "The sort order is chosen there, as a chip; the dialog “Sort by…” of the menu is gone. A sort order other than by name is a token in the row.",
                    "A search from the “Advanced Search” form sets these filters; “Regular expression” and “Case sensitive” stay on the form and show as tokens while they are on.",
                    "No search results is a line under the filters, not a screen of its own, so that a filter can be switched back.",
                    "A chip that is on has a 3 dp frame in its group’s colour, bold text and a soft glow, never a fill. Held and dragged, a chip moves within its group, a group by its heading; carried up into the row, a chip is pinned. Held and let go, it says what it does.",
                    "The UI page has a section “Filters” with a colour for every part, and “Reset filter order” under Maintenance. Order, pins and open state travel in the export.",
                    "Not used, because they have no meaning here: the share bar (entries do not fall into exclusive states) and 族 (no screen lists apps). The entries with TOTP keep their title row as it was."}),
                BuildForkChangelogString("1.16-r2+007", "2026-12-14", new[]{
                    "The static fields of every loaded library are roots of the search, not only the app's own: the runtime's, the Android binding's, AndroidX's. 1.16-r2+006 did not free the group screens closed by the lock, and the heap dump had shown their holder to be a C# root the search could not reach. A static field is read only where that cannot run code of consequence: always when its type has no initialiser, otherwise not for types that bind a Java class and not in namespaces that wrap native state.",
                    "The walk follows every kind of object again except the runtime's weak tables, handles, threads and those namespaces; the narrower fence of 1.16-r2+003 could not have followed what a library holds. A search that does not finish is still seen and not repeated.",
                    "The Java heap dump of 1.16-r2+005 is taken out again. It answered its question — nothing on the Java side holds the screens — and a file that can contain what the screens showed should not be written without need. The switch's description is back to its earlier text."}),
                BuildForkChangelogString("1.16-r2+006", "2026-12-14", new[]{
                    "The TOTP countdown and the check for pending syncs of a group screen run on the main thread, as timed callbacks taken off again on pause. Upstream ran both as loops on worker threads, every second and every twenty seconds, with the screen in hand. The Java heap dump of 2026-12-14 showed three group screens, closed by the lock five minutes earlier, that no Java root reached and that no field on the C# side held: only the C# runtime's own references kept them. What is left is a parked worker thread whose stack still carries a pointer to the screen, which the collector honours until the thread is used again."}),
                BuildForkChangelogString("1.16-r2+005", "2026-12-14", new[]{
                    "A screen still held at the third look, five minutes after the first, gets a Java heap dump, files/diag/kagiango-heap_<date>_<time>.hprof, once per start of the app. The search for holders sees the C# side only; the trace of 2026-12-14 showed a group screen closed by the lock surviving four forced collections with no route of ours leading to it, and let go 2 h 39 min later with no event in the app. The dump can contain what the app's screens showed; the switch's description says so, in English and Japanese.",
                    "A screen destroyed while the app is already in the background also sets off the background collection, three minutes later."}),
                BuildForkChangelogString("1.16-r2+004", "2026-12-14", new[]{
                    "The app collects once, three minutes after it left the front. A destroyed screen stays in memory until both runtimes collect, and an app idling in the background does not collect for an hour or more: the trace of 2026-12-13 shows 4 and then 9 destroyed screens kept for 1 h 09 min and 1 h 23 min and then let go all at once, with nothing of the app's holding them. This is not behind the Leak trace switch.",
                    "Two more looks, at 5 and at 20 minutes after the first, each with a forced collection, so that the trace shows whether a screen is kept for a minute or for good. The background collection is written to the trace with the screens it freed."}),
                BuildForkChangelogString("1.16-r2+003", "2026-12-13", new[]{
                    "The search for what holds a screen crashed the app. In 1.16-r2+002 it ran on the main thread and read into the runtime's weak tables; nine tombstones between 2026-12-10 and 2026-12-13 show the same native crash in it, each a second after a leaked= line, the last one in the middle of an autofill. The search now runs on a thread of its own and reads only objects that can hold a screen: the app's own, those with a Java side, callbacks, collections, tasks and timers.",
                    "A search that does not finish is seen and not repeated. The trace writes search started before it searches; if the process ends during a search, the next process writes that down and leaves the search off — the leaked screens are still listed — until Leak trace is switched off and on again.",
                    "Every destroyed screen is checked. The check is counted from the last screen destroyed, not the first, and comes back for a screen that was destroyed a moment before it ran; such screens used to be passed over for good, and the trace said leaked=0 while they were still in memory.",
                    "A second look after half a minute names what still holds a screen once the short-lived holders are gone.",
                    "The lock receiver lets go of its screen when the screen is destroyed (all three kinds of screen that register it).",
                    "A group, search-result or autofill-result screen takes its search listeners, the suggestions cursor and the list adapter off their views when it is destroyed; the three listeners hold the screen weakly.",
                    "The database chooser takes its adapter off the grid when it is destroyed.",
                    "The background-sync and TOTP countdown loops of a group screen end at once on pause instead of holding the screen until their delay runs out (up to twenty seconds), and a quick pause and resume no longer leaves a second pair of loops running."}),
                BuildForkChangelogString("1.16-r2+002", "2026-12-08", new[]{
                    "The in-app change log lists every release of the fork again: its fork entries are generated from this changelog when the app is built, so 1.15-r3+021, 1.16-r1+001 and 1.16-r2+001, which were missing, now appear, and no release can be left out again.",
                    "The version code is one higher with every build instead of being computed from upstream's; the fork's version is kept in fork.properties, and the manifest's version lines stay as upstream ships them. A build refuses to overwrite an existing APK."}),
                BuildForkChangelogString("1.16-r2+001", "2026-12-08", new[]{
                    "Rebased onto upstream 1.16-r2 (versionCode 257); the fork build counter restarts at +001. One artefact: shiroikuma-kagiango_1.16-r2+001_arm64-v8a.apk (arm64-v8a, signed with the same certificate as every earlier release, so it installs over them). The build 1.16-r1+002 was never released; its changes are in this one.",
                    "The 109 strings upstream has not translated are translated, so every key of the default strings file now exists in values-ja: passkey settings and messages (provider, sync and backup, user verification, trusted browsers, unknown-browser and unverified-app warnings), background synchronisation and its Wi-Fi and SSID settings, QuickUnlock blocking on an unsecured device, the secure-display check, photo attachments, Samba and WebDav settings, the keyboard-switch notes, and the change-log entries of 1.13 to 1.15.",
                    "Where an English text names a \"folder\", the Japanese says ディレクトリ.",
                    "More places to search from. Until now the trace looked only from the app's own static fields and the screens still open, and in a month of traces answered \"no managed path\" for every screen it reported. It now also starts from every C# object that Android itself keeps alive (a listener, a receiver, a posted runnable) and from the runtime's timers and queued work.",
                    "Every route, not one. A leaked screen is listed with each distinct route of fields that reaches it, identical routes counted once, ordered by how telling they are: static fields and runtime queues first, live and already-leaked screens next, Android-held callbacks after that, the screen's own view listeners last. At most 25 routes per screen are written. A callback is named by the method it calls.",
                    "What the app did. The trace records screens created and destroyed, the app coming to the front and leaving it, lock (with whether QuickUnlock was allowed and whether the timeout caused it), unlock, and Android's requests to give memory back.",
                    "When a leaked screen is let go. While destroyed screens are still in memory the trace looks every 30 seconds, without forcing a collection, and writes which screens were freed, in which half minute, and how long each was held; screens freed at a forced collection are marked as such.",
                    "The switch (UI page → Diagnostics → Leak trace) is unchanged and off by default; the file is still files/diag/kagiango-leaks_<date>.txt.",
                    "CLAUDE.md no longer contains the signing password. The password it showed was retired on 2026-11-30 and opens nothing; the keystore and certificate are unchanged."}),
                BuildForkChangelogString("1.16-r1+001", "2026-11-29", new[]{
                    "Rebased onto upstream 1.16-r1 (versionCode 256); the fork build counter restarts at +001. One artefact: shiroikuma-kagiango_1.16-r1+001_arm64-v8a.apk (arm64-v8a, signed). This build has been compiled and compared in the code; it has not yet been checked on a device.",
                    "104 colour roles instead of 33 seeded slots (Theming/ThemeColors.cs): foundation, text, buttons, dialogs, switches, check boxes and radio buttons, menus, lists, text fields, bars, unlock screen, entry list, list icons, floating button, entry view, settings pages, toasts, and the UI page itself with its seven section-icon colours.",
                    "Nothing is stored until a colour is set. A role's default names another role (or a mix of two), so changing a foundation colour reaches every item that was never given a colour of its own. The two primaries #FFFF00 and #000000 and the colours that carry meaning are written once, in the role table. The palette that earlier builds seeded into the preferences is taken out again once; colours that were chosen by hand are kept.",
                    "Upstream's layouts stay untouched. An overlay (ThemeOverlay.Sk, 87 colour attributes) points upstream's and Material's colour attributes at role colour resources, and a resources loader lays the stored colours over them and over upstream's 46 md_theme_* names before any activity inflates anything (Android 11 and later; older systems show each role's default). A screen built from older colours rebuilds itself when it comes back.",
                    "One colour mode. Upstream's night colours would override the roles, so the app no longer follows the Light / Dark / System design setting.",
                    "Literal colours upstream wrote into layouts are repainted from roles: grey hairlines, the drawer's app name, black text on preference rows, grey plug-in details, the ⋮ of entry fields, the blue gradient and grey tiles of the database and storage pickers, and the row the autofill service shows in other apps.",
                    "Menu icon colours moved to the family's current defaults: heavy green #00A550, heavy blue #0066FF, light blue #00B0FF, orange #FF8000, rose #FF3D7F, red #FF0000.",
                    "Every button is an outlined pill, app-wide, through the theme's view inflater: 3 dp and bold for the main action (a button upstream drew filled, a dialog's confirming button), 1.25 dp otherwise, never filled; a button that deletes is red. Icon-only buttons stay glyphs.",
                    "Every dialog gets its ground, frame, title and text from the dialog roles and a pill button bar, including dialogs nobody themed by hand. Deleting entries or groups and clearing the offline cache confirm with a red pill.",
                    "Every switch is the outlined switch: a round outline with a solid dot, right when on, left and dim yellow when off, the travel animated. Check boxes that are settings are drawn as that switch; check boxes that choose entries of a list (password generator character sets, search fields) and radio buttons stay selection marks in their own roles.",
                    "Action lists in dialogs (storage type, add attachment, add child database, backup pickers, the directory browser) are full-width pills with an icon coloured by what the row does; value pickers stay plain lists.",
                    "Toasts are a framed panel in the toast roles while the app is in front.",
                    "Every popup-menu and overflow row is a full-width outlined pill with its icon inside at the left, coloured by what the row does, and a › when it opens something; rows that delete are red, disabled rows at 38 %; checkable rows are plain with the compact outlined switch; group dividers are a clear 1 dp line; the menu panel has its own ground and frame.",
                    "Every menu item has an icon and a role (a table keyed by item id; menus built in code say it through their group id).",
                    "A popup opened low on the screen is shifted up instead of scrolling.",
                    "The entry-field popup and the recent-file popup are AppCompat popups now. The long-press context menus, which nothing could open any more, are removed.",
                    "A folding accordion. 23 sections, all folded by default; a tap on a heading folds or unfolds it (› / ⌄), and a section's rows are built when it is first opened.",
                    "A chip index under the Settings pill: one chip per section, each as wide as its content, with the section's icon. A tap opens the section and scrolls to it; a long press drags the chip, the chips reorder live under the finger and the sections follow. Order and fold state are stored with the appearance settings and travel in the export.",
                    "Section icons in seven colours by meaning on every heading and chip; no two neighbouring sections share a colour.",
                    "A swatch row for every role, in the section of its item; the swatch shows the colour in force, and “Default” in the colour picker takes a stored colour away.",
                    "Action rows are pills that hug their label, with their icon inside; every row has an icon sized by its label.",
                    "Maintenance: “Reset section order” and “Reset all colours” (replacing “Reset to signature palette”).",
                    "Font weights are named in the app's language.",
                    "“App language” is the first section and the first chip. Its dialog pins 日本語 and English on top as two pills; under them one framed, scrolling box holds “System default” and the other languages, each with its flag, its own name, its country and its tag.",
                    "A short list: Japanese and English, then only the languages translated to four fifths or more of upstream's strings — Catalan, Czech, Danish, German, Greek, Spanish, French, Italian, Dutch, Polish, Portuguese (Portugal), Russian, Slovak, Slovenian, Turkish, Vietnamese, simplified Chinese. Upstream's language setting shows the same list. A language chosen earlier stays in force.",
                    "The 145 upstream strings that upstream's Japanese translation lacks (passkeys, photo capture, SMB, WebDAV chunking, the 1.13–1.16 change logs, and more) are translated; every string of the theme has its Japanese twin. Default and Japanese key sets are equal (1172 keys).",
                    "A row icon on the UI page is centred on its label rather than on the label's first line.",
                    "Two toasts raised by the business-logic library keep the system look.",
                    "The plate of a selected list row keeps upstream's green."}),
                BuildForkChangelogString("1.15-r3+021", "2026-11-20", new[]{
                    "The fork as it stood at this release, on upstream 1.15-r3 — the whole list of what it adds to stock rather than a delta. The builds 1.15-r3+013 to +020 have no entries of their own; what they brought is in this list.",
                    "App id shiroikuma.kagiango, launcher label 白い熊 鍵暗号 — installs side-by-side with the official Keepass2Android.",
                    "AppNames.PackagePart → kagiango, making the C#-derived content providers, custom permissions, and internal intent actions unique vs upstream (keepass2android.kagiango.*, kp2a.kagiango.*); manifest permission/authority literals and searchable_offline.xml updated to match.",
                    "Keyboard bridge fix: Intents.LockDatabase / Intents.KeyboardCleared use the shiroikuma.kagiango prefix so the bundled KP2A keyboard's lock-key and clear-on-lock keep working under the new app id; file-chooser provider authorities likewise.",
                    "NoNet (offline) flavor only — no cloud-storage SDKs, no QR scanner.",
                    "Fork versioning <UPSTREAM>+<NNN> (versionCode <UPSTREAM_CODE>*10000+N) with the manifest as single source of truth; build-scripts/fork-build.sh builds the signed release, copies it to ~/tmp, and auto-bumps N.",
                    "The build counter is zero-padded to three digits in versionName (+007, +014) so ~/tmp, the phone's /sdcard/tmp and the release list all sort in build order — the sister-app family convention, adopted here from 1.15-r3+007. versionCode keeps the plain number, and releases published before it (1.15-r3+6 and earlier) are never retagged. The bump reads the counter as base 10 explicitly, because a padded 008 would otherwise be parsed as octal and abort the build.",
                    "arm64-v8a only, from 1.15-r3+008: the artefact is shiroikuma-kagiango_<version>_arm64-v8a.apk, matching the sister-app naming convention. fork-build.sh runs a fork make apk_arm64 target — upstream's apk_split arm64 line without the other three RIDs, and without that target's rename step, which still points at a net8.0 directory this fork does not produce. The universal APK it replaces spent three quarters of its 54 MB on armeabi-v7a, x86 and x86_64 payload the target phone cannot run; the arm64 build is ~23 MB. The build then inspects lib/ in the finished APK and aborts unless it holds arm64-v8a and nothing else, because a silent fallback to the universal build would install perfectly well and go unnoticed. make apk and make apk_split both remain if a non-arm64 target is ever needed.",
                    "Release signing via gitignored keystore.properties → ~/.android-keystores/shiroikuma-kagiango.jks.",
                    "Build hardening: packaging outputs are purged before every build and the built APK's embedded versionCode is verified against the manifest — a stale MSBuild package aborts the build instead of shipping.",
                    "New-issue form fixed and repository de-branded to this fork.",
                    "No donation prompts, from 1.15-r3+021: “Donate a beer” is gone from the group, entry, entry-editor and database-picker menus and from the unlock screen's drawer; the donation reminder never opens, the change log no longer appends its donate line, and the two donate options are removed from the display settings.",
                    "New ShiroikumaUiActivity (Settings list, main-screen overflow menu, or long-press the settings cog): a programmatically built, deeply indented page of sections exposing per-element colors and fonts.",
                    "Theming layer under Theming/: ThemeColors (slot table), ThemeConfig (prefs), FontManager (import/cache/list external fonts), Kp2aTheme (apply helpers), ThemeSeeder (signature palette with versioned re-seeding; newly added slots self-heal onto existing installs without touching user choices), plus FontPickerDialog and ColorPickerDialog.",
                    "External-font picker renders each font name in its own glyphs; app-wide global font; per-slot font family/weight/size.",
                    "App-language selector at the top of the page.",
                    "Signature palette: pure #000000 backgrounds, pure #FFFF00 text/borders/icons.",
                    "Pressable rows are outlined pills (black-yellow skill), from 1.15-r3+021: a thick Settings pill right under the page title opens the app's own settings; Export / Import… is its section's main pill (3 dp, bold, ›); Reset to signature palette a thin one (1.25 dp, no ›). Each pill's explanation sits beneath it. Rows with a control of their own — colours, fonts, language, switches, the backup directory, the token — stay plain rows.",
                    "Rows with explanations carry a bold label, a dim-gold description and a thin dim-gold rule down the left edge (the rule spans pill + explanation on the pill rows); the dim gold is a settable slot, This page → Descriptions (#C8C800), and changing it — or the page text — repaints the page. The token row's Regenerate is a regular pill instead of bare text.",
                    "Minimal row padding: no 48 dp minimum height anywhere on the page, 2 dp above and below each row, compact switches — a row is as tall as its content.",
                    "“Folder” → “directory” throughout the fork's backup strings, English and Japanese.",
                    "kxkb heading style: a section is a full-width 1px spacer marking the border with the previous group, then a 20 sp bold accent title carrying a word-width underline; sub-headings are the same one size down (17 sp, 1.5 dp underline), indented and without the full-width spacer.",
                    "Unlock screen (PasswordActivity), themed end to end from 1.15-r3+012: the blue toolbar_bg banner artwork is a solid unlock-background fill, with the app bar, the scrims shown when the bar folds under the keyboard, the window status-bar colour and the drawer's status-bar strip following it; the collapsing title takes the toolbar-title colour and font. A walk over the whole form (Kp2aTheme.ApplyUnlockForm) puts every element into the unlock slots — labels and checkbox captions, fields with hint, underline and cursor, buttons (filled ones black with an accent border, compound icons tinted), checkbox boxes, icons, spinners (a wrapped adapter for the selected and dropdown rows, accent arrow, black popup with an accent border) and the hairline rules — so the key-file, OTP and challenge-response modes are covered as well as password-only. Hamburger in the title-row icon colour; the eye icon's hard-coded grey filter replaced; the resting fingerprint icon accent while the error/success icons keep their own colours. The navigation drawer (surface, header, app name, buttons with icons) follows.",
                    "Entry & group lists (PwEntryView/PwGroupView): titles, usernames, group paths; traced list icons (black body, yellow ring, yellow line content).",
                    "Title rows: group screens, search results, and TOTP search use a NoActionBar theme + own toolbar (the Material 3 ActionBar surface tint ignores runtime overrides) so background, title, icons, and status bar are fully themeable.",
                    "FABs: black background, yellow border, yellow icon.",
                    "Settings pages (app settings, database settings, and the UI page itself): NoActionBar + own toolbar; preference rows themed live as they attach (titles, subtitles, category headers, icons, accent-tinted switches and checkboxes); slots for settings background / item title / item subtitle / category header.",
                    "Entry view: own toolbar, themed background, field-label and field-value slots, traced-icon tint for the per-field icons and three-dot menus, accent on outlined buttons (previous versions, restore/remove history, attachments) and the TOTP countdown bar, themed edit FAB; re-themes when a plugin injects a field.",
                    "Start screen, database-selection screens: title row and status bar themed.",
                    "QuickUnlock: the same banner treatment and form walk as the unlock screen (the blue watch-shield artwork gone, title, filename, label, field, fingerprint icon, bottom bar, the rule above it); the \"screen lock required\" panel on a bordered black surface; the sensor error/enable dialog themed.",
                    "The launch window: the placeholder Android draws while an activity is still starting — the zoom-in flash — comes from the theme alone, before any runtime theming can run, and showed the Material primary status bar over a dark grey window. android:statusBarColor, android:windowBackground and android:windowSplashScreenBackground are #000000 in all four Kp2aTheme_* styles and their API-35 overrides (Resources/values/colors_shiroikuma.xml), so the flash is black. From 1.15-r3+021 the splash icon is named in the theme too (windowSplashScreenAnimatedIcon → splash_icon_kagiango, the lock mark inset 16 % so the splash's circle mask never clips it) on a black windowSplashScreenIconBackgroundColor: left to the system, EMUI drew the launcher icon on its own white square plate.",
                    "Progress dialogs: the framework ProgressDialog behind \"Working…\" (every unlock, save, sync and export) and the unlock screen's delayed \"Loading…\" dialog go through the fork's dialog themer, which now finds the framework dialog's title and tints progress spinners — black surface, 2 dp yellow border, yellow title, message and spinner.",
                    "Help glyphs: the (i) help view is drawn with an icon font, so it takes colour only and the global app-font pass skips it; its help dialog is themed.",
                    "Entry editor (Add entry / Edit entry), themed end to end from 1.15-r3+015: own toolbar (title, back, save and close in the title-row slots, black status bar) and the entry-view background. A walk over the whole form (Kp2aTheme.ApplyEditForm) gives every outlined field a yellow box (1 dp, 2 dp while focused), yellow hint and start/end icons (person, password, link, notes, tag, the eye toggle) and yellow text, cursor, selection and handles; the outlined buttons (add additional string, configure TOTP, add/delete attachment) yellow text, icon and border; the filled password-generator button black with a yellow ring; the entry-icon button a bordered black plate around the entry's own icon; the …/paperclip icons, the expiry checkbox and its field in the palette. Extra-string rows and attachment buttons created while editing are themed as they are added. The dialogs opened from the editor — edit extra string, TOTP setup (radios and algorithm dropdown included), discard changes, overwrite attachment — get the dialog chrome and the same form walk.",
                    "New-entry template picker (Standard entry / Credit card / E-Mail / …), from 1.15-r3+015: black surface with a 2 dp yellow border; every template is its own rounded, yellow-bordered button with a press ripple, separated by gaps, so each row reads as something to tap; yellow text and icons instead of the grey filter; the dialog is only as wide as its widest row rather than Material's fixed width.",
                    "Multi-select in the group list, from 1.15-r3+021: long-pressing an entry no longer pushes the title row down under AppCompat's action-mode bar or turns the status bar blue — edit / delete / copy / move / navigate appear in their own themed bar below the title row (SelectionBarActionMode), with a ✕ to end the selection.",
                    "Dialogs: generic alert-dialog theming (black rounded surface, 2dp yellow border, themed title/message, accent buttons).",
                    "Launcher icon: black-yellow (traced lock mark in #FFFF00).",
                    "Export / Import is the first section of the UI page (Kōjiki-style placement): the panel entry, the backup directory, and — directly beneath them rather than in a section of their own — the automation switch, the 「Use authorization token?」 switch, and the token row (shown only while a token is actually being asked for).",
                    "The panel (ExportImportDialog): a bordered black-and-yellow box carrying title, intro, an all-files-access prompt when that permission is missing, the tappable backup-directory box, the newest-backup line (queried each time the panel opens, with its size), 全選択 plus the category checkboxes, and the button bar.",
                    "Button bar in ArcaneChat form: Cancel alone on the left, Import and Export grouped on the right, all round pills — black fill, thin accent stroke, accent text and ripple.",
                    "Backup directory is shown in warn-red until it is set — in the panel *and* on the UI page row — and can be typed in or picked with a built-in directory browser. It is stored in its own prefs file, so it never travels inside a backup.",
                    "Eleven categories, mirroring the app's own settings screens: colors (UI page), fonts (UI page) with imported font files as an independently selectable sub-option, display & language, security, QuickUnlock, password access (keyboard/autofill/TOTP), file handling, TrayTotp, password-generator profiles, debug log.",
                    "Category keys are scanned from the preference XML screens at runtime, so a setting a future upstream release adds is carried by the next rebase rather than by remembering to edit a list.",
                    "One ZIP per export, named shiroikuma-kagiango_<yyyy-MM-dd_HH-mm-ss>.zip (the sister-app family convention — no version, no infix, no suffix), holding manifest.json plus one <id>.json per category and the font files under fonts/.",
                    "Nothing partial ever survives. Both callers — the panel and the headless receiver — go through one writer (Kp2aBackup.ExportToDirectory) that builds the archive under <name>.part and renames it only once it is whole, removing the partial in a finally that covers cancellation, exceptions and success alike. A run that fails or is stopped leaves the backup directory exactly as it found it: no short archive, no stray partial, and nothing half-written that could be offered for import.",
                    "Which categories start ticked is the app's own answer, carried on the category definition (DefaultSelected, defaulting to on) and used by the panel and the automation contract alike, so the in-app sheet and a sister app's picker open on one set of ticks. Only the debug log starts unticked — it is derived, disposable and regenerated on use.",
                    "Import merges per key rather than wiping, so a restore never destroys settings a category didn't cover and re-importing the same file is idempotent; categories absent from the archive are skipped, and one failing category never aborts the others.",
                    "Security — the export is an allow-list, not a deny-list. Only keys a category claims are written. On top of that, kp2a_ioc_* (the biometric unlock's Android-Keystore-wrapped master password, with its _iv/_mode companions) and KP2A.PasswordAct.AuxFileIoc* (serialized IOConnectionInfos, which can carry a remote-storage user name and password) are excluded outright. The same filter runs on import, so a hand-edited ZIP cannot inject a credential key back into the app.",
                    "Dialog chain: acknowledging a successful export or import closes the info dialog, the panel, and the UI settings page together; the import dialog offers \"Restart now\" (relaunch so every restored setting is re-read) and \"Later\", both of which close the chain. Failures (\"Export failed…\", \"No categories selected.\") close only themselves, leaving the panel open to fix and retry.",
                    "Info dialogs use the fork's black surface with the 2 dp yellow border.",
                    "MANAGE_EXTERNAL_STORAGE is declared so the backup directory can be anywhere on shared storage.",
                    "StateExportReceiver implements the sister-app wire contract on shiroikuma.kagiango.action.EXPORT_STATE, …LIST_CATEGORIES and …CANCEL_EXPORT, so 自由作業盤's 保存復元 project can back this app up headlessly in one run.",
                    "EXPORT_STATE runs the ordinary category ZIP export with no Activity: extras optional token, optional path (an absolute directory that overrides the configured directory), optional items (comma list of category ids; absent = the default set, i.e. exactly the categories answered as on), optional progress_action, plus the reply_action / reply_package / reply_id trio.",
                    "LIST_CATEGORIES answers id<TAB>label<TAB>parent<TAB>on|off per line — the third field is the parent id on sub-options (fonts.files under fonts) and empty otherwise, and the fourth says whether the item starts ticked, so the caller's picker is drawn from this app's answer rather than a guess.",
                    "CANCEL_EXPORT stops a running export, declared on the same exported receiver — a stop path on a (correctly non-exported) service could not be reached from another app at all. It takes an optional token plus an optional reply_id, sends no reply of its own, and is a silent no-op when nothing is running, when the export already finished, or when the reply_id names another request — so it is safe to send at any time.",
                    "A cancel is honoured between entries: the write loop polls a volatile flag and unwinds at the next category boundary — never a thread interrupt, never a mid-write kill, never System.exit. The partial file is deleted, and the cancelled run answers its own original request with ERROR:cancelled through the normal reply channel, under the same single-fire interlock that guards a success, so the run is proven ended rather than left carrying on unseen.",
                    "Reply is a fresh broadcast with FLAG_INCLUDE_STOPPED_PACKAGES — no ResultReceiver, PendingIntent or Messenger, and no reliance on the ordered-broadcast result, both of which EMUI severs between third-party apps. Exactly one terminal reply per request, behind a single-fire interlock; the work runs on a background thread under GoAsync().",
                    "Progress carries real counts, never a percentage (区分 3/11 — … with structured current/total/unit), throttled to one every 500 ms with the completion one always sent.",
                    "Distinct, debuggable errors: automation disabled, bad token, device-locked, no-directory, no-storage-access, unknown category in items: ….",
                    "The gate inverted in v2, and for one reason: a pasted secret cannot survive a wipe. automation_enabled now defaults on and a new automation_require_token defaults off, so an app that has just been restored onto a clean phone answers the batch without anyone having configured anything. Both checks live in a single AutomationAuth.Refuse() returning either nothing or the exact ERROR: line, so \"disabled\" and \"bad token\" cannot drift apart.",
                    "A token sent to an app that is not asking for one is ignored, never refused. Tokens outlive the setting they were pasted for; refusing them would turn one switch being off into half a batch mysteriously failing. When a token *is* required it is still compared constant-time.",
                    "The token still lives in its own prefs file and is never part of an export. Its row shows it abbreviated, copies the whole thing on tap, and carries a Regenerate action that warns pasted copies must be updated — and it is hidden entirely unless 「Use authorization token?」 is on, so a 48-character secret never sits under an off switch inviting a pointless paste.",
                    "AutomationProvider, an exported ContentProvider at shiroikuma.kagiango.automation, answering describe / export / import / cancel — so 白い熊 応用管理 can back this app up with its settings and put them back on a wiped phone. A provider rather than another broadcast action because a broadcast cannot tell you who sent it, and because a caller drawing a list of every installed app needs a synchronous answer.",
                    "Three checks on the caller, in order, each because the one before it is not enough (AutomationCallers): an exact package name — never a prefix, since a package name is not a namespace anyone owns and any sideloaded app may call itself shiroikuma.evil; the uid the kernel reports, because a declared attribution can be borrowed and a uid cannot; and a pinned signing certificate, because whichever caller package is absent from a device is a name anyone can take — and a clean phone is exactly a device where not everything is installed yet.",
                    "The payload moves through a ParcelFileDescriptor the caller opens — not a path, not a content:// URI. The descriptor is duplicated inside the provider call (the original dies with the binder transaction) and closed in a finally, and the reply is sent only *after* it is closed, since a caller cannot checksum or encrypt a file we are still holding open.",
                    "import exists only here. It never gets a broadcast action: an import overwrites this app's preferences, and the receiver above is exported with no permission — an import there would let any app on the phone rewrite a password manager's security settings.",
                    "Work runs in AutomationDataService, a non-exported dataSync foreground service. The notification is raised before the job is even looked up, because once startForegroundService() has been called the platform kills the process if no notification follows — so a caller retrying with a stale job id would otherwise kill the very app it was backing up. If the platform refuses a background foreground-service start, the job still runs in-process rather than being dropped; if nothing can run it, the descriptor is closed and the caller is told, never left waiting. A 60-second watchdog reaps a job whose service start was accepted but never delivered.",
                    "An import is spooled to a file rather than held in memory, and each category is committed synchronously — the caller force-stops the app the instant we report success, so an asynchronous write would be lost and the restore would claim success over missing data.",
                    "describe tells the truth about a password manager's backup. Its contains list ends with the verbatim line *\"Settings only — never the database, the master password or a stored login\"*, so a green backup row in 応用管理 can never be mistaken for a backup of your .kdbx — which this export deliberately does not carry.",
                    "Capability discovery through three shiroikuma.automation.* manifest <meta-data> entries, readable across every installed package without waking the app — a frozen app cannot be asked anything. <queries> names both caller packages, without which our reply broadcast's setPackage would fail silently on Android 11+ and the caller's certificate could not be read at all.",
                    "Fork entries (dated, newest first) merged chronologically with the upstream change log in one dialog.",
                    "Dialog fully themed: black surface, yellow border on all four sides (text pane padded so it cannot cover the stroke), themed body/heading colors driven by the theme slots, accent OK button.",
                    "App-drawn black-yellow fingerprint dialog (ShiroikumaFingerprintDialog) replacing the untheme-able system BiometricPrompt: themed title/subtitle/status, yellow fingerprint icon, accent Cancel.",
                    "Authenticates via the compat fingerprint API against the same Android-keystore cipher; on devices where the legacy API is unusable it silently falls back to the system prompt (auto-fallback on immediate errors, before any sensor contact).",
                    "Used by the unlock screen's automatic prompt, the fingerprint button, QuickUnlock, and fingerprint setup (the automatic prompt previously bypassed the fork dialog via an adapter-typed overload — fixed).",
                    "Diagnostics: probe results are appended to Android/data/shiroikuma.kagiango/files/fp-probe.txt (EMUI suppresses app logcat output).",
                    "From 1.15-r3+017: the fingerprint dialog kept the unlock screen in a static field for the life of the process — it now keeps the application context; OperationRunner, a process-wide singleton, kept its last progress dialog (and with it that screen) after dismissing it — it now lets go.",
                    "Leak trace (UI page → Diagnostics, off by default): watches every screen; a few seconds after one is destroyed it forces full managed and Java collections and, if destroyed screens survive, logs them together with the chain of fields holding each one, found by walking the managed object graph from every static field and every live screen (“no managed path” means the Java side holds it). Written to Android/data/shiroikuma.kagiango/files/diag/kagiango-leaks_<yyyy-MM-dd>.txt (never .log — EMUI's nightly clean-up deletes those); the leak-trace.txt of +017 is moved in.",
                    "Known open: the group screens and the entry editor of a session can stay in memory from lock until the next unlock; the tracer is there to name what holds them.",
                    "All fork-added strings provided in English and Japanese (values / values-ja)."}),
                BuildForkChangelogString("1.15-r3+012", "2026-09-13", new[]{
                    "Unlock screen and QuickUnlock themed end to end: the blue banner artwork replaced by the unlock background; every label, field (hint, underline, cursor), checkbox, icon, button, spinner row and hairline in the palette, in every master-key mode; the navigation drawer too",
                    "The launch flash is black: status bar, window and splash background set in the theme itself, since the window Android shows while the app starts is drawn before any of our code runs",
                    "The \"Working…\" progress dialog after every unlock (and for save, sync and export) and the \"Loading…\" dialog: black surface, yellow border, yellow text and spinner",
                    "Help (i) glyph keeps its icon font under a global app font; its help dialog themed"}),
                BuildForkChangelogString("1.15-r3+008", "2026-09-05", new[]{
                    "arm64-v8a only: the APK drops the armeabi-v7a, x86 and x86_64 payload (54 MB → 23 MB) and is named shiroikuma-kagiango_<version>_arm64-v8a.apk; the build aborts unless the finished APK holds exactly that one ABI"}),
                BuildForkChangelogString("1.15-r3+007", "2026-09-05", new[]{
                    "Build counter zero-padded to three digits in the version name (+007), so builds sort in order everywhere; earlier tags stay as they are"}),
                BuildForkChangelogString("1.15-r3+6", "2026-09-04", new[]{
                    "保存復元 automation contract v2: automation on by default, the authorization token optional (off by default, and a token sent when none is asked for is ignored rather than refused)",
                    "Data door for 白い熊 応用管理: an exported ContentProvider (describe / export / import / cancel) that admits a caller only on exact package name, kernel uid and pinned signing certificate, moves the backup through a file descriptor the caller opens, and is the only place an import exists",
                    "Backup work runs as a dataSync foreground service; imports are spooled to a file and committed synchronously so a force-stop right after success loses nothing"}),
                BuildForkChangelogString("1.15-r3+3", "2026-07-31", new[]{
                    "Backup: each category says whether it starts ticked (only the debug log starts off) — the in-app sheet and LIST_CATEGORIES use the same answer",
                    "CANCEL_EXPORT stops a running export at the next category boundary and takes its partial file with it",
                    "Exports are built under a .part name and renamed only once whole, so a failed or cancelled run leaves the backup folder untouched"}),
                BuildForkChangelogString("1.15-r3+2", "2026-07-25", new[]{
                    "Rebased onto upstream 1.15-r3 (background sync no longer loses the key file; translation updates)",
                    "Export / Import as the first section of the 白い熊 鍵暗号 UI page: one timestamped ZIP of every setting across eleven categories (colours, fonts and their files, display and language, security, QuickUnlock, password access, file handling, TrayTotp, generator profiles, debug), with an allow-list that never writes the Keystore-wrapped master password or a stored remote login; import merges key by key",
                    "保存復元 automation contract: EXPORT_STATE / LIST_CATEGORIES broadcasts for a headless backup by a sister app, with real progress counts and one terminal reply"}),
                BuildForkChangelogString("1.15-r2+13", "2026-07-24", new[]{
                    "Black-yellow title row and status bar on the start, database-selection and QuickUnlock screens"}),
                BuildForkChangelogString("1.15-r2+12", "2026-07-24", new[]{
                    "Fingerprint: the unlock screen's automatic prompt now uses the themed fork dialog (it was bypassing it and going straight to the system prompt)"}),
                BuildForkChangelogString("1.15-r2+11", "2026-07-24", new[]{
                    "Change log: side borders no longer covered by the text pane",
                    "Fingerprint dialog: try the themed prompt on Huawei despite the legacy API quirks, with silent fallback to the system prompt"}),
                BuildForkChangelogString("1.15-r2+10", "2026-07-24", new[]{
                    "Black-yellow change log — fork changes merged chronologically with the upstream log",
                    "Black-yellow fingerprint unlock dialog (app-drawn prompt instead of the system one)"}),
                BuildForkChangelogString("1.15-r2+9", "2026-07-24", new[]{
                    "Black-yellow settings pages and entry view; new colour/font slots on the 白い熊 鍵暗号 UI page"}),
                BuildForkChangelogString("1.15-r2+3", "2026-06-08", new[]{
                    "Black-yellow launcher icon"}),
                BuildForkChangelogString("1.15-r2+2", "2026-06-05", new[]{
                    "白い熊 鍵暗号 UI page: per-element colours and fonts, app language; signature black-yellow palette across unlock screen, entry/group lists, title rows, list icons and buttons"}),
                BuildForkChangelogString("1.15-r2+1", "2026-06-05", new[]{
                    "Fork of keepass2android as 白い熊 鍵暗号 (shiroikuma.kagiango): installs alongside the original, offline (NoNet) flavor only"}),
                // Fork (白い熊 鍵暗号): END generated
                BuildChangelogString(ctx, new List<int>{Resource.Array.ChangeLog_1_15,
#if !NoNet
                    Resource.Array.ChangeLog_1_15_net
#endif
				}, "1.15"),
                BuildChangelogString(ctx, new List<int>
                {
                    Resource.Array.ChangeLog_1_14,
#if !NoNet
                    Resource.Array.ChangeLog_1_14_net
#endif
                }, "1.14"),


                BuildChangelogString(ctx, new List<int>{Resource.Array.ChangeLog_1_13}, "1.13"),

                BuildChangelogString(ctx, new List<int>{Resource.Array.ChangeLog_1_12
#if !NoNet
					,Resource.Array.ChangeLog_1_12_net
#endif
                }, "1.12"),
                BuildChangelogString(ctx, new List<int>{Resource.Array.ChangeLog_1_11
#if !NoNet
                    ,Resource.Array.ChangeLog_1_11_net
#endif
                }, "1.11"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_10, "1.10"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_09e, "1.09e"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_09d, "1.09d"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_09c, "1.09c"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_09b, "1.09b"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_09a, "1.09a"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_08d, "1.08d"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_08c, "1.08c"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_08b, "1.08b"),
                BuildChangelogString(ctx, Resource.Array.ChangeLog_1_08, "1.08"),
                ctx.GetString(Resource.String.ChangeLog_1_07b),
                ctx.GetString(Resource.String.ChangeLog_1_07),
                ctx.GetString(Resource.String.ChangeLog_1_06),
                ctx.GetString(Resource.String.ChangeLog_1_05),
                ctx.GetString(Resource.String.ChangeLog_1_04b),
                ctx.GetString(Resource.String.ChangeLog_1_04),
                ctx.GetString(Resource.String.ChangeLog_1_03),
                ctx.GetString(Resource.String.ChangeLog_1_02),
#if !NoNet
				ctx.GetString(Resource.String.ChangeLog_1_01g),
                ctx.GetString(Resource.String.ChangeLog_1_01d),
#endif
				ctx.GetString(Resource.String.ChangeLog_1_01),
                ctx.GetString(Resource.String.ChangeLog_1_0_0e),
                ctx.GetString(Resource.String.ChangeLog_1_0_0),
                ctx.GetString(Resource.String.ChangeLog_0_9_9c),
                ctx.GetString(Resource.String.ChangeLog_0_9_9),
                ctx.GetString(Resource.String.ChangeLog_0_9_8c),
                    ctx.GetString(Resource.String.ChangeLog_0_9_8b),
                    ctx.GetString(Resource.String.ChangeLog_0_9_8),
#if !NoNet
					//0.9.7b fixes were already included in 0.9.7 offline
					ctx.GetString(Resource.String.ChangeLog_0_9_7b),
#endif
					ctx.GetString(Resource.String.ChangeLog_0_9_7),
                    ctx.GetString(Resource.String.ChangeLog_0_9_6),
                    ctx.GetString(Resource.String.ChangeLog_0_9_5),
                    ctx.GetString(Resource.String.ChangeLog_0_9_4),
                    ctx.GetString(Resource.String.ChangeLog_0_9_3_r5),
                    ctx.GetString(Resource.String.ChangeLog_0_9_3),
                    ctx.GetString(Resource.String.ChangeLog_0_9_2),
                    ctx.GetString(Resource.String.ChangeLog_0_9_1),
                    ctx.GetString(Resource.String.ChangeLog_0_9),
                    ctx.GetString(Resource.String.ChangeLog_0_8_6),
                    ctx.GetString(Resource.String.ChangeLog_0_8_5),
                    ctx.GetString(Resource.String.ChangeLog_0_8_4),
                    ctx.GetString(Resource.String.ChangeLog_0_8_3),
                    ctx.GetString(Resource.String.ChangeLog_0_8_2),
                    ctx.GetString(Resource.String.ChangeLog_0_8_1),
                    ctx.GetString(Resource.String.ChangeLog_0_8),
                    ctx.GetString(Resource.String.ChangeLog_0_7),
                    ctx.GetString(Resource.String.ChangeLog)
                     };

      String version;
      try
      {
        PackageInfo packageInfo = ctx.PackageManager.GetPackageInfo(ctx.PackageName, 0);
        version = packageInfo.VersionName;

      }
      catch (PackageManager.NameNotFoundException)
      {
        version = "";
      }

      string warning = "";
      if (version.Contains("pre"))
      {
        warning = ctx.GetString(Resource.String.PreviewWarning);
      }

      builder.SetPositiveButton(Android.Resource.String.Ok, (dlgSender, dlgEvt) => { ((AndroidX.AppCompat.App.AlertDialog)dlgSender).Dismiss(); });
      builder.SetCancelable(false);

      WebView wv = new WebView(ctx);
#if DONATION_BILLING
      wv.SetWebViewClient(new DonateLinkWebViewClient(ctx));
#endif

      // Fork (白い熊 鍵暗号 UI): pad the WebView so its opaque background does not paint over
      // the themed dialog border on the left/right edges.
      var wvContainer = new FrameLayout(ctx);
      int sidePad = (int)(4 * ctx.Resources.DisplayMetrics.Density + 0.5f);
      wvContainer.SetPadding(sidePad, 0, sidePad, 0);
      wvContainer.AddView(wv);

      builder.SetView(wvContainer);
      Dialog dialog = builder.Create();
      dialog.DismissEvent += (sender, e) =>
      {
        onDismiss();
      };
      // Fork (白い熊 鍵暗号 UI): the WebView carries the themed page background; the dialog
      // surface, title and OK button follow the theme too.
      if (Theming.Kp2aTheme.TryColor(ctx, Theming.ThemeSlot.PageBackground, out var wvBg))
        wv.SetBackgroundColor(wvBg);
      else
        wv.SetBackgroundColor(Color.Transparent);
      wv.LoadDataWithBaseURL(null, GetLog(changeLog, warning, dialog.Context), "text/html", "UTF-8", null);

      dialog.Show();
      Theming.Kp2aTheme.ApplyAlertDialog(dialog);
    }

#if DONATION_BILLING
    /// <summary>
    /// Opens the in-app donation screen when the donate link is clicked. Other links are opened externally,
    /// like the WebView does without a WebViewClient.
    /// </summary>
    private class DonateLinkWebViewClient : WebViewClient
    {
      public const string DonateLinkUrl = "https://keepass2android.invalid/donate";

      private readonly Context _context;

      public DonateLinkWebViewClient(Context context)
      {
        _context = context;
      }

      public override bool ShouldOverrideUrlLoading(WebView view, IWebResourceRequest request)
      {
        return HandleUrl(request.Url?.ToString());
      }

      public override bool ShouldOverrideUrlLoading(WebView view, string url)
      {
        //called instead of the overload above on Android < 7
        return HandleUrl(url);
      }

      private bool HandleUrl(string? url)
      {
        if (url == DonateLinkUrl)
        {
          Util.StartDonation(_context);
          return true;
        }
        if (url == null)
          return false;
        try
        {
          Util.GotoUrl(_context, url);
        }
        catch (ActivityNotFoundException)
        {
          App.Kp2a.ShowMessage(_context, Resource.String.error_failed_to_launch_link, MessageSeverity.Error);
        }
        return true;
      }
    }
#endif

    private static string BuildChangelogString(Context ctx, int changeLogResId, string version)
    {
      return BuildChangelogString(ctx, new List<int>() { changeLogResId }, version);

    }

    // Fork (白い熊 鍵暗号): one fork-version block in the same format as the upstream entries.
    private static string BuildForkChangelogString(string version, string date, string[] items)
    {
      string result = "白い熊 鍵暗号 " + version + " (" + date + ")\n";
      foreach (var item in items)
        // fork items are plain text, and the log is rendered as HTML: keep a literal <version> visible
        result += " * " + item.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;") + "\n";
      return result;
    }


    private static string BuildChangelogString(Context ctx, List<int> changeLogResIds, string version)
    {
      string result = "Version " + version + "\n";
      string previous = "";
      foreach (var changeLogResId in changeLogResIds)
      {
        foreach (var item in ctx.Resources.GetStringArray(changeLogResId))
        {
          if (item == previous) //there was some trouble with crowdin translations, remove duplicates
            continue;
          result += " * " + item + "\n";
          previous = item;
        }
      }

      return result;

    }

    /// <summary>
    /// Text of the donate link in the changelog. In 1.16 builds with in-app donations, it invites users to try them out.
    /// </summary>
    private static int GetDonateLinkTextId(Context ctx)
    {
#if DONATION_BILLING
      try
      {
        string? version = ctx.PackageManager!.GetPackageInfo(ctx.PackageName!, 0)!.VersionName;
        if (version != null && version.StartsWith("1.16"))
          return Resource.String.ChangeLog_tryInAppDonation;
      }
      catch (PackageManager.NameNotFoundException)
      {
      }
#endif
      return Resource.String.ChangeLog_keptDonate;
    }

    private const string HtmlEnd = @"</body>
</html>";

    private static string GetLog(List<string> changeLog, string warning, Context ctx)
    {
      string secondaryColor = "31628D";
      string onSurfaceColor = "171D1E";
      if (((int)ctx.Resources.Configuration.UiMode & (int)UiMode.NightMask) == (int)UiMode.NightYes)
      {
        secondaryColor = "99CBFF";
        onSurfaceColor = "E1E4D6";
      }

      // Fork (白い熊 鍵暗号 UI): drive the changelog colours from the theme slots.
      string bodyCss = "";
      if (Theming.Kp2aTheme.TryColor(ctx, Theming.ThemeSlot.Accent, out var accentColor))
        secondaryColor = (accentColor.ToArgb() & 0xFFFFFF).ToString("X6");
      if (Theming.Kp2aTheme.TryColor(ctx, Theming.ThemeSlot.PageText, out var pageTextColor))
        onSurfaceColor = (pageTextColor.ToArgb() & 0xFFFFFF).ToString("X6");
      if (Theming.Kp2aTheme.TryColor(ctx, Theming.ThemeSlot.PageBackground, out var pageBgColor))
        bodyCss = "      body         { background-color:#" + (pageBgColor.ToArgb() & 0xFFFFFF).ToString("X6") + " }\n";

      string HtmlStart = @"<html>
  <head>
    <style type='text/css'>
" + bodyCss + @"      a            { color:#" + onSurfaceColor + @" }
      div.title    {
          color:#" + secondaryColor + @";
          font-size:1.2em;
          font-weight:bold;
          margin-top:1em;
          margin-bottom:0.5em;
          text-align:center }
      div.subtitle {
          color:#" + secondaryColor + @";
          font-size:0.8em;
          margin-bottom:1em;
          text-align:center }
      div.freetext { color:#" + onSurfaceColor + @" }
      div.list     { color:#" + onSurfaceColor + @" }
    </style>
  </head>
  <body>";


      StringBuilder sb = new StringBuilder(HtmlStart);
      if (!string.IsNullOrEmpty(warning))
      {
        sb.Append(warning);
      }
      bool inList = false;
      bool isFirst = true;
      foreach (string versionLog in changeLog)
      {
        string versionLog2 = versionLog;
        bool title = true;
        if (isFirst)
        {

          bool showDonateOption = false; // Fork: no donate line in the change log.
          ISharedPreferences prefs = PreferenceManager.GetDefaultSharedPreferences(ctx);
          if (prefs.GetBoolean(ctx.GetString(Resource.String.NoDonationReminder_key), false))
            showDonateOption = false;

          long usageCount = prefs.GetLong(ctx.GetString(Resource.String.UsageCount_key), 0);

          if (usageCount <= 5)
            showDonateOption = false;
          if (!Util.HasDonationOption)
            showDonateOption = false;

          if (showDonateOption)
          {
            if (versionLog2.EndsWith("\n") == false)
              versionLog2 += "\n";
#if DONATION_BILLING
            string donateUrl = DonateLinkWebViewClient.DonateLinkUrl;
#else
            string donateUrl = ctx.GetString(Resource.String.donate_url,
                new Java.Lang.Object[]{ctx.Resources.Configuration.Locale.Language,
                                ctx.PackageName
                });
#endif

            versionLog2 += " * <a href=\"" + donateUrl
                           + "\">" +
                           ctx.GetString(GetDonateLinkTextId(ctx))
                           + "<a/>";
          }
          isFirst = false;
        }
        foreach (string line in versionLog2.Split('\n'))
        {
          string w = line.Trim();
          if (title)
          {
            if (inList)
            {
              sb.Append("</ul></div>\n");
              inList = false;
            }
            w = w.Replace("<b>", "");
            w = w.Replace("</b>", "");
            w = w.Replace("\\n", "");
            sb.Append("<div class='title'>"
                    + w.Trim() + "</div>\n");
            title = false;
          }
          else
          {
            w = w.Replace("\\n", "<br />");
            if ((w.StartsWith("*") || (w.StartsWith("•"))))
            {
              if (!inList)
              {
                sb.Append("<div class='list'><ul>\n");
                inList = true;
              }
              sb.Append("<li>");
              sb.Append(w.Substring(1).Trim());
              sb.Append("</li>\n");
            }
            else
            {
              if (inList)
              {
                sb.Append("</ul></div>\n");
                inList = false;
              }
              sb.Append(w);
            }
          }
        }
      }
      sb.Append(HtmlEnd);
      return sb.ToString();
    }
  }
}