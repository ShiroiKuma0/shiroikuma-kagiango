<div align="center">

<img src="src/keepass2android-app/Resources/mipmap-xxxhdpi/ic_launcher_offline.png" width="120" alt="白い熊 鍵暗号 icon" />

# 白い熊 鍵暗号

**A KeePass 2.x password manager for Android, restyled head-to-toe in signature black-yellow.**

A fork of [keepass2android](https://github.com/PhilippC/keepass2android) with **major additions**: a per-element theming page (colors and fonts for every surface), a one-ZIP export/import of every setting, a sister-app backup door that checks who is knocking, an app-drawn black-yellow fingerprint dialog, one filter look for groups and search results, a chronologically merged fork+upstream change log, a built-in leak tracer and timer trace, no background CPU drain, no donation prompts, and the offline-only NoNet build.

Installs **side-by-side** with Keepass2Android (app id `shiroikuma.kagiango`). Built for **arm64-v8a**.

**📥 Latest release: [`1.16-r2+012`](https://github.com/ShiroiKuma0/shiroikuma-kagiango/releases/latest)** — [all releases & APK downloads »](https://github.com/ShiroiKuma0/shiroikuma-kagiango/releases)

</div>

---

## 🎨 白い熊 鍵暗号 UI — every item its own colour
A dedicated page (reachable from Settings, the overflow menu, or a long-press on the settings cog) holds **104 colour roles and the fonts** of the whole app — text, buttons, dialogs, switches, menus, lists, fields, bars, the unlock screen, the entry list, the entry view, toasts, and the page itself. The defaults are pure `#000000` and pure `#FFFF00`, written once; a role follows its default until you set it, so changing one foundation colour reaches everything you never touched. Upstream's layouts are not edited: the roles are laid over them at run time.

The page is a **folding accordion with a draggable chip index**: tap a chip to jump to its section, hold and drag it to reorder the page. Every section has an icon in one of seven colours that say what kind of thing it is. “App language” comes first, with a flag picker that lists only the languages the app is really translated into.

## 💊 Pills, outlined switches and menus you can read
Every button is an **outlined pill** — thick and bold for the main action, thin for the rest, red when it deletes, never filled. Every switch is an outline with a solid dot. Every menu row is a full-width pill with an icon **coloured by what the row does** — green opens and saves, blue edits, orange copies and moves, rose locks and hides, red deletes — and a › when it opens something. Dialogs, action lists and toasts follow the same roles.

## 🖤💛 Black-yellow across every screen
Not just a dark theme: the unlock screen, database chooser, group lists, entry view, settings pages, QuickUnlock, dialogs, the status bar, and the launcher icon all follow the black-yellow palette. Where Material 3 refuses runtime coloring (its ActionBar surface tint), screens carry their own toolbars so the title rows obey the theme too.

The two unlock screens are themed **end to end** — no blue banner artwork, no grey labels, no white spinner text or blue checkbox: every field, hint, underline, cursor, icon, button, spinner row and hairline is in the palette, in every master-key mode, and so is the drawer behind the hamburger. The black reaches even where runtime code cannot: the window Android shows while the app is still launching is black rather than the stock blue-barred flash, and the “Working…” dialog after every unlock is a black surface with a yellow border.

Adding or editing an entry stays in the palette too: the template picker is a narrow column of yellow-bordered buttons, and the editor's fields, icons, buttons and dialogs are black with yellow outlines — no grey title row, no light-green generator button.

## 💾 Export / import every setting — as one ZIP
The first section of the UI page backs the app up and restores it. Tick what you want — colors, fonts (and the font files you imported), display and language, security, QuickUnlock, password access, file handling, TrayTotp, password-generator profiles, debug — and Export writes **a single timestamped ZIP**; Import merges it back key by key, so a restore never destroys what it didn't cover. Categories mirror the app's own settings screens and their keys are read from the preference definitions at runtime, so settings a future upstream adds are carried along automatically.

Because this is a password manager, the export is an **allow-list**: only keys a category claims are ever written, and the biometric unlock's Keystore-wrapped master password and any stored remote-storage logins are excluded outright — on import as well as export, so a hand-edited archive cannot inject a credential back in. Your database, its master password, and the backup directory itself never travel inside a backup.

An archive is built under a `.part` name and renamed only once it is whole, so a run that fails — or is stopped — leaves the backup directory exactly as it found it: no short archive, no stray partial.

A sister app can run the same export **headlessly**. That switch now ships **on** — a phone that has just been wiped has nobody left to configure it — while 「Use authorization token?」 stays off by default and reveals the token only if you actually ask for one; a token sent to an app that isn't asking is ignored rather than refused, so turning one switch off never breaks somebody else's batch. The app states which categories start ticked, so the caller's picker opens on our answer rather than a guess, and a running export can be **cancelled from outside**: it unwinds at the next category boundary and takes its partial file with it.

---

## 🚪 A data door that checks who is knocking
[白い熊 応用管理](https://github.com/ShiroiKuma0) can back this app up **with its settings** and put them back on a wiped phone. That goes through an exported `ContentProvider`, not a broadcast, for a blunt reason: **a broadcast cannot tell you who sent it**, and the caller is the one supplying the destination.

A caller is admitted on three counts, each because the one before it isn't enough: an **exact package name** — never a prefix, because a package name is not a namespace anyone owns and any sideloaded app can call itself `shiroikuma.evil`; the **uid the kernel reports**, which cannot be borrowed the way a declared name can; and a **pinned signing certificate**, because whichever caller isn't installed yet is a name anyone can take — and a freshly wiped phone is exactly where that is true. The backup itself travels through a file descriptor the caller opens, so nothing is ever written to a path we chose. **Restore lives only behind that check** — never on the unauthenticated broadcast, because an import rewrites a password manager's security settings.

And the door is honest about what it hands over: its own self-description ends with *"Settings only — never the database, the master password or a stored login"*. A green backup row can never be mistaken for a backup of your `.kdbx`.

---

## 🫆 App-drawn fingerprint dialog
The system biometric prompt renders outside the app and ignores theming — so the fork draws its own black-yellow fingerprint dialog (yellow-traced icon, themed text, accent Cancel), authenticating through the compat fingerprint API against the same Android-keystore cipher. If the device cannot serve the legacy API, it silently falls back to the system prompt, so unlocking always works.

## 🔍 A leak tracer that names the holder
Switch on **Diagnostics → Leak trace** on the UI page and, a few seconds after any screen closes, the app forces a full collection, checks whether that screen is really gone, and if it is not, walks the object graph — from its own static fields, those of every loaded library, timers and everything Android holds — to write down **the chains of fields still leading to it**. It looks again after 30 seconds, 5 minutes and 20 minutes, and records when a screen is finally let go. The search runs on its own thread and switches itself off if it ever fails to finish. Off by default; it writes plain `.txt` files under the app's own `diag/` directory. Independently of the switch, the app collects once a few minutes after it leaves the front, so closed screens do not linger for hours.

## 🧹 Filters you can see — groups and search results alike
The search field is always under the title row, with the filters that are on shown as tokens beside it — each with a ✕ to switch it off. A round button opens the **fold-under**: one line per group (“Show only”, “Search in”, “Sort by”), chips with a 3 dp frame and a glow when on, never a fill. Hold a chip to drag it within its group or up into the row to pin it; a short vibration says it is ready to move. Colours and measures of every part are settings of the UI page, and travel in the export.

## 🔋 Quiet in the background
Upstream's KeePassLib reads the app's own process handle for extra entropy; on Android that makes .NET poll every 100 ms for the app's own exit, for as long as it lives — nearly seven hours of processor time in a week, measured. 白い熊 鍵暗号 does not read it, and has no leaked keyboard-switch timers or stacked TOTP refreshes either: idle, it does nothing. Found with **Diagnostics → Timer trace**, which lists every active .NET timer once a minute, with what it runs and how often.

## 📜 Merged change log
The change-log dialog shows the fork's own dated entries merged chronologically on top of the upstream history — one themed black-yellow timeline of everything, from upstream 0.7 to the newest fork build.

## 📴 Offline-only (NoNet)
Only the **NoNet** flavor is built: no cloud-storage SDKs, no QR scanner, no network permissions beyond what the offline app needs — and no “Donate a beer” menu items, drawer button or reminder pop-ups. Your database stays on the device.

---

## Built on keepass2android
A fork of [keepass2android](https://github.com/PhilippC/keepass2android) by Philipp Crocoll (app id `shiroikuma.kagiango`, so it coexists with the official build). Keepass2Android is the reference KeePass 2.x/KeePassXC-compatible password manager for Android, with its portable KeePass core, secure bundled keyboard, and autofill support. The code remains under GPLv3.

## Building
```bash
git clone --recurse-submodules git@github.com:ShiroiKuma0/shiroikuma-kagiango
cd shiroikuma-kagiango            # branch: custom
# prerequisites: dotnet 9 + android workload, nuget, JDK 21, Android SDK + NDK r26d
# (ANDROID_SDK_ROOT / ANDROID_HOME / ANDROID_NDK_ROOT exported; see CLAUDE.md → Building)
./build-scripts/fork-build.sh     # signed NoNet release APK (arm64-v8a)
                                  # → ~/tmp/shiroikuma-kagiango_<version>_arm64-v8a.apk
```
