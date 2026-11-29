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
using Android.Animation;
using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using Google.Android.Material.Button;

namespace keepass2android.Theming
{
    /// <summary>
    /// The pill — the button look of the black-yellow theme. Never filled: an outline with the
    /// ground showing through. The main action of a block has a 3 dp frame and a bold label, every
    /// other action 1.25 dp and normal weight; one that deletes lends its red to frame and label.
    /// </summary>
    public static class SkPills
    {
        public const float MainStrokeDp = 3f;
        public const float RegularStrokeDp = 1.25f;
        public const int DisabledPercent = 38;
        public const int RipplePercent = 30;

        public static int Px(Context ctx, float dp) =>
            Math.Max(1, (int)Math.Round(dp * ctx.Resources.DisplayMetrics.Density));

        private static ColorStateList Csl(Color c) => ColorStateList.ValueOf(c);

        /// <summary>A colour with the disabled state at 38 %.</summary>
        public static ColorStateList Stateful(Color c) =>
            new ColorStateList(
                new[] { new[] { -Android.Resource.Attribute.StateEnabled }, new int[0] },
                new[] { Kp2aTheme.Faded(c, DisabledPercent).ToArgb(), c.ToArgb() });

        /// <summary>The pill shape: frame, ground and the ripple inside the round ends.</summary>
        public static Drawable Pill(Context ctx, Color frame, Color ground, bool main)
        {
            float radius = Px(ctx, 100);
            var shape = new GradientDrawable();
            shape.SetShape(ShapeType.Rectangle);
            shape.SetCornerRadius(radius);
            shape.SetColor(ground);
            shape.SetStroke(Px(ctx, main ? MainStrokeDp : RegularStrokeDp), Stateful(frame));
            var mask = new GradientDrawable();
            mask.SetShape(ShapeType.Rectangle);
            mask.SetCornerRadius(radius);
            mask.SetColor(Color.White);
            return new RippleDrawable(Csl(Kp2aTheme.Faded(frame, RipplePercent)), shape, mask);
        }

        /// <summary>A rounded panel: ground and frame (dialogs, popups, message bars).</summary>
        public static GradientDrawable Panel(Context ctx, Color ground, Color frame, float radiusDp, float strokeDp = 2f)
        {
            var shape = new GradientDrawable();
            shape.SetShape(ShapeType.Rectangle);
            shape.SetColor(ground);
            shape.SetCornerRadius(Px(ctx, radiusDp));
            shape.SetStroke(Px(ctx, strokeDp), frame);
            return shape;
        }

        /// <summary>True when a label says its button deletes something.</summary>
        public static bool IsDeleteLabel(Context ctx, string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;
            string t = text.Trim();
            try
            {
                foreach (int res in new[] { Resource.String.menu_delete, Resource.String.remove_from_filelist,
                             Resource.String.delete_extra_string })
                    if (string.Equals(t, ctx.GetString(res), StringComparison.CurrentCultureIgnoreCase))
                        return true;
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static bool IsDialogButton(View v) =>
            v.Id == Android.Resource.Id.Button1 || v.Id == Android.Resource.Id.Button2 || v.Id == Android.Resource.Id.Button3;

        /// <summary>
        /// Styles a button once it is attached — by then its label, icon and place in a dialog's
        /// button bar are known. Called by the view inflater for every button the app inflates.
        /// </summary>
        public static void StyleWhenAttached(Button button)
        {
            if (button == null)
                return;
            if (button.IsAttachedToWindow)
                Style(button);
            button.ViewAttachedToWindow += (s, e) => Style(button);
        }

        /// <summary>
        /// Makes a button a pill from its roles. main / destructive are told from the button itself
        /// when not given: a button upstream drew filled, or a dialog's positive button, is the main
        /// one; a label that deletes is destructive. A button with an icon and no label stays a glyph.
        /// </summary>
        public static void Style(Button button, bool? main = null, bool? destructive = null)
        {
            if (button == null)
                return;
            try
            {
                Context ctx = button.Context;
                bool dialog = IsDialogButton(button);
                var mb = button as MaterialButton;

                // what upstream drew, read once before we change it
                var wasFilledTag = button.GetTag(Resource.Id.sk_tag_was_filled);
                bool wasFilled;
                if (wasFilledTag == null)
                {
                    wasFilled = mb != null && (((mb.BackgroundTintList?.DefaultColor ?? 0) >> 24) & 0xFF) > 0x80;
                    button.SetTag(Resource.Id.sk_tag_was_filled, new Java.Lang.Boolean(wasFilled));
                }
                else
                {
                    wasFilled = ((Java.Lang.Boolean)wasFilledTag).BooleanValue();
                }

                bool isMain = main ?? (dialog ? button.Id == Android.Resource.Id.Button1 : wasFilled);
                bool deletes = destructive ?? (IsDeleteLabel(ctx, button.Text) || FlaggedDestructive(button));

                Color frame = Kp2aTheme.C(ctx, dialog ? ThemeSlot.DialogButtonFrame : ThemeSlot.ButtonFrame);
                Color text = Kp2aTheme.C(ctx, dialog ? ThemeSlot.DialogButtonText : ThemeSlot.ButtonText);
                Color icon = Kp2aTheme.C(ctx, ThemeSlot.ButtonIcon);
                Color ground = Kp2aTheme.C(ctx, dialog ? ThemeSlot.DialogGround : ThemeSlot.ButtonGround);
                if (deletes)
                    frame = text = icon = Kp2aTheme.C(ctx, ThemeSlot.ButtonDelete);

                bool glyph = string.IsNullOrEmpty(button.Text) && mb?.Icon != null;
                if (mb != null)
                {
                    mb.StateListAnimator = null;
                    mb.Elevation = 0;
                    mb.IconTint = Stateful(icon);
                    mb.RippleColor = Csl(Kp2aTheme.Faded(frame, RipplePercent));
                    if (glyph)
                    {
                        // an icon-only button stays a glyph: no frame, the icon in its role
                        mb.BackgroundTintList = Csl(Color.Transparent);
                        mb.StrokeWidth = 0;
                        return;
                    }
                    mb.BackgroundTintList = Csl(ground);
                    mb.StrokeColor = Stateful(frame);
                    mb.StrokeWidth = Px(ctx, isMain ? MainStrokeDp : RegularStrokeDp);
                    mb.CornerRadius = Px(ctx, 100);
                }
                else
                {
                    button.StateListAnimator = null;
                    button.Background = Pill(ctx, frame, ground, isMain);
                    int side = Px(ctx, 16);
                    if (button.PaddingLeft < side || button.PaddingRight < side)
                        button.SetPadding(Math.Max(side, button.PaddingLeft), button.PaddingTop,
                            Math.Max(side, button.PaddingRight), button.PaddingBottom);
                    AndroidX.Core.Widget.TextViewCompat.SetCompoundDrawableTintList(button, Stateful(icon));
                }
                button.SetTextColor(Stateful(text));
                button.SetTypeface(Typeface.Create(button.Typeface, isMain ? TypefaceStyle.Bold : TypefaceStyle.Normal),
                    isMain ? TypefaceStyle.Bold : TypefaceStyle.Normal);

                if (dialog && button.IsAttachedToWindow)
                    Kp2aTheme.FrameDialogOf(button);

                // the buttons of a dialog touch each other: keep the pills apart
                if (dialog && button.LayoutParameters is ViewGroup.MarginLayoutParams lp)
                {
                    int gap = Px(ctx, 4);
                    if (lp.LeftMargin != gap || lp.RightMargin != gap)
                    {
                        lp.LeftMargin = gap;
                        lp.RightMargin = gap;
                        button.LayoutParameters = lp;
                    }
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: pill failed: " + e);
            }
        }

        /// <summary>Marks a button (or a dialog's positive button) as one that deletes.</summary>
        public static void FlagDestructive(View v)
        {
            v?.SetTag(Resource.Id.sk_tag_styled, "destructive");
            if (v is Button b)
                Style(b);
        }

        private static bool FlaggedDestructive(View v) =>
            (v.GetTag(Resource.Id.sk_tag_styled) as Java.Lang.String)?.ToString() == "destructive";

        /// <summary>A round icon button (image buttons, floating buttons): an outlined ring, never a disc.</summary>
        public static Drawable Ring(Context ctx, Color frame, Color ground, float strokeDp = 2f)
        {
            var ring = new GradientDrawable();
            ring.SetShape(ShapeType.Oval);
            ring.SetColor(ground);
            ring.SetStroke(Px(ctx, strokeDp), frame);
            return ring;
        }
    }

    /// <summary>
    /// The switch of the black-yellow theme: a round outline with the ground showing through and a
    /// solid dot inside it — right and in the "on" roles when on, left and in the "off" roles when
    /// off. Nothing is ever filled. One shape for both states; the dot's travel is animated.
    /// It is a stateful drawable, so it can be the button of a CheckBox, the end drawable of a
    /// labelled one, or the track of a SwitchCompat, and the widget keeps its class.
    /// </summary>
    public sealed class SkSwitchDrawable : Drawable
    {
        private readonly Paint _stroke = new Paint(PaintFlags.AntiAlias);
        private readonly Paint _fill = new Paint(PaintFlags.AntiAlias);
        private readonly RectF _rect = new RectF();
        private readonly int _width, _height;
        private readonly int _onOutline, _onDot, _offOutline, _offDot;
        private bool _checked, _enabled = true, _stateSeen;
        private float _position;
        private ValueAnimator _animator;

        public SkSwitchDrawable(Context ctx, bool compact = false)
        {
            float d = ctx.Resources.DisplayMetrics.Density;
            _width = (int)((compact ? 44 : 52) * d + 0.5f);
            _height = (int)((compact ? 24 : 28) * d + 0.5f);
            _stroke.SetStyle(Paint.Style.Stroke);
            _stroke.StrokeWidth = 2 * d;
            _fill.SetStyle(Paint.Style.Fill);
            _onOutline = ThemeConfig.Resolve(ctx, ThemeSlot.SwitchOnOutline);
            _onDot = ThemeConfig.Resolve(ctx, ThemeSlot.SwitchOnDot);
            _offOutline = ThemeConfig.Resolve(ctx, ThemeSlot.SwitchOffOutline);
            _offDot = ThemeConfig.Resolve(ctx, ThemeSlot.SwitchOffDot);
        }

        public override void Draw(Canvas canvas)
        {
            Rect b = Bounds;
            // keep the shape whatever box the widget hands us: centred, never stretched
            float w = Math.Min(b.Width(), _width), h = Math.Min(b.Height(), _height);
            float left = b.Left + (b.Width() - w) / 2f, top = b.Top + (b.Height() - h) / 2f;
            float inset = _stroke.StrokeWidth / 2f;
            _rect.Set(left + inset, top + inset, left + w - inset, top + h - inset);
            int alpha = _enabled ? 255 : 255 * SkPills.DisabledPercent / 100;
            _stroke.Color = new Color(ThemeColors.MixArgb(_offOutline, _onOutline, (int)(_position * 100)));
            _stroke.Alpha = alpha;
            canvas.DrawRoundRect(_rect, _rect.Height() / 2f, _rect.Height() / 2f, _stroke);
            _fill.Color = new Color(ThemeColors.MixArgb(_offDot, _onDot, (int)(_position * 100)));
            _fill.Alpha = alpha;
            float from = left + h / 2f, to = left + w - h / 2f;
            canvas.DrawCircle(from + (to - from) * _position, top + h / 2f, h * 0.23f, _fill);
        }

        public override bool IsStateful => true;

        protected override bool OnStateChange(int[] state)
        {
            bool isChecked = false, enabled = false;
            foreach (int s in state)
            {
                if (s == Android.Resource.Attribute.StateChecked) isChecked = true;
                if (s == Android.Resource.Attribute.StateEnabled) enabled = true;
            }
            bool changed = isChecked != _checked || enabled != _enabled || !_stateSeen;
            _enabled = enabled;
            if (isChecked != _checked || !_stateSeen)
            {
                _checked = isChecked;
                float target = isChecked ? 1f : 0f;
                _animator?.Cancel();
                if (!_stateSeen || !IsVisible)
                {
                    _position = target;
                }
                else
                {
                    _animator = ValueAnimator.OfFloat(_position, target);
                    _animator.SetDuration(180);
                    _animator.SetInterpolator(new Android.Views.Animations.DecelerateInterpolator());
                    _animator.Update += (s, e) =>
                    {
                        _position = (float)e.Animation.AnimatedValue;
                        InvalidateSelf();
                    };
                    _animator.Start();
                }
            }
            _stateSeen = true;
            if (changed)
                InvalidateSelf();
            return changed;
        }

        public override int IntrinsicWidth => _width;
        public override int IntrinsicHeight => _height;
        public override void SetAlpha(int alpha) { }
        public override void SetColorFilter(ColorFilter colorFilter) { }
        public override int Opacity => (int)Format.Translucent;
    }

    /// <summary>Switches and selection marks, each from its own roles.</summary>
    public static class SkSwitches
    {
        /// <summary>
        /// A check box that is a setting — on or off by itself — is drawn as the outlined switch:
        /// as its button when it has no label (a preference row's widget), at the end of its label
        /// otherwise.
        /// </summary>
        public static void AsSwitch(CompoundButton box, bool compact = false)
        {
            if (box == null)
                return;
            try
            {
                Context ctx = box.Context;
                if (box is Google.Android.Material.CheckBox.MaterialCheckBox material)
                    material.ButtonIconDrawable = null;
                box.ButtonTintList = null;
                box.SetTextColor(SkPills.Stateful(Kp2aTheme.C(ctx, ThemeSlot.CheckLabel)));
                var drawable = new SkSwitchDrawable(ctx, compact);
                if (string.IsNullOrEmpty(box.Text))
                {
                    box.SetButtonDrawable(drawable);
                }
                else
                {
                    box.SetButtonDrawable(new ColorDrawable(Color.Transparent));
                    box.SetCompoundDrawablesRelativeWithIntrinsicBounds(null, null, drawable, null);
                    box.CompoundDrawablePadding = SkPills.Px(ctx, 12);
                    AndroidX.Core.Widget.TextViewCompat.SetCompoundDrawableTintList(box, null);
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: switch failed: " + e);
            }
        }

        /// <summary>A real switch widget keeps its class; its track becomes the outlined switch.</summary>
        public static void OnSwitch(CompoundButton sw)
        {
            if (sw == null)
                return;
            try
            {
                Context ctx = sw.Context;
                var track = new SkSwitchDrawable(ctx);
                var thumb = new GradientDrawable();
                thumb.SetColor(Color.Transparent);
                thumb.SetSize(track.IntrinsicWidth / 2, track.IntrinsicHeight);
                if (sw is Google.Android.Material.MaterialSwitch.MaterialSwitch material)
                {
                    material.ThumbIconDrawable = null;
                    material.TrackDecorationDrawable = null;
                }
                if (sw is AndroidX.AppCompat.Widget.SwitchCompat compat)
                {
                    compat.ThumbTintList = null;
                    compat.TrackTintList = null;
                    compat.ThumbDrawable = thumb;
                    compat.TrackDrawable = track;
                    compat.SwitchMinWidth = track.IntrinsicWidth;
                }
                else if (sw is Switch platform)
                {
                    platform.ThumbTintList = null;
                    platform.TrackTintList = null;
                    platform.ThumbDrawable = thumb;
                    platform.TrackDrawable = track;
                    platform.SwitchMinWidth = track.IntrinsicWidth;
                }
                sw.SetTextColor(SkPills.Stateful(Kp2aTheme.C(ctx, ThemeSlot.CheckLabel)));
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: switch failed: " + e);
            }
        }

        private static ColorStateList Checked(Color on, Color off) =>
            new ColorStateList(
                new[] { new[] { Android.Resource.Attribute.StateChecked }, new int[0] },
                new[] { on.ToArgb(), off.ToArgb() });

        /// <summary>A check box that chooses entries of a list stays a selection mark.</summary>
        public static void AsCheckMark(CompoundButton box)
        {
            if (box == null)
                return;
            Context ctx = box.Context;
            box.ButtonTintList = Checked(Kp2aTheme.C(ctx, ThemeSlot.CheckOn), Kp2aTheme.C(ctx, ThemeSlot.CheckOff));
            box.SetTextColor(SkPills.Stateful(Kp2aTheme.C(ctx, ThemeSlot.CheckLabel)));
        }

        public static void AsRadioMark(CompoundButton radio)
        {
            if (radio == null)
                return;
            Context ctx = radio.Context;
            radio.ButtonTintList = Checked(Kp2aTheme.C(ctx, ThemeSlot.RadioOn), Kp2aTheme.C(ctx, ThemeSlot.RadioOff));
            radio.SetTextColor(SkPills.Stateful(Kp2aTheme.C(ctx, ThemeSlot.CheckLabel)));
        }

        /// <summary>
        /// The check boxes that choose entries of a list (character sets of the password generator,
        /// the fields a search looks in, the queries to disable). Every other check box of the app
        /// is a setting and is drawn as a switch.
        /// </summary>
        public static bool IsSelectionMark(int id) =>
            id == Resource.Id.cb_uppercase || id == Resource.Id.cb_lowercase || id == Resource.Id.cb_digits ||
            id == Resource.Id.cb_minus || id == Resource.Id.cb_underline || id == Resource.Id.cb_space ||
            id == Resource.Id.cb_specials || id == Resource.Id.cb_specials_extended || id == Resource.Id.cb_brackets ||
            id == Resource.Id.cbSearchInTitle || id == Resource.Id.cbSearchInUrl || id == Resource.Id.cbSearchInUsername ||
            id == Resource.Id.cbSearchInPassword || id == Resource.Id.cbSearchInNotes ||
            id == Resource.Id.cbSearchInOtherStrings || id == Resource.Id.cbSearchInTags ||
            id == Resource.Id.cbSearchInGroupName || id == Resource.Id.disabled_query_checkbox;
    }
}
