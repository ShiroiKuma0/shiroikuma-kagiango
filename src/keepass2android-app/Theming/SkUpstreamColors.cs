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

namespace keepass2android.Theming
{
    /// <summary>
    /// Upstream's own colour names (values/colors_kp2a.xml), each fed from the role that paints the
    /// same thing. Upstream's layouts, drawables and code name some of them directly
    /// (@color/md_theme_primary, Resource.Color.md_theme_secondary …) instead of going through a
    /// colour attribute, so the role overlay (values/sk_theme.xml) never reaches those uses; the
    /// run-time loader of <see cref="SkPalette"/> does, and this table tells it which role each
    /// name takes. The roles are the ones the overlay gives the attribute of the same name.
    ///
    /// Every one of these names has a copy in values-night/colors.xml. While the app runs in night
    /// mode that copy is the better match for the configuration and beats the loader's value; the
    /// table reaches these names only while the app runs in day mode.
    /// </summary>
    public static class SkUpstreamColors
    {
        private static readonly (int ResId, ThemeSlot Slot)[] Table =
        {
            (Resource.Color.md_theme_primary, ThemeSlot.Accent),
            (Resource.Color.md_theme_onPrimary, ThemeSlot.OnAccent),
            (Resource.Color.md_theme_primaryContainer, ThemeSlot.Container),
            (Resource.Color.md_theme_onPrimaryContainer, ThemeSlot.Text),
            (Resource.Color.md_theme_secondary, ThemeSlot.Accent),
            (Resource.Color.md_theme_onSecondary, ThemeSlot.OnAccent),
            (Resource.Color.md_theme_secondaryContainer, ThemeSlot.Container),
            (Resource.Color.md_theme_onSecondaryContainer, ThemeSlot.Text),
            (Resource.Color.md_theme_tertiary, ThemeSlot.Accent),
            (Resource.Color.md_theme_onTertiary, ThemeSlot.OnAccent),
            (Resource.Color.md_theme_tertiaryContainer, ThemeSlot.Container),
            (Resource.Color.md_theme_onTertiaryContainer, ThemeSlot.Text),
            (Resource.Color.md_theme_error, ThemeSlot.Delete),
            (Resource.Color.md_theme_onError, ThemeSlot.OnAccent),
            (Resource.Color.md_theme_errorContainer, ThemeSlot.Container),
            (Resource.Color.md_theme_onErrorContainer, ThemeSlot.Delete),
            (Resource.Color.md_theme_background, ThemeSlot.Background),
            (Resource.Color.md_theme_onBackground, ThemeSlot.Text),
            (Resource.Color.md_theme_surface, ThemeSlot.Background),
            (Resource.Color.md_theme_onSurface, ThemeSlot.Text),
            (Resource.Color.md_theme_surfaceVariant, ThemeSlot.FieldGround),
            (Resource.Color.md_theme_onSurfaceVariant, ThemeSlot.TextSecondary),
            (Resource.Color.md_theme_outline, ThemeSlot.FieldFrame),
            (Resource.Color.md_theme_outlineVariant, ThemeSlot.Divider),
            (Resource.Color.md_theme_inverseSurface, ThemeSlot.ToastGround),
            (Resource.Color.md_theme_inverseOnSurface, ThemeSlot.ToastText),
            (Resource.Color.md_theme_inversePrimary, ThemeSlot.Accent),
            (Resource.Color.md_theme_primaryFixed, ThemeSlot.Container),
            (Resource.Color.md_theme_onPrimaryFixed, ThemeSlot.Text),
            (Resource.Color.md_theme_primaryFixedDim, ThemeSlot.Container),
            (Resource.Color.md_theme_onPrimaryFixedVariant, ThemeSlot.Text),
            (Resource.Color.md_theme_secondaryFixed, ThemeSlot.Container),
            (Resource.Color.md_theme_onSecondaryFixed, ThemeSlot.Text),
            (Resource.Color.md_theme_secondaryFixedDim, ThemeSlot.Container),
            (Resource.Color.md_theme_onSecondaryFixedVariant, ThemeSlot.Text),
            (Resource.Color.md_theme_tertiaryFixed, ThemeSlot.Container),
            (Resource.Color.md_theme_onTertiaryFixed, ThemeSlot.Text),
            (Resource.Color.md_theme_tertiaryFixedDim, ThemeSlot.Container),
            (Resource.Color.md_theme_onTertiaryFixedVariant, ThemeSlot.Text),
            (Resource.Color.md_theme_surfaceDim, ThemeSlot.Background),
            (Resource.Color.md_theme_surfaceBright, ThemeSlot.Background),
            (Resource.Color.md_theme_surfaceContainerLowest, ThemeSlot.Background),
            (Resource.Color.md_theme_surfaceContainerLow, ThemeSlot.Background),
            (Resource.Color.md_theme_surfaceContainer, ThemeSlot.MenuGround),
            (Resource.Color.md_theme_surfaceContainerHigh, ThemeSlot.DialogGround),
            (Resource.Color.md_theme_surfaceContainerHighest, ThemeSlot.FieldGround),
        };

        /// <summary>Adds colour resource id → ARGB for every upstream name to the loader's map.</summary>
        public static void AddTo(Context context, Java.Util.HashMap map)
        {
            if (context == null || map == null)
                return;
            foreach ((int resId, ThemeSlot slot) in Table)
            {
                map.Put(Java.Lang.Integer.ValueOf(resId),
                    Java.Lang.Integer.ValueOf(ThemeConfig.Resolve(context, slot)));
            }
        }
    }
}
