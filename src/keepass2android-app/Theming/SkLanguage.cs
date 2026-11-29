// This file is part of the 白い熊 鍵暗号 fork of Keepass2Android.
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
using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace keepass2android.Theming
{
    /// <summary>
    /// The "App language" picker of the black-yellow theme. One stored value — upstream's own
    /// language preference — and upstream's way of applying it (LocaleManager.Language, then the
    /// caller recreates). The app's language codes are bare ("ja", "de"); flag, country line and
    /// the shown tag come from the likely country of the language and are display only.
    /// </summary>
    public static class SkLanguage
    {
        /// <summary>
        /// The languages offered, written once. Japanese and English are pinned; the others are the
        /// languages in which upstream's strings are translated to four fifths or more (measured
        /// against upstream's values/strings.xml; one row per language, not per regional variant).
        /// Measure again when rebasing onto a new upstream version.
        /// </summary>
        public static IReadOnlyList<string> Listed { get; } = new[]
        {
            "ja", "en",
            "ca", "cs", "da", "de", "el", "es", "fr", "it", "nl", "pl", "pt", "ru", "sk", "sl", "tr", "vi", "zh"
        };

        private static readonly string[] Pinned = { "ja", "en" };

        /// <summary>The preference value upstream stores for "follow the system".</summary>
        private static string SystemPrefCode => LanguageEntry.SystemDefault("").Code;

        // ---- stored value ---------------------------------------------------------------------------

        private static string StoredPref(Context ctx) =>
            AndroidX.Preference.PreferenceManager.GetDefaultSharedPreferences(ctx)
                .GetString(ctx.GetString(Resource.String.app_language_pref_key), null);

        /// <summary>The app's own bare language code in force, or null for the system's language.</summary>
        private static string CurrentCode(Context ctx) => LanguageEntry.PrefCodeToLanguage(StoredPref(ctx));

        /// <summary>The name of the current language in its own language, or "System default".</summary>
        public static string CurrentLabel(Context ctx)
        {
            string code = CurrentCode(ctx);
            return string.IsNullOrEmpty(code) ? ctx.GetString(Resource.String.sk_lang_system_default) : OwnName(code);
        }

        // ---- names, country, flag -------------------------------------------------------------------

        private static string Capitalize(string s) =>
            string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        private static string OwnName(string code)
        {
            try
            {
                var locale = new Java.Util.Locale(code);
                string name = locale.GetDisplayLanguage(locale);
                return string.IsNullOrEmpty(name) ? code : Capitalize(name);
            }
            catch (Exception)
            {
                return code;
            }
        }

        /// <summary>
        /// The country a bare language code is shown with (upper case), or null when it has none.
        /// Portuguese is Portugal's and English the United States' whatever the likely-subtags say.
        /// </summary>
        private static string LikelyCountry(string code)
        {
            switch (code)
            {
                case "pt": return "PT";
                case "en": return "US";
                case "ja": return "JP";
            }
            if (Build.VERSION.SdkInt < BuildVersionCodes.N)
                return null;
            try
            {
                var likely = Android.Icu.Util.ULocale.AddLikelySubtags(new Android.Icu.Util.ULocale(code));
                string country = likely?.Country;
                // a region that is not a country ("001", "419") has no flag and no country line
                return !string.IsNullOrEmpty(country) && country.Length == 2 ? country.ToUpperInvariant() : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string CountryName(string code, string country)
        {
            if (string.IsNullOrEmpty(country))
                return null;
            try
            {
                string name = new Java.Util.Locale(code, country).GetDisplayCountry(new Java.Util.Locale(code));
                return string.IsNullOrEmpty(name) ? null : name;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The bundled flag of a country; the globe when there is no file for it.</summary>
        private static int Flag(string country)
        {
            switch (country)
            {
                case "CN": return Resource.Drawable.sk_flag_cn;
                case "CZ": return Resource.Drawable.sk_flag_cz;
                case "DE": return Resource.Drawable.sk_flag_de;
                case "DK": return Resource.Drawable.sk_flag_dk;
                case "ES": return Resource.Drawable.sk_flag_es;
                case "FR": return Resource.Drawable.sk_flag_fr;
                case "GR": return Resource.Drawable.sk_flag_gr;
                case "IT": return Resource.Drawable.sk_flag_it;
                case "JP": return Resource.Drawable.sk_flag_jp;
                case "NL": return Resource.Drawable.sk_flag_nl;
                case "PL": return Resource.Drawable.sk_flag_pl;
                case "PT": return Resource.Drawable.sk_flag_pt;
                case "RU": return Resource.Drawable.sk_flag_ru;
                case "SI": return Resource.Drawable.sk_flag_si;
                case "SK": return Resource.Drawable.sk_flag_sk;
                case "TR": return Resource.Drawable.sk_flag_tr;
                case "US": return Resource.Drawable.sk_flag_us;
                case "VN": return Resource.Drawable.sk_flag_vn;
                default: return Resource.Drawable.sk_flag_globe;
            }
        }

        /// <summary>One pill or row of the picker.</summary>
        private sealed class Item
        {
            public string PrefCode;  // what is stored
            public string Code;      // the app's bare code; null for the system's language
            public string Name;
            public string Country;   // the line under the name; null for none
            public string Tag;       // "cs-CZ"; null for none
            public int FlagRes;
        }

        private static Item ItemOf(string code)
        {
            string country = LikelyCountry(code);
            return new Item
            {
                PrefCode = code,
                Code = code,
                Name = OwnName(code),
                Country = CountryName(code, country),
                Tag = country == null ? code : code + "-" + country,
                FlagRes = Flag(country)
            };
        }

        // ---- the dialog -----------------------------------------------------------------------------

        /// <summary>
        /// Shows the picker. A choice is stored, handed to LocaleManager, the dialog closes and
        /// onChanged is called — the caller recreates itself to show the new language.
        /// </summary>
        public static void ShowPicker(Activity activity, Action onChanged)
        {
            if (activity == null)
                return;

            var builder = new Google.Android.Material.Dialog.MaterialAlertDialogBuilder(activity);
            Context ctx = builder.Context;
            string current = CurrentCode(activity);

            AndroidX.AppCompat.App.AlertDialog dialog = null;
            Action<Item> choose = item =>
            {
                dialog?.Dismiss();
                if (item.Code == current)
                    return;
                AndroidX.Preference.PreferenceManager.GetDefaultSharedPreferences(activity)
                    .Edit().PutString(activity.GetString(Resource.String.app_language_pref_key), item.PrefCode).Apply();
                LocaleManager.Language = LanguageEntry.PrefCodeToLanguage(item.PrefCode);
                onChanged?.Invoke();
            };

            var content = new LinearLayout(ctx) { Orientation = Android.Widget.Orientation.Vertical };
            content.SetPadding(SkPills.Px(ctx, 20), SkPills.Px(ctx, 12), SkPills.Px(ctx, 20), SkPills.Px(ctx, 4));

            // the pinned pair, outside the scrolling box
            foreach (string code in Pinned)
            {
                Item item = ItemOf(code);
                View pill = Row(ctx, item, code == current, true, false);
                pill.Click += (s, e) => choose(item);
                var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                lp.BottomMargin = SkPills.Px(ctx, 8);
                content.AddView(pill, lp);
            }

            // every other language, in one framed box that scrolls by itself
            var items = new List<Item>
            {
                new Item
                {
                    PrefCode = SystemPrefCode,
                    Code = null,
                    Name = ctx.GetString(Resource.String.sk_lang_system_default),
                    FlagRes = Resource.Drawable.sk_flag_globe
                }
            };
            items.AddRange(Listed.Where(c => !Pinned.Contains(c)).Select(ItemOf)
                .OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase));
            // a language chosen earlier that is no longer listed stays in force, and is shown
            if (current != null && !Listed.Contains(current))
                items.Add(ItemOf(current));

            var rows = new LinearLayout(ctx) { Orientation = Android.Widget.Orientation.Vertical };
            View currentRow = null;
            for (int i = 0; i < items.Count; i++)
            {
                Item item = items[i];
                bool isCurrent = item.Code == current;
                bool nextIsCurrent = i + 1 < items.Count && items[i + 1].Code == current;

                View row = Row(ctx, item, isCurrent, isCurrent, isCurrent);
                row.Click += (s, e) => choose(item);
                var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                if (isCurrent)
                {
                    lp.SetMargins(SkPills.Px(ctx, 6), SkPills.Px(ctx, 4), SkPills.Px(ctx, 6), SkPills.Px(ctx, 4));
                    currentRow = row;
                }
                rows.AddView(row, lp);

                // a hairline between rows, inset to the box; none above or below the current row
                if (i + 1 < items.Count && !isCurrent && !nextIsCurrent)
                {
                    var hairline = new View(ctx);
                    hairline.SetBackgroundColor(Kp2aTheme.C(ctx, ThemeSlot.ListDivider));
                    var hlp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 1);
                    hlp.LeftMargin = SkPills.Px(ctx, 14);
                    hlp.RightMargin = SkPills.Px(ctx, 14);
                    rows.AddView(hairline, hlp);
                }
            }

            var scroll = new ScrollView(ctx);
            scroll.Background = SkPills.Panel(ctx, Kp2aTheme.C(ctx, ThemeSlot.DialogGround),
                Kp2aTheme.C(ctx, ThemeSlot.DialogFrame), 16, SkPills.RegularStrokeDp);
            scroll.ClipToOutline = true;
            int edge = SkPills.Px(ctx, 2);
            scroll.SetPadding(edge, edge, edge, edge);
            scroll.AddView(rows, new FrameLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
            // weight: the box takes what the pinned pair and the buttons leave, so the dialog fits
            content.AddView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f));

            builder.SetCustomTitle(Title(ctx));
            builder.SetView(content);
            builder.SetNegativeButton(Android.Resource.String.Cancel,
                (EventHandler<DialogClickEventArgs>)((s, e) => { }));
            dialog = builder.Create();
            dialog.Show();
            Kp2aTheme.ApplyAlertDialog(dialog);

            if (currentRow != null)
            {
                View target = currentRow;
                scroll.Post(() =>
                {
                    int y = target.Top - (scroll.Height - target.Height) / 2;
                    scroll.ScrollTo(0, Math.Max(0, y));
                });
            }
        }

        /// <summary>The title: a globe, then "App language".</summary>
        private static View Title(Context ctx)
        {
            var bar = new LinearLayout(ctx) { Orientation = Android.Widget.Orientation.Horizontal };
            bar.SetGravity(GravityFlags.CenterVertical);
            bar.SetPadding(SkPills.Px(ctx, 24), SkPills.Px(ctx, 20), SkPills.Px(ctx, 24), SkPills.Px(ctx, 4));

            var globe = new ImageView(ctx);
            globe.SetImageResource(Resource.Drawable.sk_flag_globe);
            globe.SetScaleType(ImageView.ScaleType.FitCenter);
            bar.AddView(globe, new LinearLayout.LayoutParams(SkPills.Px(ctx, 26), SkPills.Px(ctx, 26)));

            var title = new TextView(ctx) { Text = ctx.GetString(Resource.String.theme_app_language) };
            title.SetTextColor(Kp2aTheme.C(ctx, ThemeSlot.DialogTitle));
            Kp2aTheme.ApplyFont(title, ThemeColors.AppFontKey, ctx);
            title.SetTextSize(Android.Util.ComplexUnitType.Sp, 20);
            var lp = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            lp.LeftMargin = SkPills.Px(ctx, 12);
            bar.AddView(title, lp);
            return bar;
        }

        /// <summary>
        /// A pill or a row: selection mark, flag, the name with its country beneath, the tag at the
        /// right. In a pill the frame is thick and the name bold when it is the current language.
        /// inset: the pill sits inside the box, 6 dp in from the plain rows.
        /// </summary>
        private static View Row(Context ctx, Item item, bool current, bool pill, bool inset)
        {
            Color frame = Kp2aTheme.C(ctx, ThemeSlot.DialogButtonFrame);
            Color ground = Kp2aTheme.C(ctx, ThemeSlot.DialogGround);

            var row = new LinearLayout(ctx) { Orientation = Android.Widget.Orientation.Horizontal };
            row.SetGravity(GravityFlags.CenterVertical);
            row.SetMinimumHeight(SkPills.Px(ctx, 52));
            // a pill inside the box is inset by 6 dp: its content stays in line with the plain rows
            int side = SkPills.Px(ctx, inset ? 8 : 14);
            row.SetPadding(side, SkPills.Px(ctx, 7), side, SkPills.Px(ctx, 7));
            row.Clickable = true;
            row.Focusable = true;
            row.Background = pill
                ? SkPills.Pill(ctx, frame, ground, current)
                : new RippleDrawable(ColorStateList.ValueOf(Kp2aTheme.Faded(frame, SkPills.RipplePercent)),
                    null, new ColorDrawable(Color.White));

            var mark = new View(ctx) { Background = Mark(ctx, current) };
            row.AddView(mark, new LinearLayout.LayoutParams(SkPills.Px(ctx, 20), SkPills.Px(ctx, 20)));

            var flag = new ImageView(ctx);
            flag.SetImageResource(item.FlagRes);
            flag.SetScaleType(ImageView.ScaleType.FitCenter);
            var flagParams = new LinearLayout.LayoutParams(SkPills.Px(ctx, 28), SkPills.Px(ctx, 26));
            flagParams.LeftMargin = SkPills.Px(ctx, 12);
            row.AddView(flag, flagParams);

            var texts = new LinearLayout(ctx) { Orientation = Android.Widget.Orientation.Vertical };
            var name = new TextView(ctx) { Text = item.Name };
            name.SetTextColor(Kp2aTheme.C(ctx, ThemeSlot.DialogText));
            name.SetTextSize(Android.Util.ComplexUnitType.Sp, 16);
            Kp2aTheme.ApplyFont(name, ThemeColors.AppFontKey, ctx);
            if (current)
                name.SetTypeface(name.Typeface, TypefaceStyle.Bold);
            texts.AddView(name);
            if (!string.IsNullOrEmpty(item.Country))
            {
                var country = new TextView(ctx) { Text = item.Country };
                country.SetTextColor(Kp2aTheme.C(ctx, ThemeSlot.TextSecondary));
                Kp2aTheme.ApplyFont(country, ThemeColors.AppFontKey, ctx);
                country.SetTextSize(Android.Util.ComplexUnitType.Sp, 12);
                texts.AddView(country);
            }
            var textParams = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            textParams.LeftMargin = SkPills.Px(ctx, 12);
            row.AddView(texts, textParams);

            if (!string.IsNullOrEmpty(item.Tag))
            {
                var tag = new TextView(ctx) { Text = item.Tag };
                tag.SetTextColor(Kp2aTheme.C(ctx, ThemeSlot.TextSecondary));
                tag.SetTypeface(Typeface.Monospace, TypefaceStyle.Normal);
                tag.SetTextSize(Android.Util.ComplexUnitType.Sp, 12);
                tag.Gravity = GravityFlags.End | GravityFlags.CenterVertical;
                tag.SetMinWidth(SkPills.Px(ctx, 48));
                var tagParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
                tagParams.LeftMargin = SkPills.Px(ctx, 8);
                tagParams.RightMargin = SkPills.Px(ctx, 4);
                row.AddView(tag, tagParams);
            }
            return row;
        }

        /// <summary>The selection mark: a ring, with a dot inside it for the current language.</summary>
        private static Drawable Mark(Context ctx, bool on)
        {
            Color color = Kp2aTheme.C(ctx, on ? ThemeSlot.RadioOn : ThemeSlot.RadioOff);
            var ring = new GradientDrawable();
            ring.SetShape(ShapeType.Oval);
            ring.SetColor(Color.Transparent);
            ring.SetStroke(SkPills.Px(ctx, 2), color);
            if (!on)
                return ring;
            var dot = new GradientDrawable();
            dot.SetShape(ShapeType.Oval);
            dot.SetColor(color);
            var layers = new LayerDrawable(new Drawable[] { ring, dot });
            int inset = SkPills.Px(ctx, 5);
            layers.SetLayerInset(1, inset, inset, inset, inset);
            return layers;
        }
    }
}
