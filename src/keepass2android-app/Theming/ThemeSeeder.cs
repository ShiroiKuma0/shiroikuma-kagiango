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
    /// The palette used to be SEEDED: every slot got its black or yellow written into the preferences
    /// on first run. From build 1.16-r1+001 the defaults live in the role table (ThemeColors) and
    /// nothing is stored until 白い熊 sets a colour — so a default that names another role follows it.
    /// What is left here is the one-time step that takes the old seeded values out again: a stored
    /// colour that equals what the seeder wrote is removed, a colour 白い熊 chose is kept.
    /// </summary>
    public static class ThemeSeeder
    {
        private const string SeededKey = "shiroikuma_palette_seeded";
        private const string VersionKey = "shiroikuma_palette_version";

        // 3 = the seeded values have been taken out.
        private const int PaletteVersion = 3;

        private static readonly ThemeSlot[] SeededBlack =
        {
            ThemeSlot.PageBackground, ThemeSlot.UnlockBackground, ThemeSlot.ListBackground,
            ThemeSlot.TitlebarBackground, ThemeSlot.FabBackground, ThemeSlot.IconSecondary,
            ThemeSlot.SettingsBackground, ThemeSlot.EntryViewBackground
        };

        private static readonly ThemeSlot[] SeededYellow =
        {
            ThemeSlot.PageText, ThemeSlot.Accent, ThemeSlot.ToolbarTitle, ThemeSlot.TitlebarText,
            ThemeSlot.TitlebarIcon, ThemeSlot.IconMain, ThemeSlot.FabBorder, ThemeSlot.FabIcon,
            ThemeSlot.UnlockLabel, ThemeSlot.UnlockPasswordText, ThemeSlot.UnlockButtonText,
            ThemeSlot.UnlockFilename, ThemeSlot.EntryTitle, ThemeSlot.EntryUsername,
            ThemeSlot.EntryGroupPath, ThemeSlot.GroupTitle, ThemeSlot.GroupSubtitle,
            ThemeSlot.SettingsTitle, ThemeSlot.SettingsSubtitle, ThemeSlot.SettingsCategory,
            ThemeSlot.EntryFieldLabel, ThemeSlot.EntryFieldValue
        };

        public static void SeedSignaturePaletteIfFirstRun(Context ctx)
        {
            try
            {
                var prefs = PreferenceManager.GetDefaultSharedPreferences(ctx);
                if (prefs.GetInt(VersionKey, 0) >= PaletteVersion)
                    return;
                if (prefs.GetBoolean(SeededKey, false))
                {
                    foreach (var slot in SeededBlack)
                        Unseed(ctx, slot, ThemeColors.Black);
                    foreach (var slot in SeededYellow)
                        Unseed(ctx, slot, ThemeColors.Yellow);
                    Unseed(ctx, ThemeSlot.PageNote, ThemeColors.DimGold);
                }
                prefs.Edit()
                    .PutBoolean(SeededKey, true)
                    .PutInt(VersionKey, PaletteVersion)
                    .Apply();
            }
            catch (System.Exception e)
            {
                Kp2aLog.Log("Theme: palette migration failed: " + e);
            }
        }

        private static void Unseed(Context ctx, ThemeSlot slot, int seeded)
        {
            string key = ThemeColors.KeyOf(slot);
            if (ThemeConfig.GetColor(ctx, key) == seeded)
                ThemeConfig.ClearColor(ctx, key);
        }
    }
}
