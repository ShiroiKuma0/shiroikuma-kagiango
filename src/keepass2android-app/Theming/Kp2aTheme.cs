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
    /// <summary>What one row of an action list shows: its icon (0 = the one of the role), what it does, and whether it opens something.</summary>
    public struct ListRow
    {
        public IconRole Role;
        public int Icon;
        public bool Opens;

        public ListRow(IconRole role, int icon = 0, bool opens = false)
        {
            Role = role;
            Icon = icon;
            Opens = opens;
        }
    }

    /// <summary>
    /// Applies the 白い熊 鍵暗号 UI overrides to live views: a global app font + window background
    /// from the base activity, and targeted per-slot colour/font at specific render sites.
    /// All entry points are defensive — a theming fault must never break navigation.
    /// </summary>
    public static class Kp2aTheme
    {
        /// <summary>
        /// A role's colour. Always true: a role with nothing stored has its default from the role
        /// table (the name is kept from the time a slot could be unset).
        /// </summary>
        public static bool TryColor(Context ctx, ThemeSlot slot, out Color color)
        {
            color = new Color(ThemeConfig.Resolve(ctx, slot));
            return true;
        }

        /// <summary>A role's colour.</summary>
        public static Color C(Context ctx, ThemeSlot slot) => new Color(ThemeConfig.Resolve(ctx, slot));

        /// <summary>A colour with its alpha scaled (the 38 % of a disabled item, the 30 % of a ripple).</summary>
        public static Color Faded(Color c, int percent) =>
            new Color(c.R, c.G, c.B, (byte)(c.A * percent / 100));

        /// <summary>Cheap check used to short-circuit the global pass.</summary>
        public static bool IsGlobalActive(Context ctx) =>
            !string.IsNullOrEmpty(ThemeConfig.GetFontFamily(ctx, ThemeColors.AppFontKey));

        /// <summary>
        /// Called from the base activity's OnContentChanged. Applies the global app font to every
        /// TextView in the content view. Deliberately does NOT touch background/text colours app-wide:
        /// colours are applied per-screen only where we also control the text colour, so screens we
        /// don't theme stay readable. No-op unless a global font is set.
        /// </summary>
        public static void ApplyGlobal(Activity activity)
        {
            try
            {
                Context ctx = activity;
                string appFont = ThemeConfig.GetFontFamily(ctx, ThemeColors.AppFontKey);
                int appWeight = ThemeConfig.GetFontWeight(ctx, ThemeColors.AppFontKey);
                if (string.IsNullOrEmpty(appFont))
                    return;

                View root = activity.Window?.DecorView?.FindViewById(Android.Resource.Id.Content);
                if (root == null)
                    return;

                Android.Graphics.Typeface tf = FontManager.FontTypeface(ctx, appFont, appWeight);
                ApplyTypefaceRecursive(root, tf);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyGlobal failed: " + e);
            }
        }

        private static void ApplyTypefaceRecursive(View v, Android.Graphics.Typeface tf)
        {
            // the (i) help glyph is drawn with an icon font; a text font would turn it into a box
            if (v is TextView tv && !(v is keepass2android.views.Kp2aShortHelpView))
            {
                TypefaceStyle style = tv.Typeface?.Style ?? TypefaceStyle.Normal;
                tv.SetTypeface(tf, style);
            }
            if (v is ViewGroup vg)
            {
                int n = vg.ChildCount;
                for (int i = 0; i < n; i++)
                    ApplyTypefaceRecursive(vg.GetChildAt(i), tf);
            }
        }

        /// <summary>Targeted: apply a slot's colour (if overridden) and its font to one TextView.</summary>
        public static void ApplyColorAndFont(TextView tv, ThemeSlot slot, Context ctx = null)
        {
            if (tv == null)
                return;
            try
            {
                ctx = ctx ?? tv.Context;
                ColorSlotInfo info = ThemeColors.Get(slot);
                if (info.HasColor && TryColor(ctx, slot, out var c))
                    tv.SetTextColor(c);
                ApplyFont(tv, info.Key, ctx);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyColorAndFont failed: " + e);
            }
        }

        /// <summary>Apply a slot's font (family/weight/size), falling back to the global app font.</summary>
        public static void ApplyFont(TextView tv, string slotKey, Context ctx)
        {
            Android.Graphics.Typeface tf = SlotTypeface(ctx, slotKey);
            if (tf != null)
            {
                TypefaceStyle style = tv.Typeface?.Style ?? TypefaceStyle.Normal;
                tv.SetTypeface(tf, style);
            }
            int sizeSp = ThemeConfig.GetFontSizeSp(ctx, slotKey);
            if (sizeSp > 0)
                tv.SetTextSize(Android.Util.ComplexUnitType.Sp, sizeSp);
        }

        /// <summary>
        /// A slot's typeface (family/weight), inheriting the global app font when the slot has none of
        /// its own; null when neither is set. For text that is not a TextView (a collapsing title).
        /// </summary>
        public static Android.Graphics.Typeface SlotTypeface(Context ctx, string slotKey)
        {
            string family = ThemeConfig.GetFontFamily(ctx, slotKey);
            int weight = ThemeConfig.GetFontWeight(ctx, slotKey);

            if (string.IsNullOrEmpty(family))
            {
                family = ThemeConfig.GetFontFamily(ctx, ThemeColors.AppFontKey);
                if (weight == 0)
                    weight = ThemeConfig.GetFontWeight(ctx, ThemeColors.AppFontKey);
            }

            if (string.IsNullOrEmpty(family) && weight <= 0)
                return null;
            return FontManager.FontTypeface(ctx, family, weight);
        }

        public static void ApplyBackground(View v, ThemeSlot slot)
        {
            if (v == null)
                return;
            try
            {
                if (TryColor(v.Context, slot, out var c))
                    v.SetBackgroundColor(c);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyBackground failed: " + e);
            }
        }

        /// <summary>Accent override, or the supplied fallback when unset.</summary>
        public static Color AccentOr(Context ctx, Color fallback) =>
            TryColor(ctx, ThemeSlot.Accent, out var c) ? c : fallback;

        private static ColorStateList Csl(Color c) => ColorStateList.ValueOf(c);

        private static int Dp(Context ctx, int dp) =>
            (int)(dp * ctx.Resources.DisplayMetrics.Density + 0.5f);

        // ---- list icons (traced: black body, yellow ring, yellow line content) --------------------

        public static void ApplyTracedIcon(ImageView bkg, ImageView foreground)
        {
            try
            {
                if (foreground == null)
                    return;
                Context ctx = foreground.Context;
                bool hasMain = TryColor(ctx, ThemeSlot.IconMain, out var main);
                bool hasSecondary = TryColor(ctx, ThemeSlot.IconSecondary, out var secondary);

                if (bkg != null && (hasMain || hasSecondary))
                {
                    int size = Dp(ctx, 40);
                    var d = new GradientDrawable();
                    d.SetShape(ShapeType.Oval);
                    d.SetSize(size, size);
                    d.SetColor(hasSecondary ? secondary : Color.Transparent);
                    if (hasMain)
                        d.SetStroke(Dp(ctx, 2), main);
                    bkg.SetImageDrawable(d);
                }

                if (hasMain)
                    foreground.SetColorFilter(main);
                else
                    foreground.ClearColorFilter();
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyTracedIcon failed: " + e);
            }
        }

        // ---- floating action buttons --------------------------------------------------------------

        public static void ApplyFab(View fab)
        {
            if (fab == null)
                return;
            try
            {
                Context ctx = fab.Context;
                bool hasBg = TryColor(ctx, ThemeSlot.FabBackground, out var bg);
                bool hasIcon = TryColor(ctx, ThemeSlot.FabIcon, out var icon);
                bool hasBorder = TryColor(ctx, ThemeSlot.FabBorder, out var border);

                if (fab is Google.Android.Material.FloatingActionButton.ExtendedFloatingActionButton efab)
                {
                    if (hasBg) efab.BackgroundTintList = Csl(bg);
                    if (hasIcon) { efab.IconTint = Csl(icon); efab.SetTextColor(icon); }
                    if (hasBorder) { efab.StrokeColor = Csl(border); efab.StrokeWidth = Dp(ctx, 2); }
                }
                else if (fab is Google.Android.Material.FloatingActionButton.FloatingActionButton f)
                {
                    if (hasBg) f.BackgroundTintList = Csl(bg);
                    if (hasIcon) f.ImageTintList = Csl(icon);
                    if (hasBorder && Build.VERSION.SdkInt >= BuildVersionCodes.M)
                    {
                        var ring = new GradientDrawable();
                        ring.SetShape(ShapeType.Oval);
                        ring.SetColor(Color.Transparent);
                        ring.SetStroke(Dp(ctx, 2), border);
                        f.Foreground = ring;
                    }
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyFab failed: " + e);
            }
        }

        // ---- unlock screens (the collapsing banner above the password field) ----------------------

        /// <summary>
        /// Paints an unlock screen's collapsing banner in the unlock background: the blue artwork
        /// backdrop becomes a solid colour, the app bar and the scrims shown when the bar folds follow
        /// it, and the banner title takes the toolbar-title colour and font, expanded and collapsed.
        /// </summary>
        public static void ApplyUnlockBanner(Activity activity)
        {
            try
            {
                Context ctx = activity;
                bool hasBg = TryColor(ctx, ThemeSlot.UnlockBackground, out var bg);
                if (hasBg)
                {
                    activity.FindViewById<ImageView>(Resource.Id.backdrop)?.SetImageDrawable(new ColorDrawable(bg));
                    activity.FindViewById<View>(Resource.Id.appbar)?.SetBackgroundColor(bg);
                    // The status bar sits over the banner: the window colour (the theme leaves it at the
                    // Material primary) and the drawer's own status-bar strip both follow the banner.
                    activity.Window?.SetStatusBarColor(bg);
                    activity.FindViewById<AndroidX.DrawerLayout.Widget.DrawerLayout>(Resource.Id.drawer_layout)?.SetStatusBarBackgroundColor(bg);
                }

                var collapsing = activity.FindViewById<Google.Android.Material.AppBar.CollapsingToolbarLayout>(Resource.Id.collapsing_toolbar);
                if (collapsing == null)
                    return;
                if (hasBg)
                {
                    collapsing.SetContentScrimColor(bg);
                    collapsing.SetStatusBarScrimColor(bg);
                }
                if (TryColor(ctx, ThemeSlot.ToolbarTitle, out var title))
                {
                    collapsing.SetCollapsedTitleTextColor(title);
                    collapsing.SetExpandedTitleColor(title);
                }
                Android.Graphics.Typeface tf = SlotTypeface(ctx, ThemeColors.KeyOf(ThemeSlot.ToolbarTitle));
                if (tf != null)
                {
                    collapsing.CollapsedTitleTypeface = tf;
                    collapsing.ExpandedTitleTypeface = tf;
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyUnlockBanner failed: " + e);
            }
        }

        /// <summary>
        /// A button on an unlock screen: a filled button takes the unlock background as fill and an
        /// accent border; every button takes the unlock button-text colour and font, and any
        /// compound (drawableLeft) icon is tinted accent. Text buttons keep their transparent fill.
        /// </summary>
        public static void ApplyUnlockButton(Button button)
        {
            if (button == null)
                return;
            try
            {
                // every button is a pill (SkPills): the one upstream drew filled is the main one
                SkPills.Style(button);
                Context ctx = button.Context;
                if (!SkPills.IsDeleteLabel(ctx, button.Text))
                    button.SetTextColor(SkPills.Stateful(C(ctx, ThemeSlot.UnlockButtonText)));
                ApplyFont(button, ThemeColors.KeyOf(ThemeSlot.UnlockButtonText), ctx);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyUnlockButton failed: " + e);
            }
        }

        /// <summary>
        /// Walks an unlock-screen form and puts every element into the unlock slots: labels and
        /// checkbox captions (label), fields with hint/underline/cursor (password text + accent),
        /// buttons, checkbox boxes and icons (accent), spinners (themed rows and popup), and the
        /// 1–2 dp hairline rules (accent). Solid-fill images (the banner) are left alone.
        /// </summary>
        public static void ApplyUnlockForm(View root)
        {
            if (root == null)
                return;
            try
            {
                WalkUnlockForm(root, root.Context);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyUnlockForm failed: " + e);
            }
        }

        private static void WalkUnlockForm(View v, Context ctx)
        {
            bool hasAccent = TryColor(ctx, ThemeSlot.Accent, out var accent);
            switch (v)
            {
                case Spinner spinner:
                    ApplySpinner(spinner);
                    break;
                case EditText field:
                    ApplyColorAndFont(field, ThemeSlot.UnlockPasswordText, ctx);
                    if (TryColor(ctx, ThemeSlot.UnlockPasswordText, out var text))
                        field.SetHintTextColor(new Color(text.R, text.G, text.B, (byte)0x99));
                    if (hasAccent)
                    {
                        field.BackgroundTintList = Csl(accent);
                        if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
                            field.TextCursorDrawable?.SetTint(accent.ToArgb());
                    }
                    break;
                case CompoundButton toggle:
                    // drawn by the view inflater (switch or selection mark); only its label is the unlock screen's
                    ApplyColorAndFont(toggle, ThemeSlot.UnlockLabel, ctx);
                    break;
                case Button button:
                    ApplyUnlockButton(button);
                    break;
                case keepass2android.views.Kp2aShortHelpView help:
                    // colour only: its glyph comes from an icon font
                    if (TryColor(ctx, ThemeSlot.UnlockLabel, out var helpColor))
                        help.SetTextColor(helpColor);
                    break;
                case TextView label:
                    ApplyColorAndFont(label, ThemeSlot.UnlockLabel, ctx);
                    break;
                case ImageButton fp when fp.Id == Resource.Id.fingerprintbtn:
                    SetFingerprintIcon(fp, Resource.Drawable.baseline_fingerprint_24);
                    break;
                case ImageView image:
                    if (hasAccent && image.Drawable != null && !(image.Drawable is ColorDrawable))
                        image.SetColorFilter(accent);
                    break;
                case ViewGroup group:
                    for (int i = 0; i < group.ChildCount; i++)
                        WalkUnlockForm(group.GetChildAt(i), ctx);
                    break;
                default:
                    int h = v.LayoutParameters?.Height ?? 0;
                    if (hasAccent && v.Background is ColorDrawable && h > 0 && h <= Dp(ctx, 2))
                        v.SetBackgroundColor(accent);
                    break;
            }
        }

        /// <summary>
        /// The resting fingerprint icon takes the accent; the error/success icons keep their own
        /// red/green so the state still reads.
        /// </summary>
        public static void SetFingerprintIcon(ImageButton btn, int resId)
        {
            if (btn == null)
                return;
            try
            {
                btn.SetImageResource(resId);
                btn.ImageTintList = resId == Resource.Drawable.baseline_fingerprint_24 && TryColor(btn.Context, ThemeSlot.Accent, out var accent)
                    ? Csl(accent)
                    : null;
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: SetFingerprintIcon failed: " + e);
            }
        }

        // ---- spinners -----------------------------------------------------------------------------

        /// <summary>
        /// Themes a spinner: the arrow takes the accent, the popup a black surface with an accent
        /// border, and the adapter is wrapped so the selected row and the dropdown rows render in
        /// the password-text colour/font. Wrapping resets the selection, so call this before the
        /// caller selects an item or attaches ItemSelected; a second call only refreshes the chrome.
        /// </summary>
        public static void ApplySpinner(Spinner spinner)
        {
            if (spinner == null)
                return;
            try
            {
                Context ctx = spinner.Context;
                bool hasAccent = TryColor(ctx, ThemeSlot.Accent, out var accent);
                if (hasAccent)
                    spinner.BackgroundTintList = Csl(accent);
                if (TryColor(ctx, ThemeSlot.UnlockBackground, out var bg))
                {
                    var popup = new GradientDrawable();
                    popup.SetColor(bg);
                    popup.SetCornerRadius(Dp(ctx, 8));
                    if (hasAccent)
                        popup.SetStroke(Dp(ctx, 2), accent);
                    spinner.SetPopupBackgroundDrawable(popup);
                }
                if (spinner.Adapter != null && !(spinner.Adapter is ThemedSpinnerAdapter))
                    spinner.Adapter = new ThemedSpinnerAdapter(spinner.Adapter);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplySpinner failed: " + e);
            }
        }

        private sealed class ThemedSpinnerAdapter : BaseAdapter
        {
            private readonly ISpinnerAdapter _inner;

            public ThemedSpinnerAdapter(ISpinnerAdapter inner)
            {
                _inner = inner;
            }

            public override int Count => _inner.Count;
            public override Java.Lang.Object GetItem(int position) => _inner.GetItem(position);
            public override long GetItemId(int position) => _inner.GetItemId(position);

            public override View GetView(int position, View convertView, ViewGroup parent) =>
                Themed(_inner.GetView(position, convertView, parent));

            public override View GetDropDownView(int position, View convertView, ViewGroup parent) =>
                Themed(_inner.GetDropDownView(position, convertView, parent));

            private static View Themed(View row)
            {
                if (row is TextView tv)
                    ApplyColorAndFont(tv, ThemeSlot.UnlockPasswordText);
                return row;
            }
        }

        // ---- dialogs ------------------------------------------------------------------------------

        /// <summary>
        /// Themes an alert dialog after Show(): black rounded surface with an accent border,
        /// themed title/message text and accent buttons. No-op per element when a slot is unset.
        /// </summary>
        public static void ApplyAlertDialog(Dialog dialog) => ApplyAlertDialog(dialog, false);

        /// <summary>
        /// Themes a dialog after Show(): the dialog ground with its frame, title and text in their
        /// roles, every button a pill (the positive one the main pill; red when the dialog deletes),
        /// fields, marks and progress bars from their roles.
        /// </summary>
        public static void ApplyAlertDialog(Dialog dialog, bool destructive)
        {
            if (dialog == null)
                return;
            try
            {
                Context ctx = dialog.Context;
                Color accent = C(ctx, ThemeSlot.Accent);
                dialog.Window?.SetBackgroundDrawable(
                    SkPills.Panel(ctx, C(ctx, ThemeSlot.DialogGround), C(ctx, ThemeSlot.DialogFrame), 28));
                dialog.Window?.DecorView?.SetTag(Resource.Id.sk_tag_styled, "sk");

                // AppCompat's title id, or the framework's internal one (ProgressDialog and other
                // android.app dialogs).
                var title = dialog.FindViewById<TextView>(Resource.Id.alertTitle);
                if (title == null)
                {
                    int frameworkTitle = ctx.Resources.GetIdentifier("alertTitle", "id", "android");
                    if (frameworkTitle != 0)
                        title = dialog.FindViewById<TextView>(frameworkTitle);
                }
                title?.SetTextColor(C(ctx, ThemeSlot.DialogTitle));
                dialog.FindViewById<TextView>(Android.Resource.Id.Message)?.SetTextColor(C(ctx, ThemeSlot.DialogText));

                foreach (int id in new[] { Android.Resource.Id.Button1, Android.Resource.Id.Button2, Android.Resource.Id.Button3 })
                {
                    var button = dialog.FindViewById<Button>(id);
                    if (button == null)
                        continue;
                    if (destructive && id == Android.Resource.Id.Button1)
                        SkPills.FlagDestructive(button);
                    else
                        SkPills.Style(button);
                }
                ThemeDialogContent(dialog.Window?.DecorView, ctx);
                TintProgressBars(dialog.Window?.DecorView, C(ctx, ThemeSlot.Progress));
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyAlertDialog failed: " + e);
            }
        }

        /// <summary>Shows a dialog and themes it — the one call for every dialog the app builds.</summary>
        public static AndroidX.AppCompat.App.AlertDialog ShowThemed(AndroidX.AppCompat.App.AlertDialog.Builder builder, bool destructive = false)
        {
            var dialog = builder.Create();
            dialog.Show();
            if (dialog.ListView != null && dialog.ListView.ChoiceMode == ChoiceMode.None)
                ApplyListDialog(dialog);
            else
                ApplyAlertDialog(dialog, destructive);
            return dialog;
        }

        /// <summary>
        /// What a dialog holds besides title, message and buttons: single- and multi-choice rows,
        /// plain text and fields, each from its role. Buttons, switches and check boxes were
        /// already drawn by the view inflater.
        /// </summary>
        private static void ThemeDialogContent(View v, Context ctx)
        {
            switch (v)
            {
                case null:
                    return;
                case CheckedTextView choice:
                    choice.SetTextColor(C(ctx, ThemeSlot.ListRowText));
                    choice.CheckMarkTintList = new ColorStateList(
                        new[] { new[] { Android.Resource.Attribute.StateChecked }, new int[0] },
                        new[] { C(ctx, ThemeSlot.CheckOn).ToArgb(), C(ctx, ThemeSlot.CheckOff).ToArgb() });
                    break;
                case EditText field:
                    field.SetTextColor(C(ctx, ThemeSlot.FieldText));
                    field.SetHintTextColor(C(ctx, ThemeSlot.FieldHint));
                    field.SetHighlightColor(C(ctx, ThemeSlot.FieldSelection));
                    if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
                        field.TextCursorDrawable?.SetTint(C(ctx, ThemeSlot.FieldCursor).ToArgb());
                    break;
                case ListView list:
                    list.Divider = new ColorDrawable(Color.Transparent);
                    list.AddOnLayoutChangeListener(new RowsThemer(ctx));
                    for (int i = 0; i < list.ChildCount; i++)
                        ThemeDialogContent(list.GetChildAt(i), ctx);
                    break;
                case ViewGroup group:
                    for (int i = 0; i < group.ChildCount; i++)
                        ThemeDialogContent(group.GetChildAt(i), ctx);
                    break;
            }
        }

        /// <summary>Choice rows recycle: theme the ones on screen after every layout of the list.</summary>
        private sealed class RowsThemer : Java.Lang.Object, View.IOnLayoutChangeListener
        {
            private readonly Context _ctx;
            public RowsThemer(Context ctx) { _ctx = ctx; }
            public void OnLayoutChange(View v, int left, int top, int right, int bottom, int oldLeft, int oldTop, int oldRight, int oldBottom)
            {
                if (v is not ViewGroup group)
                    return;
                for (int i = 0; i < group.ChildCount; i++)
                    if (!(group.GetChildAt(i) is ListView))
                        ThemeDialogContent(group.GetChildAt(i), _ctx);
            }
        }

        /// <summary>
        /// Called for the button bar of ANY dialog as it is attached (SkPills, through the view
        /// inflater), so a dialog nobody themed by hand still gets its ground, frame and contents
        /// from the dialog roles.
        /// </summary>
        public static void FrameDialogOf(View dialogButton)
        {
            try
            {
                View decor = dialogButton?.RootView;
                if (decor == null || decor.GetTag(Resource.Id.sk_tag_styled) != null)
                    return;
                decor.SetTag(Resource.Id.sk_tag_styled, "sk");
                Context ctx = dialogButton.Context;
                decor.Background = SkPills.Panel(ctx, C(ctx, ThemeSlot.DialogGround), C(ctx, ThemeSlot.DialogFrame), 28);
                var title = decor.FindViewById<TextView>(Resource.Id.alertTitle);
                title?.SetTextColor(C(ctx, ThemeSlot.DialogTitle));
                decor.FindViewById<TextView>(Android.Resource.Id.Message)?.SetTextColor(C(ctx, ThemeSlot.DialogText));
                ThemeDialogContent(decor, ctx);
                TintProgressBars(decor, C(ctx, ThemeSlot.Progress));
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: FrameDialogOf failed: " + e);
            }
        }

        /// <summary>The spinner of a progress dialog (and any other progress bar in the tree).</summary>
        private static void TintProgressBars(View v, Color accent)
        {
            if (v is ProgressBar pb)
            {
                pb.IndeterminateTintList = Csl(accent);
                pb.ProgressTintList = Csl(accent);
            }
            else if (v is ViewGroup vg)
            {
                for (int i = 0; i < vg.ChildCount; i++)
                    TintProgressBars(vg.GetChildAt(i), accent);
            }
        }

        /// <summary>
        /// A list dialog (MaterialAlertDialogBuilder.SetAdapter): the alert-dialog chrome plus every
        /// row as a bordered button (text in the page-text colour/font, icon in the icon colour), and
        /// the dialog only as wide as its widest row.
        /// Rows are recycled, so the adapter's GetView also calls ApplyListDialogRow.
        /// </summary>
        public static void ApplyListDialog(AndroidX.AppCompat.App.AlertDialog dialog) => ApplyListDialog(dialog, null);

        /// <summary>
        /// The same, with what each row does: <paramref name="rows"/> is asked per list position for
        /// the icon, its role and whether the row opens something (a › at its end). A row that
        /// brings its own icon keeps it; one without gets the icon named here, or the one of its role.
        /// </summary>
        public static void ApplyListDialog(AndroidX.AppCompat.App.AlertDialog dialog, Func<int, ListRow> rows)
        {
            if (dialog == null)
                return;
            ApplyAlertDialog(dialog);
            try
            {
                Context ctx = dialog.Context;
                var list = dialog.ListView;
                if (list == null)
                    return;
                // rows are drawn as separate bordered buttons, so the gaps between them are the divider
                list.Divider = new ColorDrawable(Color.Transparent);
                list.DividerHeight = Dp(ctx, 6);
                list.Selector = new ColorDrawable(Color.Transparent);
                int pad = Dp(ctx, 16);
                list.SetPadding(pad, pad, pad, pad);
                list.SetClipToPadding(false);
                // rows are recycled as the list scrolls: every row the list asks for is styled on
                // its way out of the adapter, for the position it is bound to
                if (list.Adapter != null && !(list.Adapter is RowAdapter))
                    list.Adapter = new RowAdapter(list.Adapter,
                        (row, position) => ApplyListDialogRow(row, rows?.Invoke(position)));
                else
                    for (int i = 0; i < list.ChildCount; i++)
                        ApplyListDialogRow(list.GetChildAt(i));

                // as wide as the widest row, not Material's fixed dialog width
                var adapter = list.Adapter;
                if (adapter != null && dialog.Window != null)
                {
                    int widest = 0;
                    int unspecified = View.MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified);
                    for (int i = 0; i < adapter.Count; i++)
                    {
                        View row = adapter.GetView(i, null, list);
                        row.Measure(unspecified, unspecified);
                        widest = Math.Max(widest, row.MeasuredWidth);
                    }
                    int max = ctx.Resources.DisplayMetrics.WidthPixels - Dp(ctx, 32);
                    int width = Math.Min(max, widest + 2 * pad + Dp(ctx, 8));
                    dialog.Window.SetLayout(width, ViewGroup.LayoutParams.WrapContent);
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyListDialog failed: " + e);
            }
        }

        public static void ApplyListDialogRow(View row) => ApplyListDialogRow(row, null);

        /// <summary>
        /// One row of an action list: a full-width outlined pill, its icon coloured by what the row
        /// does. The role comes from <paramref name="look"/>, overridden by an IconRole the adapter
        /// put into the row's Tag (as Java.Lang.Integer); a row that deletes is red throughout.
        /// </summary>
        public static void ApplyListDialogRow(View row, ListRow? look)
        {
            if (row is not TextView tv)
                return;
            Context ctx = tv.Context;
            IconRole role = SkPills.IsDeleteLabel(ctx, tv.Text) ? IconRole.Delete : IconRole.Contact;
            int iconRes = 0;
            bool opens = false;
            if (look.HasValue)
            {
                role = look.Value.Role;
                iconRes = look.Value.Icon;
                opens = look.Value.Opens;
            }
            if (tv.Tag is Java.Lang.Integer tagged)
                role = (IconRole)tagged.IntValue();
            bool deletes = role == IconRole.Delete;
            Color frame = deletes ? SkIconRoles.Color(ctx, IconRole.Delete) : C(ctx, ThemeSlot.ListRowFrame);
            tv.SetTextColor(deletes ? frame : C(ctx, ThemeSlot.ListRowText));
            ApplyFont(tv, ThemeColors.KeyOf(ThemeSlot.PageText), ctx);
            tv.Background = SkPills.Pill(ctx, frame, Color.Transparent, false);
            int side = Dp(ctx, 18);
            tv.SetPadding(side, tv.PaddingTop, side, tv.PaddingBottom);

            Color icon = SkIconRoles.Color(ctx, role);
            var relative = tv.GetCompoundDrawablesRelative();
            var absolute = tv.GetCompoundDrawables();
            bool ours = (tv.GetTag(Resource.Id.sk_tag_styled) as Java.Lang.String)?.ToString() == RowIconTag;
            bool bare = true;
            foreach (var d in relative)
                if (d != null) bare = false;
            foreach (var d in absolute)
                if (d != null) bare = false;
            if (ours || bare)
            {
                // a row without an icon gets one; a recycled row gets the one of its new position
                if (iconRes == 0)
                    iconRes = DefaultRowIcon(role);
                int size = Math.Max(Dp(ctx, 18), (int)(tv.TextSize * 1.25f));
                Drawable end = null;
                if (opens)
                {
                    end = AndroidX.Core.Content.ContextCompat.GetDrawable(ctx, Resource.Drawable.baseline_keyboard_arrow_right_24)?.Mutate();
                    end?.SetTint(frame.ToArgb());   // the › stays in the row's own colour, not the icon's
                }
                SetRowIcon(tv, SkIconRoles.Icon(ctx, iconRes, role, size), end);
                tv.SetTag(Resource.Id.sk_tag_styled, RowIconTag);
                return;
            }
            foreach (var d in relative)
                if (d != null) { d.Mutate(); d.SetColorFilter(new PorterDuffColorFilter(icon, PorterDuff.Mode.SrcAtop)); }
            foreach (var d in absolute)
                if (d != null) { d.Mutate(); d.SetColorFilter(new PorterDuffColorFilter(icon, PorterDuff.Mode.SrcAtop)); }
        }

        private const string RowIconTag = "sk-row-icon";

        /// <summary>The icon of a row that names none: one per role.</summary>
        private static int DefaultRowIcon(IconRole role)
        {
            switch (role)
            {
                case IconRole.Connect: return Resource.Drawable.baseline_file_open_24;
                case IconRole.Message: return Resource.Drawable.baseline_edit_24;
                case IconRole.Contact: return Resource.Drawable.baseline_label_24;
                case IconRole.Share: return Resource.Drawable.baseline_share_24;
                case IconRole.Block: return Resource.Drawable.baseline_close_24;
                case IconRole.Delete: return Resource.Drawable.baseline_delete_24;
                default: return Resource.Drawable.baseline_visibility_24;
            }
        }

        /// <summary>Shows a dialog whose list rows are actions: pills, each with the icon of what it does.</summary>
        public static AndroidX.AppCompat.App.AlertDialog ShowActionList(AndroidX.AppCompat.App.AlertDialog.Builder builder, Func<int, ListRow> rows)
        {
            var dialog = builder.Create();
            dialog.Show();
            ApplyListDialog(dialog, rows);
            return dialog;
        }

        /// <summary>
        /// Shows a dialog whose list rows are values to pick from (a size, a weight, a language):
        /// plain rows without an icon, in the dialog text colour — never pills.
        /// </summary>
        public static AndroidX.AppCompat.App.AlertDialog ShowChoiceList(AndroidX.AppCompat.App.AlertDialog.Builder builder)
        {
            var dialog = builder.Create();
            dialog.Show();
            ApplyChoiceList(dialog);
            return dialog;
        }

        public static void ApplyChoiceList(AndroidX.AppCompat.App.AlertDialog dialog)
        {
            if (dialog == null)
                return;
            ApplyAlertDialog(dialog);
            try
            {
                var list = dialog.ListView;
                if (list?.Adapter == null || list.Adapter is RowAdapter)
                    return;
                list.Adapter = new RowAdapter(list.Adapter, (row, position) =>
                {
                    if (row is not TextView tv || row is CheckedTextView)
                        return;
                    tv.SetTextColor(C(tv.Context, ThemeSlot.DialogText));
                    ApplyFont(tv, ThemeColors.AppFontKey, tv.Context);
                });
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyChoiceList failed: " + e);
            }
        }

        /// <summary>
        /// Hands every row of a dialog's list to a styler as the list asks for it — rows are
        /// recycled, so styling the ones on screen once is not enough.
        /// </summary>
        private sealed class RowAdapter : BaseAdapter
        {
            private readonly IListAdapter _inner;
            private readonly Action<View, int> _style;

            public RowAdapter(IListAdapter inner, Action<View, int> style)
            {
                _inner = inner;
                _style = style;
            }

            public override int Count => _inner.Count;
            public override Java.Lang.Object GetItem(int position) => _inner.GetItem(position);
            public override long GetItemId(int position) => _inner.GetItemId(position);
            public override bool HasStableIds => _inner.HasStableIds;
            public override int ViewTypeCount => _inner.ViewTypeCount;
            public override int GetItemViewType(int position) => _inner.GetItemViewType(position);
            public override bool AreAllItemsEnabled() => _inner.AreAllItemsEnabled();
            public override bool IsEnabled(int position) => _inner.IsEnabled(position);
            public override void RegisterDataSetObserver(Android.Database.DataSetObserver observer) => _inner.RegisterDataSetObserver(observer);
            public override void UnregisterDataSetObserver(Android.Database.DataSetObserver observer) => _inner.UnregisterDataSetObserver(observer);

            public override View GetView(int position, View convertView, ViewGroup parent)
            {
                View row = _inner.GetView(position, convertView, parent);
                try
                {
                    _style(row, position);
                }
                catch (Exception e)
                {
                    Kp2aLog.Log("Theme: list row failed: " + e);
                }
                return row;
            }
        }

        /// <summary>Calls a themer on each child a container gains (rows added after the first walk).</summary>
        private sealed class ChildThemer : Java.Lang.Object, ViewGroup.IOnHierarchyChangeListener
        {
            private readonly Action<View> _apply;
            public ChildThemer(Action<View> apply) { _apply = apply; }
            public void OnChildViewAdded(View parent, View child) => _apply(child);
            public void OnChildViewRemoved(View parent, View child) { }
        }

        // ---- edit forms (the entry-edit page and its dialogs) -------------------------------------

        /// <summary>
        /// Walks an edit form and puts it into the entry-view slots: outlined fields get an accent
        /// box, accent start/end icons and hint, value text in the field-value colour; labels and
        /// checkbox/radio captions in the field-label colour; every button black with accent
        /// text/icon/border; spinners and progress bars accent; plain icons in the icon colour.
        /// </summary>
        public static void ApplyEditForm(View root)
        {
            if (root == null)
                return;
            try
            {
                WalkEditForm(root, root.Context);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyEditForm failed: " + e);
            }
        }

        /// <summary>
        /// Themes a container's current children and every child added to it later (the extra
        /// strings and attachment buttons of the entry-edit page are built at run time).
        /// </summary>
        public static void ApplyEditFormLive(ViewGroup container)
        {
            if (container == null)
                return;
            try
            {
                container.SetOnHierarchyChangeListener(new ChildThemer(ApplyEditForm));
                ApplyEditForm(container);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyEditFormLive failed: " + e);
            }
        }

        private static GradientDrawable BorderedSurface(Context ctx, Color bg, bool hasAccent, Color accent, int radiusDp)
        {
            var shape = new GradientDrawable();
            shape.SetColor(bg);
            shape.SetCornerRadius(Dp(ctx, radiusDp));
            if (hasAccent)
                shape.SetStroke(Dp(ctx, 2), accent);
            return shape;
        }

        /// <summary>
        /// A text field's colours. tintUnderline is false inside a TextInputLayout, where the
        /// field's background is the layout's outlined box and a tint would fill it.
        /// </summary>
        private static void ThemeEditField(EditText field, Context ctx, bool tintUnderline)
        {
            bool hasAccent = TryColor(ctx, ThemeSlot.Accent, out var accent);
            bool hasBg = TryColor(ctx, ThemeSlot.EntryViewBackground, out var bg);
            ApplyColorAndFont(field, ThemeSlot.EntryFieldValue, ctx);
            if (TryColor(ctx, ThemeSlot.EntryFieldValue, out var text))
                field.SetHintTextColor(new Color(text.R, text.G, text.B, (byte)0x99));
            if (hasAccent)
            {
                if (tintUnderline)
                    field.BackgroundTintList = Csl(accent);
                field.SetHighlightColor(new Color(accent.R, accent.G, accent.B, (byte)0x66));
                if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
                {
                    field.TextCursorDrawable?.SetTint(accent.ToArgb());
                    field.TextSelectHandle?.SetTint(accent.ToArgb());
                    field.TextSelectHandleLeft?.SetTint(accent.ToArgb());
                    field.TextSelectHandleRight?.SetTint(accent.ToArgb());
                }
            }
            if (field is AutoCompleteTextView auto && hasBg)
                auto.SetDropDownBackgroundDrawable(BorderedSurface(ctx, bg, hasAccent, accent, 8));
        }

        private static void WalkEditForm(View v, Context ctx)
        {
            bool hasAccent = TryColor(ctx, ThemeSlot.Accent, out var accent);
            bool hasBg = TryColor(ctx, ThemeSlot.EntryViewBackground, out var bg);
            switch (v)
            {
                case Google.Android.Material.TextField.TextInputLayout til:
                    if (hasAccent)
                    {
                        // a non-stateful list only sets the focused stroke; the resting one needs its own state
                        til.SetBoxStrokeColorStateList(new ColorStateList(
                            new[] { new[] { Android.Resource.Attribute.StateFocused }, new[] { Android.Resource.Attribute.StateHovered }, new int[0] },
                            new[] { accent.ToArgb(), accent.ToArgb(), accent.ToArgb() }));
                        til.BoxStrokeWidth = Dp(ctx, 1);
                        til.BoxStrokeWidthFocused = Dp(ctx, 2);
                        til.HintTextColor = Csl(accent);
                        til.SetStartIconTintList(Csl(accent));
                        til.SetEndIconTintList(Csl(accent));
                    }
                    if (TryColor(ctx, ThemeSlot.EntryFieldLabel, out var hint))
                        til.DefaultHintTextColor = Csl(new Color(hint.R, hint.G, hint.B, (byte)0x99));
                    if (hasBg)
                        til.BoxBackgroundColor = bg.ToArgb();
                    // only the field: the layout's own start/end icon buttons are tinted above, and
                    // the field's background is the outlined box itself, so it must not be tinted
                    if (til.EditText != null)
                        ThemeEditField(til.EditText, ctx, false);
                    break;
                case Spinner spinner:
                    // wrapping the adapter resets the selection: keep the one the caller chose
                    int selected = spinner.SelectedItemPosition;
                    ApplySpinner(spinner);
                    if (selected >= 0)
                        spinner.SetSelection(selected);
                    break;
                case EditText field:
                    ThemeEditField(field, ctx, true);
                    break;
                case CompoundButton toggle:
                    // drawn by the view inflater (switch or selection mark); only its label is the form's
                    ApplyColorAndFont(toggle, ThemeSlot.EntryFieldLabel, ctx);
                    break;
                case Button button:
                    // every button is a pill (SkPills): the one upstream drew filled is the main one
                    SkPills.Style(button);
                    ApplyFont(button, ThemeColors.KeyOf(ThemeSlot.EntryFieldLabel), ctx);
                    break;
                case TextView label:
                    ApplyColorAndFont(label, ThemeSlot.EntryFieldLabel, ctx);
                    break;
                case ProgressBar pb:
                    if (hasAccent)
                    {
                        pb.IndeterminateTintList = Csl(accent);
                        pb.ProgressTintList = Csl(accent);
                    }
                    break;
                case ImageButton entryIcon when entryIcon.Id == Resource.Id.icon_button:
                    // the entry's own icon keeps its drawing; only the grey button plate goes
                    if (hasBg)
                        entryIcon.Background = BorderedSurface(ctx, bg, hasAccent, accent, 6);
                    break;
                case ImageView image:
                    if (TryColor(ctx, ThemeSlot.IconMain, out var icon) && image.Drawable != null && !(image.Drawable is ColorDrawable))
                        image.SetColorFilter(icon);
                    if (image is ImageButton && hasBg)
                        image.Background = BorderedSurface(ctx, bg, hasAccent, accent, 6);
                    break;
                case ViewGroup group:
                    for (int i = 0; i < group.ChildCount; i++)
                        WalkEditForm(group.GetChildAt(i), ctx);
                    break;
            }
        }

        // ---- settings pages (AndroidX preference screens) -----------------------------------------

        /// <summary>
        /// Themes a preference fragment's RecyclerView: rows visible now and every row the adapter
        /// attaches later (rows recycle, so a one-shot walk would miss them).
        /// </summary>
        public static void ApplyPreferenceList(AndroidX.RecyclerView.Widget.RecyclerView list)
        {
            if (list == null)
                return;
            try
            {
                list.AddOnChildAttachStateChangeListener(new PrefRowThemer());
                for (int i = 0; i < list.ChildCount; i++)
                    ApplyPreferenceRow(list.GetChildAt(i));
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyPreferenceList failed: " + e);
            }
        }

        private sealed class PrefRowThemer : Java.Lang.Object,
            AndroidX.RecyclerView.Widget.RecyclerView.IOnChildAttachStateChangeListener
        {
            public void OnChildViewAttachedToWindow(View view) => ApplyPreferenceRow(view);
            public void OnChildViewDetachedFromWindow(View view) { }
        }

        /// <summary>
        /// One preference row. A category header is a heading; a row with a switch or check box is
        /// a control row and stays plain, its widget the outlined switch; every other row opens
        /// something, so its title is an outlined pill that hugs the label, with a › — its summary
        /// beneath in the description colour. Every row gets an icon coloured by what it does.
        /// </summary>
        public static void ApplyPreferenceRow(View row)
        {
            if (row == null)
                return;
            try
            {
                Context ctx = row.Context;
                var title = row.FindViewById<TextView>(Android.Resource.Id.Title);
                var summary = row.FindViewById<TextView>(Android.Resource.Id.Summary);
                bool isCategory = summary == null;
                if (title != null)
                    ApplyColorAndFont(title, isCategory ? ThemeSlot.SettingsCategory : ThemeSlot.SettingsTitle);
                if (summary != null)
                    ApplyColorAndFont(summary, ThemeSlot.SettingsSubtitle);

                var icon = row.FindViewById<ImageView>(Android.Resource.Id.Icon);
                if (icon?.Drawable != null)
                    icon.SetColorFilter(C(ctx, ThemeSlot.SettingsTitle));

                if (isCategory || title == null)
                    return;

                bool control = HasWidget(row);
                // rows recycle between kinds, so both looks are set every time
                row.SetMinimumHeight(0);
                if (control)
                {
                    title.Background = null;
                    title.SetPadding(0, 0, 0, 0);
                    SetRowIcon(title, PreferenceIcon(ctx, title.Text, true), null);
                }
                else
                {
                    bool deletes = SkPills.IsDeleteLabel(ctx, title.Text);
                    Color frame = deletes ? C(ctx, ThemeSlot.ButtonDelete) : C(ctx, ThemeSlot.ButtonFrame);
                    if (deletes)
                        title.SetTextColor(frame);
                    title.Background = row.Enabled
                        ? SkPills.Pill(ctx, frame, Color.Transparent, false)
                        : SkPills.Pill(ctx, Faded(frame, SkPills.DisabledPercent), Color.Transparent, false);
                    title.SetPadding(Dp(ctx, 14), Dp(ctx, 7), Dp(ctx, 12), Dp(ctx, 7));
                    var chevron = AndroidX.Core.Content.ContextCompat.GetDrawable(ctx, Resource.Drawable.baseline_keyboard_arrow_right_24)?.Mutate();
                    chevron?.SetTint(frame.ToArgb());
                    SetRowIcon(title, PreferenceIcon(ctx, title.Text, false), chevron);
                    if (title.LayoutParameters is ViewGroup.MarginLayoutParams lp && lp.BottomMargin != Dp(ctx, 3))
                    {
                        lp.BottomMargin = Dp(ctx, 3);
                        title.LayoutParameters = lp;
                    }
                }
                ApplyToggleAccent(row);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyPreferenceRow failed: " + e);
            }
        }

        private static bool HasWidget(View row)
        {
            var frame = row.FindViewById<ViewGroup>(Android.Resource.Id.WidgetFrame);
            if (frame == null || frame.Visibility != ViewStates.Visible)
                return false;
            for (int i = 0; i < frame.ChildCount; i++)
                if (frame.GetChildAt(i) is CompoundButton)
                    return true;
            return false;
        }

        /// <summary>
        /// The icon of a settings row, told from what its title says the row is about: a row that
        /// locks or hides is rose, one that syncs or opens is green, one that writes is blue, one
        /// that copies or exports is orange, one that deletes is red, the rest view / settings.
        /// </summary>
        private static Drawable PreferenceIcon(Context ctx, string title, bool control)
        {
            string t = (title ?? "").ToLowerInvariant();
            bool Has(params string[] words)
            {
                foreach (string w in words)
                    if (t.Contains(w))
                        return true;
                return false;
            }
            int res;
            IconRole role;
            if (SkPills.IsDeleteLabel(ctx, title) || Has("delete", "remove", "clear", "削除", "消去"))
            { res = Resource.Drawable.baseline_delete_24; role = IconRole.Delete; }
            else if (Has("lock", "secur", "hide", "protect", "screenshot", "fingerprint", "biometric", "ロック", "保護", "指紋", "生体", "隠", "セキュリティ"))
            { res = Resource.Drawable.baseline_lock_24; role = IconRole.Block; }
            else if (Has("password", "key", "totp", "passkey", "パスワード", "キー", "鍵"))
            { res = Resource.Drawable.baseline_vpn_key_24; role = IconRole.Block; }
            else if (Has("sync", "offline", "cache", "backup", "同期", "オフライン", "キャッシュ", "バックアップ"))
            { res = Resource.Drawable.baseline_sync_24; role = IconRole.Connect; }
            else if (Has("clipboard", "copy", "export", "import", "クリップボード", "コピー", "エクスポート", "インポート"))
            { res = Resource.Drawable.baseline_content_copy_24; role = IconRole.Share; }
            else if (Has("keyboard", "autofill", "input", "キーボード", "自動入力", "入力"))
            { res = Resource.Drawable.baseline_edit_24; role = IconRole.Message; }
            else if (Has("file", "database", "directory", "ファイル", "データベース"))
            { res = Resource.Drawable.baseline_folder_open_24; role = IconRole.Contact; }
            else if (Has("timeout", "time", "delay", "タイムアウト", "時間"))
            { res = Resource.Drawable.baseline_schedule_24; role = IconRole.View; }
            else if (Has("search", "検索"))
            { res = Resource.Drawable.baseline_search_24; role = IconRole.View; }
            else if (Has("icon", "theme", "design", "font", "language", "アイコン", "テーマ", "デザイン", "フォント", "言語"))
            { res = Resource.Drawable.baseline_image_24; role = IconRole.View; }
            else if (Has("about", "help", "info", "について", "ヘルプ", "情報"))
            { res = Resource.Drawable.baseline_info_24; role = IconRole.View; }
            else
            { res = control ? Resource.Drawable.baseline_check_24 : Resource.Drawable.baseline_settings_24; role = IconRole.View; }
            return SkIconRoles.Icon(ctx, res, role, 1);
        }

        /// <summary>
        /// Puts an icon at the start of a label (and optionally one at its end), sized by the label:
        /// 1.25 × its text size, never under 18 dp (black-yellow-theme skill, "Row icons").
        /// </summary>
        public static void SetRowIcon(TextView label, Drawable start, Drawable end)
        {
            if (label == null)
                return;
            Context ctx = label.Context;
            int size = Math.Max(Dp(ctx, 18), (int)(label.TextSize * 1.25f));
            start?.SetBounds(0, 0, size, size);
            end?.SetBounds(0, 0, size, size);
            label.SetCompoundDrawablesRelative(start, null, end, null);
            label.CompoundDrawablePadding = size / 2;
            label.Gravity = GravityFlags.CenterVertical | GravityFlags.Start;
        }

        /// <summary>The row's widget: a switch or a settings check box is the outlined switch.</summary>
        private static void ApplyToggleAccent(View row)
        {
            var frame = row.FindViewById<ViewGroup>(Android.Resource.Id.WidgetFrame);
            if (frame == null)
                return;
            for (int i = 0; i < frame.ChildCount; i++)
            {
                var child = frame.GetChildAt(i);
                if (child.GetTag(Resource.Id.sk_tag_styled) != null)
                    continue;
                if (child is AndroidX.AppCompat.Widget.SwitchCompat || child is Switch)
                    SkSwitches.OnSwitch((CompoundButton)child);
                else if (child is RadioButton radio)
                    SkSwitches.AsRadioMark(radio);
                else if (child is CompoundButton box)
                    SkSwitches.AsSwitch(box);
                else
                    continue;
                child.SetTag(Resource.Id.sk_tag_styled, "sk");
            }
        }

        // ---- colours upstream wrote into its layouts as literals ---------------------------------
        // The fork does not edit upstream's layouts, and no resources loader reaches a literal, so
        // these few views are repainted from their roles: as they are inflated (SkViewInflater,
        // by id), or when an activity's content is set.

        /// <summary>A text view whose layout pins a literal colour gets its role instead.</summary>
        public static void FixLiteralText(TextView tv)
        {
            int id = tv.Id;
            if (id == View.NoId)
                return;
            Context ctx = tv.Context;
            if (id == Resource.Id.nav_app_name)
                tv.SetTextColor(C(ctx, ThemeSlot.DrawerText));
            else if (id == Resource.Id.image_list_view_row_text_view || id == Resource.Id.disabled_query_text ||
                     id == Resource.Id.file_filename || id == Resource.Id.icon_text || id == Resource.Id.fingerprint_status)
                tv.SetTextColor(C(ctx, ThemeSlot.ListRowText));
            else if (id == Resource.Id.txtVersion || id == Resource.Id.txtStatus || id == Resource.Id.txtAuthor)
                tv.SetTextColor(C(ctx, ThemeSlot.TextSecondary));
        }

        /// <summary>The hairlines upstream drew in grey.</summary>
        public static bool IsLiteralDivider(int id) =>
            id == Resource.Id.divider2 || id == Resource.Id.line_below_spinner || id == Resource.Id.dividerTop;

        /// <summary>The ⋮ of an entry field, tinted with a colour name in the layout.</summary>
        public static void FixLiteralImage(ImageView image)
        {
            int id = image.Id;
            if (id == Resource.Id.username_vdots || id == Resource.Id.url_vdots || id == Resource.Id.password_vdots ||
                id == Resource.Id.totp_vdots || id == Resource.Id.comment_vdots || id == Resource.Id.group_name_vdots)
                image.ImageTintList = Csl(C(image.Context, ThemeSlot.IconTint));
        }

        /// <summary>
        /// The two screens that pick a database or a storage type: upstream's blue gradient and
        /// grey grid plate become the background role.
        /// </summary>
        public static void ApplyUpstreamGrounds(Activity activity)
        {
            try
            {
                var grid = activity.FindViewById<GridView>(Resource.Id.gridview);
                if (grid == null)
                    return;
                Color ground = C(activity, ThemeSlot.Background);
                grid.SetBackgroundColor(ground);
                (grid.Parent as View)?.SetBackgroundColor(ground);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyUpstreamGrounds failed: " + e);
            }
        }

        /// <summary>A tile of those two screens (a button built in code): an outlined box, never a grey slab.</summary>
        public static void ApplyTile(Button tile)
        {
            if (tile == null)
                return;
            try
            {
                Context ctx = tile.Context;
                Color frame = C(ctx, ThemeSlot.ButtonFrame);
                var shape = SkPills.Panel(ctx, C(ctx, ThemeSlot.ButtonGround), frame, 12, SkPills.RegularStrokeDp);
                var mask = SkPills.Panel(ctx, Color.White, Color.White, 12, 0);
                tile.Background = new RippleDrawable(Csl(Faded(frame, SkPills.RipplePercent)), shape, mask);
                tile.StateListAnimator = null;
                tile.SetTextColor(C(ctx, ThemeSlot.ButtonText));
                ApplyFont(tile, ThemeColors.AppFontKey, ctx);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyTile failed: " + e);
            }
        }

        // ---- title row (the group-screen ActionBar's backing toolbar) -----------------------------

        public static void ApplyToolbarChrome(Activity activity, IMenu menu)
        {
            try
            {
                Context ctx = activity;
                bool hasBg = TryColor(ctx, ThemeSlot.TitlebarBackground, out var bg);
                bool hasText = TryColor(ctx, ThemeSlot.TitlebarText, out var text);
                bool hasIcon = TryColor(ctx, ThemeSlot.TitlebarIcon, out var icon);

                // Background: set on the ActionBar — its container holds the visible colour (the inner
                // toolbar is transparent over it, so toolbar.SetBackgroundColor alone is not enough).
                var ab = (activity as AndroidX.AppCompat.App.AppCompatActivity)?.SupportActionBar;
                if (ab != null && hasBg)
                    ab.SetBackgroundDrawable(new ColorDrawable(bg));
                if (hasBg)
                    activity.Window?.SetStatusBarColor(bg);

                // Title colour/font + overflow/navigation icons: on the backing toolbar.
                var toolbar = FindToolbar(activity.Window?.DecorView);
                if (toolbar != null)
                {
                    if (hasBg) toolbar.SetBackgroundColor(bg);
                    if (hasText) { toolbar.SetTitleTextColor(text.ToArgb()); ApplyTitleFont(toolbar); }
                    if (hasIcon)
                    {
                        Tint(toolbar.OverflowIcon, icon);
                        Tint(toolbar.NavigationIcon, icon);
                    }
                }

                // Menu item icons: tint and re-set so the displayed copy refreshes.
                if (hasIcon && menu != null)
                {
                    for (int i = 0; i < menu.Size(); i++)
                    {
                        var item = menu.GetItem(i);
                        var d = item?.Icon;
                        if (d != null) { d.Mutate(); d.SetTint(icon.ToArgb()); item.SetIcon(d); }
                    }
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: ApplyToolbarChrome failed: " + e);
            }
        }

        private static void Tint(Drawable d, Color color)
        {
            if (d == null)
                return;
            d.Mutate();
            d.SetTint(color.ToArgb());
        }

        private static AndroidX.AppCompat.Widget.Toolbar FindToolbar(View v)
        {
            if (v is AndroidX.AppCompat.Widget.Toolbar tb)
                return tb;
            if (v is ViewGroup vg)
            {
                int n = vg.ChildCount;
                for (int i = 0; i < n; i++)
                {
                    var r = FindToolbar(vg.GetChildAt(i));
                    if (r != null)
                        return r;
                }
            }
            return null;
        }

        private static void ApplyTitleFont(AndroidX.AppCompat.Widget.Toolbar tb)
        {
            for (int i = 0; i < tb.ChildCount; i++)
            {
                if (tb.GetChildAt(i) is TextView tv && tv.Text == tb.Title)
                {
                    ApplyFont(tv, ThemeColors.KeyOf(ThemeSlot.TitlebarText), tb.Context);
                    break;
                }
            }
        }
    }
}
