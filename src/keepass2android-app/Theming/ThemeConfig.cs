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

using Android.Content;
using AndroidX.Preference;

namespace keepass2android.Theming
{
    /// <summary>
    /// Reads/writes the 白い熊 鍵暗号 UI overrides in the app's default SharedPreferences
    /// (the same store used by the rest of the settings — AndroidX and the legacy
    /// PreferenceManager share the "&lt;package&gt;_preferences" file).
    /// </summary>
    public static class ThemeConfig
    {
        private static ISharedPreferences Prefs(Context ctx) =>
            PreferenceManager.GetDefaultSharedPreferences(ctx);

        // --- colours (per-role ARGB int; nothing stored = the role's default) ----------------------
        /// <summary>What is stored for a role, or ThemeUnset.</summary>
        public static int GetColor(Context ctx, string key) =>
            Prefs(ctx).GetInt("theme_color_" + key, ThemeColors.ThemeUnset);

        public static bool HasColor(Context ctx, string key) =>
            GetColor(ctx, key) != ThemeColors.ThemeUnset;

        public static void SetColor(Context ctx, string key, int argb)
        {
            Prefs(ctx).Edit().PutInt("theme_color_" + key, argb).Apply();
            SkPalette.Changed();
        }

        public static void ClearColor(Context ctx, string key)
        {
            Prefs(ctx).Edit().Remove("theme_color_" + key).Apply();
            SkPalette.Changed();
        }

        /// <summary>Back to the defaults: every stored colour goes.</summary>
        public static void ClearAllColors(Context ctx)
        {
            var edit = Prefs(ctx).Edit();
            foreach (var info in ThemeColors.All)
                if (info.HasColor)
                    edit.Remove("theme_color_" + info.Key);
            edit.Apply();
            SkPalette.Changed();
        }

        /// <summary>A role's colour: what is stored for it, else its default from the role table.</summary>
        public static int Resolve(Context ctx, ThemeSlot slot) => Resolve(ctx, slot, 0);

        private static int Resolve(Context ctx, ThemeSlot slot, int depth)
        {
            ColorSlotInfo info = ThemeColors.Get(slot);
            int stored = GetColor(ctx, info.Key);
            if (stored != ThemeColors.ThemeUnset)
                return stored;
            return Default(ctx, info, depth);
        }

        /// <summary>The colour a role has while nothing is stored for it.</summary>
        public static int DefaultOf(Context ctx, ThemeSlot slot) => Default(ctx, ThemeColors.Get(slot), 0);

        private static int Default(Context ctx, ColorSlotInfo info, int depth)
        {
            if (depth > 8)
                return ThemeColors.Yellow;   // a cycle in the table; never expected
            switch (info.DefaultKind)
            {
                case RoleDefaultKind.Literal:
                    return info.Literal;
                case RoleDefaultKind.Ref:
                    return Resolve(ctx, info.RefA, depth + 1);
                case RoleDefaultKind.Mix:
                    return ThemeColors.MixArgb(Resolve(ctx, info.RefA, depth + 1), Resolve(ctx, info.RefB, depth + 1), info.MixPercent);
                default:
                    return ThemeColors.Yellow;
            }
        }

        // --- per-slot fonts ------------------------------------------------------------------------
        // family: "" = system/global default, "@monospace" = monospace, else an imported file name.
        public static string GetFontFamily(Context ctx, string key) =>
            Prefs(ctx).GetString("font_family_" + key, "");

        public static void SetFontFamily(Context ctx, string key, string value) =>
            Prefs(ctx).Edit().PutString("font_family_" + key, value ?? "").Apply();

        // weight: 0 = default, else 100..900.
        public static int GetFontWeight(Context ctx, string key) =>
            Prefs(ctx).GetInt("font_weight_" + key, 0);

        public static void SetFontWeight(Context ctx, string key, int value) =>
            Prefs(ctx).Edit().PutInt("font_weight_" + key, value).Apply();

        // size in sp: 0 = default.
        public static int GetFontSizeSp(Context ctx, string key) =>
            Prefs(ctx).GetInt("font_size_" + key, 0);

        public static void SetFontSizeSp(Context ctx, string key, int value) =>
            Prefs(ctx).Edit().PutInt("font_size_" + key, value).Apply();

        // --- the UI page's own arrangement (travels in the export with the colours) ----------------
        public const string SectionOrderKey = "theme_ui_section_order";
        public const string SectionsOpenKey = "theme_ui_sections_open";

        public static string GetString(Context ctx, string key) => Prefs(ctx).GetString(key, "");

        public static void SetString(Context ctx, string key, string value) =>
            Prefs(ctx).Edit().PutString(key, value ?? "").Apply();
    }
}
