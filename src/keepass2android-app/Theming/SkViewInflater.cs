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
using Android.Content;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.Widget;
using Google.Android.Material.Button;

namespace keepass2android.Theming
{
    /// <summary>
    /// The theme's viewInflaterClass (named in ThemeOverlay.Sk): the one place every inflated
    /// widget of the app passes through — upstream's layouts, the fork's, and the button bar of
    /// every dialog. Each button becomes a pill, each switch the outlined switch, and each check
    /// box either that switch (a setting) or a selection mark (an entry of a list), from its roles.
    /// Screens nobody remembered are covered too, and upstream's layouts stay untouched.
    /// </summary>
    [Register("shiroikuma/kagiango/theming/SkViewInflater")]
    public class SkViewInflater : Google.Android.Material.Theme.MaterialComponentsViewInflater
    {
        public SkViewInflater()
        {
        }

        protected SkViewInflater(IntPtr javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        protected override AppCompatButton CreateButton(Context context, IAttributeSet attrs)
        {
            AppCompatButton button = base.CreateButton(context, attrs);
            SkPills.StyleWhenAttached(button);
            return button;
        }

        protected override AppCompatCheckBox CreateCheckBox(Context context, IAttributeSet attrs)
        {
            AppCompatCheckBox box = base.CreateCheckBox(context, attrs);
            WhenAttached(box, () =>
            {
                if (SkSwitches.IsSelectionMark(box.Id))
                    SkSwitches.AsCheckMark(box);
                else
                    SkSwitches.AsSwitch(box);
            });
            return box;
        }

        protected override AppCompatRadioButton CreateRadioButton(Context context, IAttributeSet attrs)
        {
            AppCompatRadioButton radio = base.CreateRadioButton(context, attrs);
            SkSwitches.AsRadioMark(radio);
            return radio;
        }

        // The id is known as soon as a view is built, so the few views whose layout pins a literal
        // colour are repainted right here, with no listener hung on every text view of the app.
        protected override AppCompatTextView CreateTextView(Context context, IAttributeSet attrs)
        {
            AppCompatTextView text = base.CreateTextView(context, attrs);
            try
            {
                Kp2aTheme.FixLiteralText(text);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: inflater text failed: " + e);
            }
            return text;
        }

        protected override AppCompatImageView CreateImageView(Context context, IAttributeSet attrs)
        {
            AppCompatImageView image = base.CreateImageView(context, attrs);
            try
            {
                Kp2aTheme.FixLiteralImage(image);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: inflater image failed: " + e);
            }
            return image;
        }

        protected override View CreateView(Context context, string name, IAttributeSet attrs)
        {
            try
            {
                switch (name)
                {
                    case "View":
                        var plain = new View(context, attrs);
                        if (Kp2aTheme.IsLiteralDivider(plain.Id))
                            plain.SetBackgroundColor(Kp2aTheme.C(context, ThemeSlot.Divider));
                        return plain;
                    case "com.google.android.material.button.MaterialButton":
                        var button = new MaterialButton(context, attrs);
                        SkPills.StyleWhenAttached(button);
                        return button;
                    case "androidx.appcompat.widget.SwitchCompat":
                        var compat = new SwitchCompat(context, attrs);
                        SkSwitches.OnSwitch(compat);
                        return compat;
                    case "com.google.android.material.materialswitch.MaterialSwitch":
                        var material = new Google.Android.Material.MaterialSwitch.MaterialSwitch(context, attrs);
                        SkSwitches.OnSwitch(material);
                        return material;
                    case "Switch":
                        var platform = new Switch(context, attrs);
                        SkSwitches.OnSwitch(platform);
                        return platform;
                    case "com.google.android.material.floatingactionbutton.FloatingActionButton":
                        var fab = new Google.Android.Material.FloatingActionButton.FloatingActionButton(context, attrs);
                        WhenAttached(fab, () => Kp2aTheme.ApplyFab(fab));
                        return fab;
                    case "com.google.android.material.floatingactionbutton.ExtendedFloatingActionButton":
                        var efab = new Google.Android.Material.FloatingActionButton.ExtendedFloatingActionButton(context, attrs);
                        WhenAttached(efab, () => Kp2aTheme.ApplyFab(efab));
                        return efab;
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: inflater failed for " + name + ": " + e);
            }
            return base.CreateView(context, name, attrs);
        }

        private static void WhenAttached(View view, Action style)
        {
            bool done = false;
            void Run()
            {
                if (done)
                    return;
                done = true;
                try
                {
                    style();
                }
                catch (Exception e)
                {
                    Kp2aLog.Log("Theme: inflater styling failed: " + e);
                }
            }
            if (view.IsAttachedToWindow)
                Run();
            else
                view.ViewAttachedToWindow += (s, e) => Run();
        }
    }
}
