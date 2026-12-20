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
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Preferences;
using Android.Text;
using Android.Text.Style;
using Android.Views;
using Android.Widget;
using Google.Android.Material.Dialog;
using SearchView = AndroidX.AppCompat.Widget.SearchView;

namespace keepass2android.Theming
{
    /// <summary>One filter: a chip in the fold-under, a token in the row while it is not at its default.</summary>
    public sealed class SkFilterItem
    {
        public string Key;
        public string Label;
        public int IconRes;
        /// <summary>What it is when nothing was chosen. A token shows only while it differs from this.</summary>
        public bool Default;
        public Func<bool> IsOn;
        public Action<bool> Set;
        /// <summary>What the chip does, said when it is held and let go.</summary>
        public string Explain;

        public bool Deviates => IsOn() != Default;
    }

    /// <summary>One line of the fold-under: a heading and its chips.</summary>
    public sealed class SkFilterGroup
    {
        public string Key;
        public string Title;
        public int IconRes;
        public ThemeSlot Colour;
        /// <summary>One of its items is on at a time (a sort order); switching the chosen one off chooses the default.</summary>
        public bool Exclusive;
        /// <summary>Not a line of the fold-under: its items appear only as tokens while they are on (search modes).</summary>
        public bool Hidden;
        /// <summary>Stays the last line whatever is dragged ("Sort by").</summary>
        public bool FixedLast;
        public List<SkFilterItem> Items = new List<SkFilterItem>();
    }

    /// <summary>
    /// The measures of the filter look, as roles of the UI page's section "Filters": the frames off
    /// and on, the glow, the badge and the fold-under's corner. Stored under "theme_ui_measure_" in
    /// hundredths, so that they travel in the export with the colours; nothing stored = the default.
    /// No share bar in this app, so no bar height and no dimming.
    /// </summary>
    public static class SkFilterMeasures
    {
        public sealed class Measure
        {
            public string Key;
            public int LabelRes;
            public float Default;
            public float[] Choices;
            public string Unit;
        }

        public static readonly Measure FrameOff = new Measure
        {
            Key = "filter_frame_off", LabelRes = Resource.String.sk_measure_filter_frame_off,
            Default = SkPills.RegularStrokeDp, Choices = new[] { 0.75f, 1f, 1.25f, 1.5f, 2f }, Unit = "dp"
        };

        public static readonly Measure FrameOn = new Measure
        {
            Key = "filter_frame_on", LabelRes = Resource.String.sk_measure_filter_frame_on,
            Default = SkPills.MainStrokeDp, Choices = new[] { 2f, 2.5f, 3f, 3.5f, 4f }, Unit = "dp"
        };

        public static readonly Measure GlowWidth = new Measure
        {
            Key = "filter_glow_width", LabelRes = Resource.String.sk_measure_filter_glow_width,
            Default = 3f, Choices = new[] { 0f, 1.5f, 3f, 4.5f, 6f }, Unit = "dp"
        };

        public static readonly Measure GlowStrength = new Measure
        {
            Key = "filter_glow_strength", LabelRes = Resource.String.sk_measure_filter_glow_strength,
            Default = 100f, Choices = new[] { 50f, 75f, 100f, 150f, 200f }, Unit = "%"
        };

        public static readonly Measure BadgeSize = new Measure
        {
            Key = "filter_badge_size", LabelRes = Resource.String.sk_measure_filter_badge_size,
            Default = 16f, Choices = new[] { 12f, 14f, 16f, 18f, 20f, 24f }, Unit = "dp"
        };

        public static readonly Measure BadgeText = new Measure
        {
            Key = "filter_badge_text", LabelRes = Resource.String.sk_measure_filter_badge_text,
            Default = 10f, Choices = new[] { 8f, 9f, 10f, 11f, 12f, 14f }, Unit = "sp"
        };

        public static readonly Measure PanelRadius = new Measure
        {
            Key = "filter_panel_radius", LabelRes = Resource.String.sk_measure_filter_panel_radius,
            Default = 14f, Choices = new[] { 0f, 8f, 10f, 14f, 18f, 24f }, Unit = "dp"
        };

        public static readonly Measure[] All = { FrameOff, FrameOn, GlowWidth, GlowStrength, BadgeSize, BadgeText, PanelRadius };

        private static string PrefKey(Measure m) => "theme_ui_measure_" + m.Key;

        public static float Get(Context ctx, Measure m)
        {
            var prefs = PreferenceManager.GetDefaultSharedPreferences(ctx);
            int stored = prefs.GetInt(PrefKey(m), int.MinValue);
            return stored == int.MinValue ? m.Default : stored / 100f;
        }

        public static bool IsSet(Context ctx, Measure m) =>
            PreferenceManager.GetDefaultSharedPreferences(ctx).Contains(PrefKey(m));

        /// <summary>Stores a value, or with null takes it away (the default). Open screens are built again on resume.</summary>
        public static void Set(Context ctx, Measure m, float? value)
        {
            var edit = PreferenceManager.GetDefaultSharedPreferences(ctx).Edit();
            if (value.HasValue)
                edit.PutInt(PrefKey(m), (int)Math.Round(value.Value * 100f));
            else
                edit.Remove(PrefKey(m));
            edit.Apply();
            SkPalette.Changed();
        }

        public static string Format(Measure m, float value) =>
            value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + (m.Unit == "%" ? " %" : " " + m.Unit);
    }

    /// <summary>
    /// The filter look of the black-yellow theme (skill, "Filters — one look for every list that is
    /// narrowed"), as far as it has a meaning in this app: the search field that is always there,
    /// with the count, the ✕ that clears every filter and the ⋮; the filter row with what is on as
    /// tokens (the pinned filters while nothing is on) and the fold button with its number; and the
    /// fold-under, one line per group, in two sizes. No share bar — the entries do not fall into
    /// exclusive states — and no 族, as no screen lists apps.
    /// </summary>
    public sealed class SkFilterHead
    {
        private const string PrefPrefix = "theme_ui_filter_";

        private readonly Activity _act;
        private readonly LinearLayout _root;
        private readonly string _screen;
        private readonly List<SkFilterGroup> _groups;
        private readonly string[] _defaultPins;
        private readonly Action _onChanged;
        private readonly Action<View> _onOverflow;
        private readonly ISharedPreferences _prefs;

        private SearchView _search;
        private TextView _count;
        private ImageView _clearAll;
        private LinearLayout _rowChips;
        private ImageView _foldIcon;
        private TextView _badge;
        private LinearLayout _panel;
        private LinearLayout _lines;
        private TextView _emptyNote;
        private AbsListView _list;
        private bool _settingText;
        private int _found = -1, _total = -1;

        public SearchView SearchView => _search;
        public bool SettingText => _settingText;

        public SkFilterHead(Activity act, LinearLayout root, string screen, List<SkFilterGroup> groups,
            string[] defaultPins, Action onChanged, Action<View> onOverflow)
        {
            _act = act;
            _root = root;
            _screen = screen;
            _groups = groups;
            _defaultPins = defaultPins ?? new string[0];
            _onChanged = onChanged;
            _onOverflow = onOverflow;
            _prefs = PreferenceManager.GetDefaultSharedPreferences(act);
            BuildHead();
            Refresh();
        }

        // --- what is remembered, per screen -------------------------------------------------------

        private string Key(string name) => PrefPrefix + _screen + "_" + name;

        private bool Open
        {
            get => _prefs.GetBoolean(Key("open"), false);
            set => _prefs.Edit().PutBoolean(Key("open"), value).Apply();
        }

        private bool ShowAll
        {
            get => _prefs.GetBoolean(Key("all"), false);
            set => _prefs.Edit().PutBoolean(Key("all"), value).Apply();
        }

        private List<string> GetList(string name, IEnumerable<string> fallback)
        {
            string stored = _prefs.GetString(Key(name), null);
            if (stored == null)
                return fallback.ToList();
            return stored.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        }

        private void SetList(string name, IEnumerable<string> keys) =>
            _prefs.Edit().PutString(Key(name), string.Join(",", keys)).Apply();

        /// <summary>"Reset filter order" of the UI page: the order of chips and lines and the pins, on every screen.</summary>
        public static void ResetOrder(Context ctx)
        {
            var prefs = PreferenceManager.GetDefaultSharedPreferences(ctx);
            var edit = prefs.Edit();
            foreach (string key in prefs.All.Keys)
                if (key.StartsWith(PrefPrefix) && (key.Contains("_order_") || key.EndsWith("_pins") || key.EndsWith("_groups")))
                    edit.Remove(key);
            edit.Apply();
        }

        private IEnumerable<SkFilterItem> AllItems => _groups.SelectMany(g => g.Items);

        private SkFilterGroup GroupOf(SkFilterItem item) => _groups.First(g => g.Items.Contains(item));

        private List<SkFilterItem> Ordered(SkFilterGroup group)
        {
            var order = GetList("order_" + group.Key, group.Items.Select(i => i.Key));
            return group.Items.OrderBy(i =>
            {
                int at = order.IndexOf(i.Key);
                return at < 0 ? int.MaxValue : at;
            }).ToList();
        }

        private List<SkFilterGroup> OrderedGroups()
        {
            var visible = _groups.Where(g => !g.Hidden).ToList();
            var order = GetList("groups", visible.Select(g => g.Key));
            return visible.OrderBy(g => g.FixedLast ? 1 : 0).ThenBy(g =>
            {
                int at = order.IndexOf(g.Key);
                return at < 0 ? int.MaxValue : at;
            }).ToList();
        }

        private List<SkFilterItem> Pinned()
        {
            var pins = GetList("pins", _defaultPins);
            return pins.Select(k => AllItems.FirstOrDefault(i => i.Key == k)).Where(i => i != null).ToList();
        }

        // --- measures and colours -----------------------------------------------------------------

        private int Dp(float dp) => SkPills.Px(_act, dp);

        private Color C(ThemeSlot slot) => Kp2aTheme.C(_act, slot);

        private Drawable Icon(int res, Color colour, float sizeDp)
        {
            Drawable d = AndroidX.Core.Content.ContextCompat.GetDrawable(_act, res)?.Mutate();
            if (d == null)
                return null;
            d.SetTint(colour.ToArgb());
            d.SetBounds(0, 0, Dp(sizeDp), Dp(sizeDp));
            return d;
        }

        private View Find(View parent, string idName)
        {
            int id = _act.Resources.GetIdentifier(idName, "id", _act.PackageName);
            return id == 0 ? null : parent.FindViewById(id);
        }

        // --- building -----------------------------------------------------------------------------

        private void BuildHead()
        {
            _root.RemoveAllViews();
            _root.Orientation = Orientation.Vertical;
            _root.SetBackgroundColor(C(ThemeSlot.FilterHeadGround));
            // The head takes the first focus, so that the search field does not open the screen with a cursor.
            _root.Focusable = true;
            _root.FocusableInTouchMode = true;

            BuildField();
            BuildRow();
            BuildPanel();

            _emptyNote = new TextView(_act);
            _emptyNote.SetText(Resource.String.no_results);
            _emptyNote.SetTextSize(Android.Util.ComplexUnitType.Sp, 15);
            _emptyNote.SetTextColor(C(ThemeSlot.FilterHelp));
            _emptyNote.SetPadding(Dp(16), Dp(10), Dp(16), Dp(10));
            _emptyNote.Visibility = ViewStates.Gone;
            _root.AddView(_emptyNote, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        }

        private void BuildField()
        {
            var field = new LinearLayout(_act) { Orientation = Orientation.Horizontal };
            field.SetGravity(GravityFlags.CenterVertical);
            field.Background = SkPills.Panel(_act, C(ThemeSlot.FieldGround), C(ThemeSlot.FieldFrame), 100, SkPills.RegularStrokeDp);
            field.SetPadding(Dp(4), 0, Dp(6), 0);
            field.SetMinimumHeight(Dp(46));

            _search = new SearchView(_act);
            _search.SetIconifiedByDefault(false);
            _search.QueryHint = _act.GetString(Resource.String.menu_search);
            _search.MaxWidth = int.MaxValue;
            StyleSearchView();
            field.AddView(_search, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

            _count = new TextView(_act);
            _count.SetTextSize(Android.Util.ComplexUnitType.Sp, 14);
            _count.SetSingleLine(true);
            _count.SetPadding(Dp(4), 0, Dp(6), 0);
            _count.Visibility = ViewStates.Gone;
            field.AddView(_count, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));

            Color clear = C(ThemeSlot.FilterClear);
            _clearAll = new ImageView(_act);
            _clearAll.SetImageDrawable(new RotatedDrawable(Icon(Resource.Drawable.baseline_close_24, clear, 16), 0));
            _clearAll.SetScaleType(ImageView.ScaleType.Center);
            _clearAll.Background = SkPills.Ring(_act, clear, Color.Transparent, SkPills.RegularStrokeDp);
            _clearAll.ContentDescription = _act.GetString(Resource.String.sk_filter_clear);
            _clearAll.Click += (s, e) => ClearAll();
            _clearAll.Visibility = ViewStates.Gone;
            var clearParams = new LinearLayout.LayoutParams(Dp(28), Dp(28));
            clearParams.RightMargin = Dp(8);
            field.AddView(_clearAll, clearParams);

            Color frame = C(ThemeSlot.FilterFoldFrame);
            var overflow = new ImageView(_act);
            overflow.SetImageDrawable(new RotatedDrawable(Icon(Resource.Drawable.baseline_more_vert_24, frame, 20), 0));
            overflow.SetScaleType(ImageView.ScaleType.Center);
            overflow.Background = SkPills.Ring(_act, frame, Color.Transparent, SkPills.RegularStrokeDp);
            overflow.ContentDescription = _act.GetString(Resource.String.sk_filter_more);
            overflow.Click += (s, e) => _onOverflow?.Invoke(overflow);
            field.AddView(overflow, new LinearLayout.LayoutParams(Dp(34), Dp(34)));

            var fieldParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            fieldParams.SetMargins(Dp(8), Dp(2), Dp(8), Dp(4));
            _root.AddView(field, fieldParams);
        }

        /// <summary>The search field's own parts, from their roles: no underline, the field's ink, hint and icons.</summary>
        private void StyleSearchView()
        {
            try
            {
                Find(_search, "search_plate")?.SetBackgroundColor(Color.Transparent);
                Find(_search, "submit_area")?.SetBackgroundColor(Color.Transparent);
                Color ink = C(ThemeSlot.FieldText);
                if (Find(_search, "search_src_text") is EditText text)
                {
                    text.SetBackgroundColor(Color.Transparent);
                    text.SetTextColor(ink);
                    text.SetHintTextColor(C(ThemeSlot.FieldHint));
                    text.SetTextSize(Android.Util.ComplexUnitType.Sp, 16);
                    Kp2aTheme.ApplyFont(text, ThemeColors.AppFontKey, _act);
                }
                foreach (string id in new[] { "search_mag_icon", "search_close_btn", "search_button", "search_go_btn", "search_voice_btn" })
                    if (Find(_search, id) is ImageView image)
                        image.SetColorFilter(ink, PorterDuff.Mode.SrcIn);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: search field styling failed: " + e);
            }
        }

        private void BuildRow()
        {
            var row = new LinearLayout(_act) { Orientation = Orientation.Horizontal };
            row.SetGravity(GravityFlags.CenterVertical);

            var scroll = new HorizontalScrollView(_act) { HorizontalScrollBarEnabled = false };
            _rowChips = new LinearLayout(_act) { Orientation = Orientation.Horizontal };
            _rowChips.SetGravity(GravityFlags.CenterVertical);
            _rowChips.SetMinimumHeight(Dp(40));
            _rowChips.SetOnDragListener(new DragListener(this, Target.Row, null));
            scroll.AddView(_rowChips, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
            scroll.FillViewport = true;
            row.AddView(scroll, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

            var fold = new FrameLayout(_act);
            _foldIcon = new ImageView(_act);
            _foldIcon.SetScaleType(ImageView.ScaleType.Center);
            var iconParams = new FrameLayout.LayoutParams(Dp(34), Dp(34), GravityFlags.Center);
            fold.AddView(_foldIcon, iconParams);
            _badge = new TextView(_act);
            _badge.SetTextSize(Android.Util.ComplexUnitType.Sp, SkFilterMeasures.Get(_act, SkFilterMeasures.BadgeText));
            _badge.SetIncludeFontPadding(false);
            _badge.SetTypeface(Typeface.DefaultBold, TypefaceStyle.Bold);
            _badge.Gravity = GravityFlags.Center;
            _badge.SetTextColor(C(ThemeSlot.FilterBadgeText));
            var badgeGround = new GradientDrawable();
            badgeGround.SetShape(ShapeType.Oval);
            badgeGround.SetColor(C(ThemeSlot.FilterBadgeGround));
            _badge.Background = badgeGround;
            float badge = SkFilterMeasures.Get(_act, SkFilterMeasures.BadgeSize);
            fold.AddView(_badge, new FrameLayout.LayoutParams(Dp(badge), Dp(badge), GravityFlags.Top | GravityFlags.Right));
            fold.ContentDescription = _act.GetString(Resource.String.sk_filter_fold);
            fold.Click += (s, e) =>
            {
                Open = !Open;
                Refresh();
            };
            row.AddView(fold, new LinearLayout.LayoutParams(Dp(44), Dp(44)));

            var rowParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            rowParams.SetMargins(Dp(8), 0, Dp(8), Dp(2));
            _root.AddView(row, rowParams);
        }

        private void BuildPanel()
        {
            _panel = new LinearLayout(_act) { Orientation = Orientation.Vertical };
            _panel.Background = SkPills.Panel(_act, C(ThemeSlot.FilterPanelGround), C(ThemeSlot.FilterPanelFrame),
                SkFilterMeasures.Get(_act, SkFilterMeasures.PanelRadius), SkFilterMeasures.Get(_act, SkFilterMeasures.FrameOff));
            _panel.SetPadding(Dp(8), Dp(6), Dp(8), Dp(6));

            _lines = new LinearLayout(_act) { Orientation = Orientation.Vertical };
            _lines.SetOnDragListener(new DragListener(this, Target.Lines, null));
            _panel.AddView(_lines, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

            var divider = new View(_act);
            divider.SetBackgroundColor(Kp2aTheme.Faded(C(ThemeSlot.FilterPanelFrame), 45));
            var dividerParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Math.Max(1, Dp(0.75f)));
            dividerParams.SetMargins(Dp(4), Dp(4), Dp(4), Dp(6));
            _panel.AddView(divider, dividerParams);

            var foot = new LinearLayout(_act) { Orientation = Orientation.Horizontal };
            foot.SetGravity(GravityFlags.CenterVertical);
            foot.Tag = "foot";
            _panel.AddView(foot, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));

            var panelParams = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            panelParams.SetMargins(Dp(8), Dp(2), Dp(8), Dp(6));
            _root.AddView(_panel, panelParams);
        }

        /// <summary>A small action pill of the fold-under's foot: thin frame, icon, label.</summary>
        private TextView FootPill(int iconRes, float rotation, int labelRes, Action onClick)
        {
            Color frame = C(ThemeSlot.FilterFoldFrame);
            var pill = new TextView(_act);
            pill.SetText(labelRes);
            pill.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
            pill.SetTextColor(C(ThemeSlot.FilterChipText));
            pill.SetSingleLine(true);
            pill.Gravity = GravityFlags.CenterVertical;
            pill.SetPadding(Dp(10), Dp(5), Dp(12), Dp(5));
            pill.Background = SkPills.Pill(_act, frame, Color.Transparent, false);
            Drawable icon = Icon(iconRes, frame, 16);
            if (icon != null && rotation != 0)
                icon = new RotatedDrawable(icon, rotation);
            pill.SetCompoundDrawables(icon, null, null, null);
            pill.CompoundDrawablePadding = Dp(4);
            pill.Click += (s, e) => onClick();
            return pill;
        }

        // --- refreshing ---------------------------------------------------------------------------

        /// <summary>Draws the row and the fold-under again from what is on, pinned and remembered.</summary>
        public void Refresh()
        {
            int on = AllItems.Count(i => i.Deviates);

            // The row: what is on, as tokens; while nothing is on, the pinned filters as thin chips.
            _rowChips.RemoveAllViews();
            if (on > 0)
            {
                foreach (var group in _groups)
                    foreach (var item in Ordered(group).Where(i => i.Deviates))
                        _rowChips.AddView(MakeChip(item, group, Kind.Token), ChipParams());
            }
            else
            {
                var pinned = Pinned();
                if (pinned.Count == 0)
                {
                    var none = new TextView(_act);
                    none.SetText(Resource.String.sk_filter_none);
                    none.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
                    none.SetTextColor(C(ThemeSlot.FilterHelp));
                    none.SetPadding(Dp(8), 0, Dp(8), 0);
                    _rowChips.AddView(none, ChipParams());
                }
                foreach (var item in pinned)
                    _rowChips.AddView(MakeChip(item, GroupOf(item), Kind.Pinned), ChipParams());
            }

            bool open = Open;
            Color fold = C(ThemeSlot.FilterFoldFrame);
            Drawable chevron = Icon(Resource.Drawable.baseline_keyboard_arrow_right_24, fold, 22);
            _foldIcon.SetImageDrawable(chevron == null ? null : new RotatedDrawable(chevron, open ? -90 : 90));
            _foldIcon.Background = new SkChipDrawable(_act, fold, open, oval: true);
            _badge.Text = on.ToString();
            _badge.Visibility = on > 0 ? ViewStates.Visible : ViewStates.Gone;
            _clearAll.Visibility = on > 0 ? ViewStates.Visible : ViewStates.Gone;

            BuildLines();
            UpdatePanelVisibility();
            ShowCount();
        }

        private LinearLayout.LayoutParams ChipParams()
        {
            var p = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
            p.RightMargin = Dp(4);
            return p;
        }

        private void BuildLines()
        {
            _lines.RemoveAllViews();
            bool all = ShowAll;
            foreach (var group in OrderedGroups())
            {
                var line = new LinearLayout(_act) { Orientation = Orientation.Horizontal };
                line.Tag = group.Key;
                line.SetPadding(0, Dp(2), 0, Dp(2));

                Color colour = C(group.Colour);
                var heading = new TextView(_act);
                heading.Text = group.Title;
                heading.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
                heading.SetTypeface(heading.Typeface, TypefaceStyle.Bold);
                heading.SetTextColor(colour);
                heading.SetSingleLine(true);
                heading.Gravity = GravityFlags.CenterVertical;
                heading.SetCompoundDrawables(Icon(group.IconRes, colour, 16), null, null, null);
                heading.CompoundDrawablePadding = Dp(5);
                heading.SetPadding(Dp(4), 0, Dp(8), 0);
                heading.SetMinWidth(Dp(96));
                heading.SetMinHeight(Dp(40));
                if (!group.FixedLast)
                {
                    SkFilterGroup dragged = group;
                    heading.HapticFeedbackEnabled = false;
                    heading.LongClick += (s, e) =>
                    {
                        StartDrag(heading, new DragInfo { Kind = Kind.Heading, Group = dragged, View = line, Origin = _lines });
                        e.Handled = true;
                    };
                }
                line.AddView(heading, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));

                ViewGroup chips;
                if (all)
                {
                    chips = new SkFlowLayout(_act);
                    line.AddView(chips, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
                }
                else
                {
                    var inner = new LinearLayout(_act) { Orientation = Orientation.Horizontal };
                    inner.SetGravity(GravityFlags.CenterVertical);
                    chips = inner;
                    var scroll = new HorizontalScrollView(_act) { HorizontalScrollBarEnabled = false };
                    scroll.AddView(inner, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
                    line.AddView(scroll, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
                    // On opening, a line shows its chosen chip.
                    scroll.Post(() =>
                    {
                        for (int i = 0; i < inner.ChildCount; i++)
                        {
                            View child = inner.GetChildAt(i);
                            if (child.Selected)
                            {
                                if (child.Right > scroll.Width)
                                    scroll.ScrollTo(Math.Max(0, child.Left - Dp(8)), 0);
                                break;
                            }
                        }
                    });
                }
                chips.SetOnDragListener(new DragListener(this, Target.Chips, group));
                foreach (var item in Ordered(group))
                {
                    View chip = MakeChip(item, group, Kind.Chip);
                    if (all)
                        chips.AddView(chip, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
                    else
                        chips.AddView(chip, ChipParams());
                }
                _lines.AddView(line, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
            }

            // The foot: the size, one line of help, and "Clear".
            var foot = (LinearLayout)_panel.GetChildAt(_panel.ChildCount - 1);
            foot.RemoveAllViews();
            foot.AddView(FootPill(Resource.Drawable.baseline_keyboard_arrow_right_24, all ? -90 : 90,
                all ? Resource.String.sk_filter_less : Resource.String.sk_filter_all, () =>
                {
                    ShowAll = !ShowAll;
                    Refresh();
                }), new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
            var help = new TextView(_act);
            help.SetText(Resource.String.sk_filter_help);
            help.SetTextSize(Android.Util.ComplexUnitType.Sp, 12);
            help.SetTextColor(C(ThemeSlot.FilterHelp));
            help.SetPadding(Dp(10), 0, Dp(10), 0);
            foot.AddView(help, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));
            foot.AddView(FootPill(Resource.Drawable.baseline_close_24, 0, Resource.String.sk_filter_clear, ClearAll),
                new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
        }

        private enum Kind { Chip, Token, Pinned, Heading }

        private Color ColourOf(SkFilterItem item, SkFilterGroup group) =>
            item.Key == "expired" ? C(ThemeSlot.FilterExpired) : C(group.Colour);

        /// <summary>
        /// A chip: icon and label in a pill. Off = thin frame; on = 3 dp frame in the filter's
        /// colour, bold text and a soft glow — never a fill. A token carries a ✕ as well.
        /// </summary>
        private View MakeChip(SkFilterItem item, SkFilterGroup group, Kind kind)
        {
            bool on = item.IsOn();
            bool strong = kind == Kind.Token || (kind == Kind.Chip && on);
            Color colour = ColourOf(item, group);

            var chip = new TextView(_act);
            // A token of something switched off against its default says so.
            chip.Text = kind == Kind.Token && !on ? _act.GetString(Resource.String.sk_filter_not_in, item.Label) : item.Label;
            chip.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
            chip.SetTextColor(C(ThemeSlot.FilterChipText));
            chip.SetTypeface(chip.Typeface, strong ? TypefaceStyle.Bold : TypefaceStyle.Normal);
            chip.SetSingleLine(true);
            chip.Gravity = GravityFlags.CenterVertical;
            chip.SetPadding(Dp(12), Dp(8), Dp(13), Dp(8));
            chip.Background = new SkChipDrawable(_act, colour, strong, oval: false);
            chip.SetCompoundDrawables(Icon(item.IconRes, colour, 15), null,
                kind == Kind.Token ? Icon(Resource.Drawable.baseline_close_24, C(ThemeSlot.FilterChipText), 14) : null, null);
            chip.CompoundDrawablePadding = Dp(5);
            chip.Tag = item.Key;
            chip.Selected = on;

            chip.Click += (s, e) =>
            {
                if (kind == Kind.Token)
                    item.Set(item.Default);
                else
                    item.Set(!item.IsOn());
                Changed();
            };
            if (kind != Kind.Token)
            {
                chip.HapticFeedbackEnabled = false;
                chip.LongClick += (s, e) =>
                {
                    StartDrag(chip, new DragInfo { Kind = kind, Item = item, Group = group, View = chip, Origin = chip.Parent as View });
                    e.Handled = true;
                };
            }
            else
            {
                chip.LongClick += (s, e) =>
                {
                    Explain(item);
                    e.Handled = true;
                };
            }
            return chip;
        }

        private void Changed()
        {
            Refresh();
            _onChanged?.Invoke();
        }

        private void ClearAll()
        {
            foreach (var item in AllItems.Where(i => i.Deviates).ToList())
                item.Set(item.Default);
            Changed();
        }

        // --- the search field's count, text and the empty note ------------------------------------

        /// <summary>"187 / 412" inside the search field: found bold, total dim. A negative value hides it.</summary>
        public void SetCount(int found, int total)
        {
            _found = found;
            _total = total;
            ShowCount();
        }

        private void ShowCount()
        {
            if (_count == null)
                return;
            if (_found < 0)
            {
                _count.Visibility = ViewStates.Gone;
                return;
            }
            string found = _found.ToString("N0");
            string text = _total >= 0 ? found + " / " + _total.ToString("N0") : found;
            var span = new SpannableString(text);
            span.SetSpan(new StyleSpan(TypefaceStyle.Bold), 0, found.Length, SpanTypes.ExclusiveExclusive);
            span.SetSpan(new ForegroundColorSpan(C(ThemeSlot.FilterCount)), 0, found.Length, SpanTypes.ExclusiveExclusive);
            if (found.Length < text.Length)
                span.SetSpan(new ForegroundColorSpan(C(ThemeSlot.FilterCountTotal)), found.Length, text.Length, SpanTypes.ExclusiveExclusive);
            _count.SetText(span, TextView.BufferType.Spannable);
            _count.Visibility = ViewStates.Visible;
        }

        /// <summary>Puts a query into the field without it counting as typing.</summary>
        public void SetQueryText(string text)
        {
            if (_search == null || (_search.Query ?? "") == (text ?? ""))
                return;
            _settingText = true;
            try
            {
                _search.SetQuery(text ?? "", false);
            }
            finally
            {
                _settingText = false;
            }
        }

        /// <summary>The line "No search results" under the head, in place of a screen of its own.</summary>
        public void SetEmptyNote(bool show)
        {
            if (_emptyNote != null)
                _emptyNote.Visibility = show ? ViewStates.Visible : ViewStates.Gone;
        }

        // --- the fold-under scrolls away with the list ---------------------------------------------

        /// <summary>
        /// The search field and the row stay at the top; the open fold-under goes when the list is
        /// scrolled down and comes back when it is scrolled up to its start.
        /// </summary>
        public void AttachList(AbsListView list)
        {
            if (list == null || ReferenceEquals(list, _list))
                return;
            _list = list;
            list.Scroll += OnListScroll;
            UpdatePanelVisibility();
        }

        private void OnListScroll(object sender, AbsListView.ScrollEventArgs e) => UpdatePanelVisibility();

        private void UpdatePanelVisibility()
        {
            if (_panel == null)
                return;
            bool scrolled = false;
            try
            {
                scrolled = _list != null && _list.ChildCount > 0 && _list.CanScrollVertically(-1);
            }
            catch (Exception)
            {
            }
            var wanted = Open && !scrolled ? ViewStates.Visible : ViewStates.Gone;
            if (_panel.Visibility != wanted)
                _panel.Visibility = wanted;
        }

        /// <summary>Lets go of the list and the search field when the screen is destroyed.</summary>
        public void Release()
        {
            try
            {
                if (_list != null)
                    _list.Scroll -= OnListScroll;
            }
            catch (Exception)
            {
            }
            _list = null;
        }

        // --- held and let go: what it does ----------------------------------------------------------

        private void Explain(SkFilterItem item)
        {
            var builder = new MaterialAlertDialogBuilder(_act);
            builder.SetTitle(item.Label);
            builder.SetMessage((item.Explain ?? "") + "\n\n" + _act.GetString(Resource.String.sk_filter_explain_drag));
            builder.SetPositiveButton(Android.Resource.String.Ok, (EventHandler<DialogClickEventArgs>)((s, e) => { }));
            builder.SetNeutralButton(Resource.String.shiroikuma_ui_category, (EventHandler<DialogClickEventArgs>)((s, e) =>
                _act.StartActivity(new Intent(_act, typeof(ShiroikumaUiActivity)))));
            Kp2aTheme.ShowThemed(builder);
        }

        private void ExplainGroup(SkFilterGroup group)
        {
            var builder = new MaterialAlertDialogBuilder(_act);
            builder.SetTitle(group.Title);
            builder.SetMessage(_act.GetString(Resource.String.sk_filter_explain_group));
            builder.SetPositiveButton(Android.Resource.String.Ok, (EventHandler<DialogClickEventArgs>)((s, e) => { }));
            builder.SetNeutralButton(Resource.String.shiroikuma_ui_category, (EventHandler<DialogClickEventArgs>)((s, e) =>
                _act.StartActivity(new Intent(_act, typeof(ShiroikumaUiActivity)))));
            Kp2aTheme.ShowThemed(builder);
        }

        // --- dragging -----------------------------------------------------------------------------

        private enum Target { Row, Chips, Lines }

        private sealed class DragInfo : Java.Lang.Object
        {
            public Kind Kind;
            public SkFilterItem Item;
            public SkFilterGroup Group;
            public View View;
            public View Origin;
            public bool Moved;
            public bool Acted;
            public bool Done;
            public bool HasLast;
            public float LastX, LastY;
            public View LastTarget;
        }

        /// <summary>
        /// A held chip or heading is ready to move: one short tick, the system's long-press haptic
        /// (black-yellow theme, "Filters" → "Dragging"). The view's own automatic tick is switched
        /// off where the long press is set up, so that this is the only one.
        /// </summary>
        private static void Tick(View view)
        {
            try
            {
                view.PerformHapticFeedback(FeedbackConstants.LongPress, FeedbackFlags.IgnoreViewSetting);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: filter drag haptic failed: " + e);
            }
        }

        private void StartDrag(View view, DragInfo info)
        {
            Tick(view);
            var shadow = new View.DragShadowBuilder(view);
            var clip = ClipData.NewPlainText("", "");
#pragma warning disable CA1416, CA1422
            if (Android.OS.Build.VERSION.SdkInt >= BuildVersionCodes.N)
                view.StartDragAndDrop(clip, shadow, info, 0);
            else
                view.StartDrag(clip, shadow, info, 0);
#pragma warning restore CA1416, CA1422
            info.View.Alpha = 0.35f;
        }

        private sealed class DragListener : Java.Lang.Object, View.IOnDragListener
        {
            private readonly WeakReference<SkFilterHead> _head;
            private readonly Target _target;
            private readonly SkFilterGroup _group;

            public DragListener(SkFilterHead head, Target target, SkFilterGroup group)
            {
                _head = new WeakReference<SkFilterHead>(head);
                _target = target;
                _group = group;
            }

            public bool OnDrag(View v, DragEvent e)
            {
                if (!_head.TryGetTarget(out var head) || !(e.LocalState is DragInfo info))
                    return false;
                try
                {
                    return head.OnDrag(v, e, info, _target, _group);
                }
                catch (Exception ex)
                {
                    Kp2aLog.Log("Theme: filter drag failed: " + ex);
                    return false;
                }
            }
        }

        private static bool Accepts(DragInfo info, Target target, SkFilterGroup group)
        {
            switch (target)
            {
                case Target.Row:
                    return info.Kind == Kind.Chip || info.Kind == Kind.Pinned;
                case Target.Chips:
                    return (info.Kind == Kind.Chip && ReferenceEquals(info.Group, group)) || info.Kind == Kind.Pinned;
                default:
                    return info.Kind == Kind.Heading || info.Kind == Kind.Pinned;
            }
        }

        private bool OnDrag(View v, DragEvent e, DragInfo info, Target target, SkFilterGroup group)
        {
            switch (e.Action)
            {
                case DragAction.Started:
                    return Accepts(info, target, group);

                case DragAction.Entered:
                    if (!Same(v, info.Origin))
                        info.Moved = true;
                    return true;

                case DragAction.Location:
                {
                    float x = e.GetX(), y = e.GetY();
                    if (info.HasLast && Same(info.LastTarget, v) &&
                        Math.Abs(x - info.LastX) + Math.Abs(y - info.LastY) > Dp(10))
                        info.Moved = true;
                    if (!info.HasLast || !Same(info.LastTarget, v))
                    {
                        info.HasLast = true;
                        info.LastTarget = v;
                        info.LastX = x;
                        info.LastY = y;
                    }
                    if (!info.Moved)
                        return true;
                    // The others make room under the finger: the carried view takes the place it is over.
                    if (v is ViewGroup container && Same(info.View.Parent as View, container))
                    {
                        bool mine = (target == Target.Chips && info.Kind == Kind.Chip) ||
                                    (target == Target.Row && info.Kind == Kind.Pinned) ||
                                    (target == Target.Lines && info.Kind == Kind.Heading);
                        if (mine)
                            MoveChild(container, info.View, x, y, target == Target.Lines);
                    }
                    return true;
                }

                case DragAction.Drop:
                    if (target == Target.Row && info.Kind == Kind.Chip)
                    {
                        var pins = Pinned().Select(i => i.Key).ToList();
                        if (!pins.Contains(info.Item.Key))
                            pins.Add(info.Item.Key);
                        SetList("pins", pins);
                        info.Acted = true;
                    }
                    else if (target != Target.Row && info.Kind == Kind.Pinned)
                    {
                        SetList("pins", Pinned().Select(i => i.Key).Where(k => k != info.Item.Key));
                        info.Acted = true;
                    }
                    return true;

                case DragAction.Ended:
                    if (!info.Done)
                    {
                        info.Done = true;
                        _root.Post(() => FinishDrag(info));
                    }
                    return true;
            }
            return true;
        }

        /// <summary>The same view, whichever wrapper stands for it.</summary>
        private static bool Same(View a, View b) =>
            a != null && b != null && (ReferenceEquals(a, b) || Android.Runtime.JNIEnv.IsSameObject(a.Handle, b.Handle));

        /// <summary>Puts the carried child where the finger is, among its siblings.</summary>
        private void MoveChild(ViewGroup container, View child, float x, float y, bool vertical)
        {
            int from = -1;
            for (int i = 0; i < container.ChildCount; i++)
                if (Same(container.GetChildAt(i), child))
                    from = i;
            if (from < 0)
                return;
            int to = from;
            for (int i = 0; i < container.ChildCount; i++)
            {
                View other = container.GetChildAt(i);
                if (Same(other, child))
                    continue;
                bool over = vertical
                    ? y >= other.Top && y <= other.Bottom
                    : x >= other.Left && x <= other.Right && y >= other.Top && y <= other.Bottom;
                if (over)
                {
                    to = i;
                    break;
                }
            }
            if (to == from)
                return;
            // "Sort by" stays the last line.
            if (vertical)
            {
                View target = container.GetChildAt(to);
                var targetGroup = _groups.FirstOrDefault(g => g.Key == (target.Tag as Java.Lang.String)?.ToString());
                if (targetGroup != null && targetGroup.FixedLast)
                    return;
            }
            var layout = child.LayoutParameters;
            container.RemoveView(child);
            container.AddView(child, to, layout);
        }

        private static List<string> TagsOf(ViewGroup container)
        {
            var keys = new List<string>();
            for (int i = 0; i < container.ChildCount; i++)
                if (container.GetChildAt(i).Tag is Java.Lang.String key)
                    keys.Add(key.ToString());
            return keys;
        }

        private void FinishDrag(DragInfo info)
        {
            try
            {
                info.View.Alpha = 1f;
                if (info.Moved && !info.Acted)
                {
                    // Keep the order the views were left in.
                    if (info.Kind == Kind.Chip && info.View.Parent is ViewGroup chips)
                        SetList("order_" + info.Group.Key, TagsOf(chips));
                    else if (info.Kind == Kind.Pinned)
                        SetList("pins", TagsOf(_rowChips));
                    else if (info.Kind == Kind.Heading)
                        SetList("groups", TagsOf(_lines));
                }
                if (!info.Moved && !info.Acted)
                {
                    if (info.Kind == Kind.Heading)
                        ExplainGroup(info.Group);
                    else
                        Explain(info.Item);
                }
                Refresh();
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: filter drag end failed: " + e);
            }
        }
    }

    /// <summary>
    /// The frame of a filter chip, of a token and of the fold button: thin while off; 3 dp with a
    /// soft glow while on. Never a fill. The glow is drawn as fading rings, so that it needs no
    /// software layer.
    /// </summary>
    public sealed class SkChipDrawable : Drawable
    {
        private readonly Paint _paint = new Paint(PaintFlags.AntiAlias);
        private readonly Color _colour;
        private readonly bool _on;
        private readonly bool _oval;
        private readonly float _thin, _thick, _pad, _glow, _strength;

        public SkChipDrawable(Context ctx, Color colour, bool on, bool oval)
        {
            float d = ctx.Resources.DisplayMetrics.Density;
            _colour = colour;
            _on = on;
            _oval = oval;
            _thin = SkFilterMeasures.Get(ctx, SkFilterMeasures.FrameOff) * d;
            _thick = SkFilterMeasures.Get(ctx, SkFilterMeasures.FrameOn) * d;
            _glow = SkFilterMeasures.Get(ctx, SkFilterMeasures.GlowWidth) * d;
            _strength = SkFilterMeasures.Get(ctx, SkFilterMeasures.GlowStrength) / 100f;
            // The frame sits this far inside the bounds, so that the glow is never cut off.
            _pad = Math.Max(3f * d, _glow);
            _paint.SetStyle(Paint.Style.Stroke);
        }

        public override void Draw(Canvas canvas)
        {
            var b = Bounds;
            float stroke = _on ? _thick : _thin;
            float inset = _pad + stroke / 2f;
            var rect = new RectF(b.Left + inset, b.Top + inset, b.Right - inset, b.Bottom - inset);
            float radius = rect.Height() / 2f;
            if (_on && _glow > 0f && _strength > 0f)
            {
                for (int ring = 3; ring >= 1; ring--)
                {
                    _paint.StrokeWidth = stroke + ring * _glow * 2f / 3f;
                    int alpha = (int)Math.Round((26 + (3 - ring) * 22) * _strength);
                    _paint.Color = new Color(_colour.R, _colour.G, _colour.B, (byte)Math.Min(255, alpha));
                    DrawShape(canvas, rect, radius);
                }
            }
            _paint.StrokeWidth = stroke;
            _paint.Color = _colour;
            DrawShape(canvas, rect, radius);
        }

        private void DrawShape(Canvas canvas, RectF rect, float radius)
        {
            if (_oval)
                canvas.DrawOval(rect, _paint);
            else
                canvas.DrawRoundRect(rect, radius, radius, _paint);
        }

        public override void SetAlpha(int alpha) { }
        public override void SetColorFilter(ColorFilter colorFilter) { }
        public override int Opacity => (int)Format.Translucent;
    }

    /// <summary>A drawable turned by a fixed angle about its centre (the chevrons of the fold button and of "All" / "Less").</summary>
    public sealed class RotatedDrawable : Drawable
    {
        private readonly Drawable _inner;
        private readonly float _degrees;

        public RotatedDrawable(Drawable inner, float degrees)
        {
            _inner = inner;
            _degrees = degrees;
            SetBounds(inner.Bounds.Left, inner.Bounds.Top, inner.Bounds.Right, inner.Bounds.Bottom);
        }

        protected override void OnBoundsChange(Rect bounds)
        {
            base.OnBoundsChange(bounds);
            _inner.SetBounds(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
        }

        public override void Draw(Canvas canvas)
        {
            var b = Bounds;
            int save = canvas.Save();
            canvas.Rotate(_degrees, b.ExactCenterX(), b.ExactCenterY());
            _inner.Draw(canvas);
            canvas.RestoreToCount(save);
        }

        public override int IntrinsicWidth => _inner.Bounds.Width() > 0 ? _inner.Bounds.Width() : _inner.IntrinsicWidth;
        public override int IntrinsicHeight => _inner.Bounds.Height() > 0 ? _inner.Bounds.Height() : _inner.IntrinsicHeight;
        public override void SetAlpha(int alpha) => _inner.SetAlpha(alpha);
        public override void SetColorFilter(ColorFilter colorFilter) => _inner.SetColorFilter(colorFilter);
        public override int Opacity => (int)Format.Translucent;
    }
}
