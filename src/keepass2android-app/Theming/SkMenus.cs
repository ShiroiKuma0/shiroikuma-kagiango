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
using Android.Content;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Runtime;
using Android.Util;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.View.Menu;

namespace keepass2android.Theming
{
    /// <summary>
    /// What a row does, told by the colour of its icon (black-yellow-theme skill, "Menus"): the
    /// same colour means the same thing in every 白い熊 app. Each is a settable role.
    /// </summary>
    public enum IconRole
    {
        View,       // views, searches, opens a page, settings — the accent
        Connect,    // synchronises, opens a database or a link, saves, resets — heavy green
        Message,    // writes, edits — heavy blue
        Contact,    // is about an entry or a group — light blue
        Share,      // copies, moves, exports — orange
        Block,      // locks, hides, keeps secret, cancels — rose
        Delete      // deletes, removes — red
    }

    public static class SkIconRoles
    {
        public static ThemeSlot Slot(IconRole role)
        {
            switch (role)
            {
                case IconRole.Connect: return ThemeSlot.MenuIconConnect;
                case IconRole.Message: return ThemeSlot.MenuIconMessage;
                case IconRole.Contact: return ThemeSlot.MenuIconContact;
                case IconRole.Share: return ThemeSlot.MenuIconShare;
                case IconRole.Block: return ThemeSlot.MenuIconBlock;
                case IconRole.Delete: return ThemeSlot.MenuIconDelete;
                default: return ThemeSlot.MenuIconView;
            }
        }

        public static Color Color(Context ctx, IconRole role) => Kp2aTheme.C(ctx, Slot(role));

        /// <summary>A drawable resource, tinted by role, sized square.</summary>
        public static Drawable Icon(Context ctx, int drawableRes, IconRole role, int sizePx)
        {
            Drawable d = AndroidX.Core.Content.ContextCompat.GetDrawable(ctx, drawableRes)?.Mutate();
            if (d == null)
                return null;
            d.SetTint(Color(ctx, role).ToArgb());
            d.SetBounds(0, 0, sizePx, sizePx);
            return d;
        }
    }

    /// <summary>Which menu item gets which icon, role, › or red — menu items carry no such flags.</summary>
    public static class SkMenuPills
    {
        /// <summary>
        /// Menus built in code have no item ids of their own, so they say what a row does through
        /// its GROUP id: RoleGroup + the role, plus OpensFlag when the row opens something.
        /// </summary>
        public const int RoleGroup = 0x5C00;
        public const int OpensFlag = 0x10;

        public static int Group(IconRole role, bool opens = false) => RoleGroup + (int)role + (opens ? OpensFlag : 0);

        private sealed class Entry
        {
            public int Icon;
            public IconRole Role;
            public bool Opens;
        }

        private static Dictionary<int, Entry> _table;

        private static Dictionary<int, Entry> Table()
        {
            if (_table != null)
                return _table;
            var t = new Dictionary<int, Entry>();
            void Add(int id, int icon, IconRole role, bool opens = false) =>
                t[id] = new Entry { Icon = icon, Role = role, Opens = opens };
            Add(Resource.Id.menu_lock, Resource.Drawable.baseline_lock_24, IconRole.Block);
            Add(Resource.Id.menu_toggle_pass, Resource.Drawable.baseline_visibility_24, IconRole.Block);
            Add(Resource.Id.menu_delete, Resource.Drawable.baseline_delete_24, IconRole.Delete);
            Add(Resource.Id.menu_move, Resource.Drawable.baseline_content_cut_24, IconRole.Share, true);
            Add(Resource.Id.menu_copy, Resource.Drawable.baseline_content_copy_24, IconRole.Share);
            Add(Resource.Id.menu_edit, Resource.Drawable.baseline_edit_24, IconRole.Message, true);
            Add(Resource.Id.menu_navigate, Resource.Drawable.baseline_navigate_to_folder_24, IconRole.Contact, true);
            Add(Resource.Id.menu_save, Resource.Drawable.baseline_save_24, IconRole.Connect);
            Add(Resource.Id.menu_cancel, Resource.Drawable.baseline_close_24, IconRole.Block);
            Add(Resource.Id.menu_show_all, Resource.Drawable.baseline_visibility_24, IconRole.View);
            Add(Resource.Id.menu_about, Resource.Drawable.baseline_info_24, IconRole.View, true);
            Add(Resource.Id.menu_app_settings, Resource.Drawable.baseline_settings_24, IconRole.View, true);
            Add(Resource.Id.menu_shiroikuma_ui, Resource.Drawable.baseline_image_24, IconRole.View, true);
            Add(Resource.Id.menu_search, Resource.Drawable.baseline_search_24, IconRole.View);
            Add(Resource.Id.menu_search_dummy, Resource.Drawable.baseline_search_24, IconRole.View);
            Add(Resource.Id.menu_search_advanced, Resource.Drawable.baseline_search_24, IconRole.View, true);
            Add(Resource.Id.menu_sync, Resource.Drawable.baseline_sync_24, IconRole.Connect);
            Add(Resource.Id.menu_work_offline, Resource.Drawable.baseline_close_24, IconRole.Block);
            Add(Resource.Id.menu_work_online, Resource.Drawable.baseline_sync_24, IconRole.Connect);
            Add(Resource.Id.menu_sort, Resource.Drawable.baseline_sort_24, IconRole.View, true);
            Add(Resource.Id.menu_open_other_db, Resource.Drawable.baseline_folder_open_24, IconRole.Connect, true);
            Add(Resource.Id.menu_donate, Resource.Drawable.baseline_favorite_24, IconRole.View, true);
            Add(Resource.Id.action_search, Resource.Drawable.baseline_search_24, IconRole.View);
            return _table = t;
        }

        private static bool InRoleGroup(IMenuItem item) => (item.GroupId & 0xFF00) == RoleGroup;

        public static IconRole Role(Context ctx, IMenuItem item)
        {
            if (InRoleGroup(item))
                return (IconRole)(item.GroupId & 0x0F);
            if (Table().TryGetValue(item.ItemId, out var e))
                return e.Role;
            return SkPills.IsDeleteLabel(ctx, item.TitleFormatted?.ToString()) ? IconRole.Delete : IconRole.View;
        }

        public static bool Opens(IMenuItem item)
        {
            if (item.HasSubMenu)
                return true;
            if (InRoleGroup(item))
                return (item.GroupId & OpensFlag) != 0;
            if (Table().TryGetValue(item.ItemId, out var e) && e.Opens)
                return true;
            string title = item.TitleFormatted?.ToString()?.Trim();
            return title != null && (title.EndsWith("…") || title.EndsWith("..."));
        }

        /// <summary>The icon an item is missing; every action row has one.</summary>
        public static int FallbackIcon(IMenuItem item) =>
            Table().TryGetValue(item.ItemId, out var e) ? e.Icon : Resource.Drawable.baseline_more_horiz_24;

        /// <summary>The disabled title line a menu may open with: plain text, unframed.</summary>
        public static bool IsHeader(IMenuItem item) => !item.IsEnabled && item.Icon == null && item.ItemId == 0;

        /// <summary>
        /// Shows a popup menu so that it never scrolls while the screen has room: a stock popup is
        /// given only the larger of the room above and the room below its anchor, so it is shifted
        /// up by what is missing below. Icons are always shown.
        /// </summary>
        public static void Show(AndroidX.AppCompat.Widget.PopupMenu popup, View anchor)
        {
            try
            {
                Context ctx = anchor.Context;
                var builder = (MenuBuilder)popup.Menu;
                var helper = new MenuPopupHelper(ctx, builder, anchor);
                helper.SetForceShowIcon(true);

                float d = ctx.Resources.DisplayMetrics.Density;
                int rows = 0;
                for (int i = 0; i < builder.Size(); i++)
                    if (builder.GetItem(i).IsVisible)
                        rows++;
                int needed = (int)(rows * 54 * d + 24 * d);   // a pill row and its margins; too large only moves the menu up a little
                var location = new int[2];
                anchor.GetLocationOnScreen(location);
                int screen = ctx.Resources.DisplayMetrics.HeightPixels;
                int below = screen - (location[1] + anchor.Height);
                int shift = 0;
                if (needed > below)
                    shift = -Math.Min(needed - below, Math.Max(0, location[1] + anchor.Height - (int)(32 * d)));
                helper.Show(0, shift);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: popup shift failed: " + e);
                popup.Show();
            }
        }
    }

    /// <summary>
    /// The row of every popup menu (black-yellow-theme skill, "Menus"): a menu must show which lines
    /// can be pressed, so
    /// - an action row is an outlined pill spanning the menu, 1.25 dp, its icon inside at the left,
    ///   coloured by what the row does, and a › at the right when it opens something;
    /// - a row that deletes lends its red to frame, icon and label; a disabled one is at 38 %;
    /// - a checkable row stays plain, 36 dp tall, with the outlined switch — never a checkbox;
    /// - the group divider is a clear 1 dp line in the darker accent, as wide as the pills.
    /// It is swapped in through the app copies of abc_popup_menu_item_layout and
    /// abc_cascading_menu_item_layout, so popup menus, submenus and the toolbar overflow all use it.
    /// </summary>
    [Register("shiroikuma/kagiango/theming/SkPillMenuItemView")]
    public class SkPillMenuItemView : ListMenuItemView
    {
        private const int PillMarginDp = 3;
        private const int ToggleHeightDp = 36;

        private LinearLayout _content;
        private TextView _title;
        private ImageView _arrow;
        private int _padStart, _padTop, _padEnd, _padBottom, _contentHeight;
        private bool _ready;

        public SkPillMenuItemView(Context context, IAttributeSet attrs) : base(context, attrs)
        {
        }

        public SkPillMenuItemView(Context context, IAttributeSet attrs, int defStyleAttr) : base(context, attrs, defStyleAttr)
        {
        }

        protected SkPillMenuItemView(IntPtr javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        private int Dp(float dp) => SkPills.Px(Context, dp);

        protected override void OnFinishInflate()
        {
            base.OnFinishInflate();
            try
            {
                _content = FindViewById<LinearLayout>(Resource.Id.content);
                _title = FindViewById<TextView>(Resource.Id.title);
                _arrow = FindViewById<ImageView>(Resource.Id.submenuarrow);
                _ready = _content != null && _title != null;
                if (!_ready)
                    return;
                _padStart = _content.PaddingStart;
                _padTop = _content.PaddingTop;
                _padEnd = _content.PaddingEnd;
                _padBottom = _content.PaddingBottom;
                _contentHeight = _content.LayoutParameters.Height;

                View divider = FindViewById(Resource.Id.group_divider);
                if (divider != null)
                {
                    divider.SetBackgroundColor(Kp2aTheme.C(Context, ThemeSlot.MenuDivider));
                    if (divider.LayoutParameters is MarginLayoutParams dlp)
                    {
                        dlp.LeftMargin = Dp(8);
                        dlp.RightMargin = Dp(8);
                        dlp.Height = Dp(1);
                        divider.LayoutParameters = dlp;
                    }
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: menu row inflate failed: " + e);
                _ready = false;
            }
        }

        public override void Initialize(MenuItemImpl itemData, int menuType)
        {
            try
            {
                // every action row has an icon, and every row keeps the icon column
                SetForceShowIcon(true);
                if (itemData != null && itemData.Icon == null && !SkMenuPills.IsHeader(itemData))
                    itemData.SetIcon(SkMenuPills.FallbackIcon(itemData));
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: menu icon failed: " + e);
            }
            base.Initialize(itemData, menuType);
            if (!_ready || itemData == null)
                return;
            try
            {
                Style(itemData);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: menu row failed: " + e);
            }
        }

        protected override void OnAttachedToWindow()
        {
            base.OnAttachedToWindow();
            try
            {
                // the pill carries the ripple; the list's rectangular press highlight would paint
                // over its round ends
                if (Parent is AbsListView list)
                {
                    if (!(list.Selector is ColorDrawable))
                        list.Selector = new ColorDrawable(Color.Transparent);
                    list.SetPadding(0, Dp(4), 0, Dp(4));
                    list.SetClipToPadding(false);
                    // the popup's own panel: the menu ground with the menu frame round it
                    View top = list;
                    while (top.Parent is View parent)
                        top = parent;
                    var panel = SkPills.Panel(Context, Kp2aTheme.C(Context, ThemeSlot.MenuGround),
                        Kp2aTheme.C(Context, ThemeSlot.MenuFrame), 12, 1.5f);
                    for (View v = list; v != null; v = v.Parent as View)
                    {
                        if (v.Background != null && !(v.Background is ColorDrawable && v == list))
                        {
                            v.Background = panel;
                            v.ClipToOutline = true;
                            break;
                        }
                        if (v == top)
                        {
                            v.Background = panel;
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: menu panel failed: " + e);
            }
        }

        private void Style(MenuItemImpl item)
        {
            Context ctx = Context;
            bool checkable = item.IsCheckable;
            bool header = SkMenuPills.IsHeader(item);
            bool pill = !checkable && !header;
            IconRole role = SkMenuPills.Role(ctx, item);
            bool destructive = pill && role == IconRole.Delete;

            Color frame = Kp2aTheme.C(ctx, destructive ? ThemeSlot.MenuIconDelete : ThemeSlot.MenuRowFrame);
            Color label = Kp2aTheme.C(ctx, destructive ? ThemeSlot.MenuIconDelete : ThemeSlot.MenuLabel);
            Color icon = SkIconRoles.Color(ctx, role);
            if (!item.IsEnabled && !header)
            {
                frame = Kp2aTheme.Faded(frame, SkPills.DisabledPercent);
                label = Kp2aTheme.Faded(label, SkPills.DisabledPercent);
                icon = Kp2aTheme.Faded(icon, SkPills.DisabledPercent);
            }

            if (_content.LayoutParameters is MarginLayoutParams lp)
            {
                int h = Dp(8);
                int v = pill ? Dp(PillMarginDp) : 0;
                int height = checkable ? Dp(ToggleHeightDp) : _contentHeight;
                if (lp.LeftMargin != h || lp.TopMargin != v || lp.RightMargin != h || lp.BottomMargin != v || lp.Height != height)
                {
                    lp.Height = height;
                    lp.SetMargins(h, v, h, v);
                    _content.LayoutParameters = lp;
                }
            }
            _content.Background = pill ? SkPills.Pill(ctx, frame, Color.Transparent, false) : null;
            // the switch of a checkable row ends where the pills end
            _content.SetPaddingRelative(_padStart, _padTop, checkable ? 0 : _padEnd, _padBottom);
            _title.SetTextColor(label);
            _title.SetTypeface(Typeface.Create(_title.Typeface, TypefaceStyle.Normal), TypefaceStyle.Normal);
            Kp2aTheme.ApplyFont(_title, ThemeColors.AppFontKey, ctx);

            if (_arrow != null)
            {
                bool opens = pill && SkMenuPills.Opens(item);
                if (opens)
                {
                    Drawable chevron = AndroidX.Core.Content.ContextCompat.GetDrawable(ctx, Resource.Drawable.baseline_keyboard_arrow_right_24)?.Mutate();
                    chevron?.SetTint(frame.ToArgb());   // the › stays in the row's own colour, not the icon's
                    _arrow.SetImageDrawable(chevron);
                    _arrow.ImageTintList = null;
                }
                _arrow.Visibility = opens ? ViewStates.Visible : ViewStates.Gone;
            }

            for (int i = 0; i < _content.ChildCount; i++)
            {
                View child = _content.GetChildAt(i);
                if (child is CheckBox box)
                {
                    if (box.Tag == null)
                    {
                        box.SetButtonDrawable(new SkSwitchDrawable(ctx, compact: true));
                        box.ButtonTintList = null;
                        box.Background = null;
                        if (box.LayoutParameters is MarginLayoutParams clp)
                        {
                            clp.MarginStart = Dp(8);   // a long label stops short of the switch
                            box.LayoutParameters = clp;
                        }
                        box.Tag = "sk";
                    }
                }
                else if (child is RadioButton radio)
                {
                    SkSwitches.AsRadioMark(radio);
                }
                else if (child.Id == Resource.Id.icon && child is ImageView image)
                {
                    if (image.LayoutParameters is MarginLayoutParams ilp && ilp.TopMargin != Dp(2))
                    {
                        // clear of the round end of the pill
                        ilp.MarginStart = Dp(14);
                        ilp.MarginEnd = -Dp(6);
                        ilp.TopMargin = Dp(2);
                        ilp.BottomMargin = Dp(2);
                        image.LayoutParameters = ilp;
                    }
                    // coloured by what its row does, also when the item brought the icon itself
                    image.ImageTintList = ColorStateList.ValueOf(icon);
                }
            }
        }
    }
}
