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
using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Views;
using Android.Widget;
using keepass2android.Backup;
using keepass2android.Theming;

namespace keepass2android
{
    /// <summary>
    /// The "白い熊 鍵暗号 UI" page: a folding accordion built in code — the link to the
    /// app's settings, the draggable chip index, and the sections with their colour roles (a swatch
    /// row each), font rows, switches and action pills.
    /// </summary>
    [Activity(Label = "@string/shiroikuma_ui_category",
        Theme = "@style/Kp2aTheme_BlueNoActionBar",
        Exported = true,
        ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden)]
    [IntentFilter(new[] { "kp2a.action.ShiroikumaUiActivity" }, Categories = new[] { Intent.CategoryDefault })]
    public class ShiroikumaUiActivity : LockingActivity
    {
        private const int ReqImportFont = 0x5C01;

        private static readonly int[] WeightValues = { 0, 100, 300, 400, 500, 600, 700, 900 };
        private static readonly int[] SizeValues = { 0, 12, 14, 16, 18, 20, 24, 28, 32, 40 };

        private readonly ActivityDesign _design;
        private LinearLayout _container;
        /// <summary>Where the row builders put their rows: the page itself, or the body of a section.</summary>
        private LinearLayout _target;
        private AndroidX.Core.Widget.NestedScrollView _scroll;
        private int _baseStartPx;
        private int _stepPx;
        private string _pendingFontKey;

        private sealed class FontRowRefs
        {
            public TextView Family;
            public TextView Weight;
            public TextView Size;
            public TextView Sample;
        }

        private readonly Dictionary<string, FontRowRefs> _fontRows = new Dictionary<string, FontRowRefs>();
        private readonly Dictionary<ThemeSlot, View> _swatches = new Dictionary<ThemeSlot, View>();

        // Export / Import section rows that are refreshed in place rather than by rebuilding the page.
        private TextView _backupDirSummary;
        private TextView _automationTokenSummary;
        private View _automationTokenRow;

        public ShiroikumaUiActivity()
        {
            _design = new ActivityDesign(this);
        }

        protected override void OnCreate(Bundle savedInstanceState)
        {
            _design.ApplyTheme();
            base.OnCreate(savedInstanceState);
            _pendingFontKey = savedInstanceState?.GetString("pending_font_key");
            SetContentView(Resource.Layout.activity_shiroikuma_ui);

            // Our own toolbar (NoActionBar theme) so the title row obeys the colour overrides.
            SetSupportActionBar(FindViewById<AndroidX.AppCompat.Widget.Toolbar>(Resource.Id.theme_toolbar));
            SupportActionBar?.SetDisplayHomeAsUpEnabled(true);
            Window?.DecorView?.Post(() => Kp2aTheme.ApplyToolbarChrome(this, null));
            OnSupportNavigateUpListener = () => { Finish(); return true; };

            _baseStartPx = Dp(16);
            _stepPx = Resources.GetDimensionPixelSize(Resource.Dimension.theme_indent_step);
            _container = FindViewById<LinearLayout>(Resource.Id.theme_container);
            _scroll = _container.Parent as AndroidX.Core.Widget.NestedScrollView;
            new Util.InsetListener(_container).Apply();

            BuildPage();
        }

        // ---- the sections ---------------------------------------------------------------------------

        /// <summary>
        /// One top-level section of the page. Icon and colour are kept here, beside the title, so the
        /// heading and its chip in the index cannot drift apart.
        /// </summary>
        private sealed class Section
        {
            public string Key;
            public string Title;
            public int IconRes;
            public ThemeSlot Colour;
            public Action Build;
            public LinearLayout Wrapper;
            public LinearLayout Body;
            public TextView Chevron;
            public bool Built;
        }

        private readonly List<Section> _sections = new List<Section>();

        private Section Sec(string key, int titleRes, int iconRes, ThemeSlot colour, Action build) =>
            new Section { Key = key, Title = GetString(titleRes), IconRes = iconRes, Colour = colour, Build = build };

        private Section Roles(string key, int titleRes, int iconRes, ThemeSlot colour, SkSection section) =>
            Sec(key, titleRes, iconRes, colour, () => AddRoles(section));

        /// <summary>
        /// The sections in their default order. The colour says what kind of thing a section is
        /// (black-yellow-theme skill, "Section icons"); in this order no two neighbours share one.
        /// </summary>
        private List<Section> DefaultSections() => new List<Section>
        {
            Sec("language", Resource.String.theme_app_language, Resource.Drawable.sk_ic_globe, ThemeSlot.SectionWords, BuildLanguage),
            Sec("backup", Resource.String.theme_section_backup, Resource.Drawable.baseline_share_24, ThemeSlot.SectionReach, AddBackupSection),
            Roles("foundation", Resource.String.sk_sec_foundation, Resource.Drawable.baseline_image_24, ThemeSlot.SectionBase, SkSection.Foundation),
            Roles("text", Resource.String.sk_sec_text, Resource.Drawable.baseline_edit_24, ThemeSlot.SectionWords, SkSection.Text),
            Roles("buttons", Resource.String.sk_sec_buttons, Resource.Drawable.baseline_add_circle_outline_24, ThemeSlot.SectionControls, SkSection.Buttons),
            Roles("dialogs", Resource.String.sk_sec_dialogs, Resource.Drawable.baseline_comment_24, ThemeSlot.SectionReach, SkSection.Dialogs),
            Roles("switches", Resource.String.sk_sec_switches, Resource.Drawable.baseline_check_24, ThemeSlot.SectionControls, SkSection.Switches),
            Roles("menus", Resource.String.sk_sec_menus, Resource.Drawable.baseline_more_vert_24, ThemeSlot.SectionReach, SkSection.Menus),
            Roles("marks", Resource.String.sk_sec_marks, Resource.Drawable.baseline_assignment_add_24, ThemeSlot.SectionControls, SkSection.Marks),
            Roles("lists", Resource.String.sk_sec_lists, Resource.Drawable.baseline_sort_24, ThemeSlot.SectionFrame, SkSection.Lists),
            Sec("filters", Resource.String.sk_sec_filters, Resource.Drawable.sk_ic_filter, ThemeSlot.SectionControls, () =>
            {
                AddRoles(SkSection.Filters);
                AddFilterMeasures();
            }),
            Roles("fields", Resource.String.sk_sec_fields, Resource.Drawable.baseline_password_24, ThemeSlot.SectionWords, SkSection.Fields),
            Roles("bars", Resource.String.sk_sec_bars, Resource.Drawable.baseline_more_horiz_24, ThemeSlot.SectionFrame, SkSection.Bars),
            Roles("font", Resource.String.sk_sec_font, Resource.Drawable.baseline_label_24, ThemeSlot.SectionWords, SkSection.GlobalFont),
            Roles("unlock", Resource.String.theme_section_unlock, Resource.Drawable.baseline_fingerprint_24, ThemeSlot.SectionBase, SkSection.Unlock),
            Roles("entrylist", Resource.String.theme_section_list, Resource.Drawable.baseline_folder_open_24, ThemeSlot.SectionFrame, SkSection.EntryList),
            Roles("listicons", Resource.String.theme_section_icons, Resource.Drawable.baseline_account_circle_24, ThemeSlot.SectionBase, SkSection.ListIcons),
            Roles("fab", Resource.String.theme_section_fab, Resource.Drawable.baseline_add_24, ThemeSlot.SectionControls, SkSection.Fab),
            Roles("entryview", Resource.String.theme_section_entryview, Resource.Drawable.baseline_vpn_key_24, ThemeSlot.SectionBase, SkSection.EntryView),
            Roles("messages", Resource.String.sk_sec_messages, Resource.Drawable.baseline_info_24, ThemeSlot.SectionFlash, SkSection.Messages),
            Roles("settings", Resource.String.theme_section_settings, Resource.Drawable.baseline_settings_24, ThemeSlot.SectionBase, SkSection.SettingsPages),
            Sec("diagnostics", Resource.String.theme_section_diagnostics, Resource.Drawable.baseline_history_24, ThemeSlot.SectionWarning, BuildDiagnostics),
            Roles("page", Resource.String.theme_section_page, Resource.Drawable.baseline_favorite_24, ThemeSlot.SectionFrame, SkSection.UiPage),
            Sec("maintenance", Resource.String.sk_sec_maintenance, Resource.Drawable.baseline_sync_24, ThemeSlot.SectionWarning, BuildMaintenance),
        };

        // ---- order and fold state (in the default preferences, so they travel in the export) --------

        private static List<string> SplitList(string stored) =>
            string.IsNullOrEmpty(stored)
                ? new List<string>()
                : stored.Split(',').Where(k => k.Length > 0).ToList();

        /// <summary>
        /// The stored order, with every section it does not know put where the default order has it —
        /// so a section that arrives with an update (App language, first) is first here too, while an
        /// order 白い熊 dragged is otherwise left alone.
        /// </summary>
        private List<Section> Ordered(List<Section> defaults)
        {
            var byKey = defaults.ToDictionary(s => s.Key);
            var order = SplitList(ThemeConfig.GetString(this, ThemeConfig.SectionOrderKey))
                .Where(byKey.ContainsKey).Distinct().ToList();
            for (int i = 0; i < defaults.Count; i++)
                if (!order.Contains(defaults[i].Key))
                    order.Insert(Math.Min(i, order.Count), defaults[i].Key);
            return order.Select(k => byKey[k]).ToList();
        }

        private HashSet<string> OpenKeys() =>
            new HashSet<string>(SplitList(ThemeConfig.GetString(this, ThemeConfig.SectionsOpenKey)));

        private void SetOpen(string key, bool open)
        {
            var keys = OpenKeys();
            if (open)
                keys.Add(key);
            else
                keys.Remove(key);
            ThemeConfig.SetString(this, ThemeConfig.SectionsOpenKey, string.Join(",", keys));
        }

        // ---- page construction --------------------------------------------------------------------

        private void BuildPage()
        {
            _container.RemoveAllViews();
            _fontRows.Clear();
            _swatches.Clear();
            _backupDirSummary = null;
            _automationTokenSummary = null;
            _automationTokenRow = null;
            _target = _container;

            // The link to the app's own settings: the first, thick pill, right under the page title.
            AddPillRow(GetString(Resource.String.menu_app_settings), GetString(Resource.String.theme_app_settings_desc), 0,
                main: true, opens: true, Resource.Drawable.baseline_settings_24, IconRole.View, false,
                () => AppSettingsActivity.Launch(this));

            _sections.Clear();
            _sections.AddRange(Ordered(DefaultSections()));
            AddSectionIndex();

            var open = OpenKeys();
            foreach (Section section in _sections)
                AddSection(section, open.Contains(section.Key));

            _target = _container;
            ApplyPageBackground();
        }

        /// <summary>
        /// The index: a wrapping grid of small outlined chips, one for every section, each with its
        /// section's icon in the section's colour and exactly as wide as its content. A tap unfolds
        /// the section and scrolls to it; a long press drags the chip, the chips reorder live under
        /// the finger and the sections follow when it is dropped.
        /// </summary>
        private void AddSectionIndex()
        {
            var flow = new SkFlowLayout(this);
            flow.SetPadding(_baseStartPx, Dp(8), Dp(16), Dp(6));
            Color frame = Kp2aTheme.C(this, ThemeSlot.PageChipFrame);
            Color ink = Kp2aTheme.C(this, ThemeSlot.PageChipText);
            foreach (Section section in _sections)
            {
                var chip = new TextView(this) { Text = section.Title };
                chip.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
                chip.SetTextColor(ink);
                ApplyPageFont(chip);
                chip.SetSingleLine(true);
                chip.SetPadding(Dp(10), Dp(5), Dp(12), Dp(5));
                chip.Background = SkPills.Pill(this, frame, Color.Transparent, false);
                SetLabelIcon(chip, section.IconRes, Kp2aTheme.C(this, section.Colour), floor: false);
                chip.Tag = section.Key;
                Section target = section;
                chip.Click += (s, e) => JumpTo(target);
                chip.LongClick += (s, e) =>
                {
                    var shadow = new View.DragShadowBuilder(chip);
                    var clip = ClipData.NewPlainText("", "");
#pragma warning disable CA1416, CA1422
                    if (Build.VERSION.SdkInt >= BuildVersionCodes.N)
                        chip.StartDragAndDrop(clip, shadow, chip, 0);
                    else
                        chip.StartDrag(clip, shadow, chip, 0);
#pragma warning restore CA1416, CA1422
                    chip.Alpha = 0.35f;
                    e.Handled = true;
                };
                flow.AddView(chip, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
            }
            flow.SetOnDragListener(new SkChipDragListener(() =>
            {
                var keys = new List<string>();
                for (int i = 0; i < flow.ChildCount; i++)
                    if (flow.GetChildAt(i).Tag is Java.Lang.String key)
                        keys.Add(key.ToString());
                ThemeConfig.SetString(this, ThemeConfig.SectionOrderKey, string.Join(",", keys));
                BuildPage();
            }));
            _container.AddView(flow, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent));
        }

        private void JumpTo(Section section)
        {
            Unfold(section, true);
            _scroll?.Post(() => _scroll.SmoothScrollTo(0, section.Wrapper.Top));
        }

        /// <summary>
        /// A folding section: the 1 px line that stays between sections whether they are folded or
        /// open, the heading (icon in the section's colour, bold, underlined as wide as its words,
        /// › folded and ⌄ open at the right), and the rows, built when the section is first opened.
        /// </summary>
        private void AddSection(Section section, bool open)
        {
            var wrapper = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Vertical };
            wrapper.SetPadding(0, Dp(6), 0, Dp(2));

            var line = new View(this);
            line.SetBackgroundColor(Kp2aTheme.C(this, ThemeSlot.PageDivider));
            wrapper.AddView(line, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 1));

            Color heading = Kp2aTheme.C(this, ThemeSlot.PageHeading);
            var header = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Horizontal };
            header.SetGravity(GravityFlags.CenterVertical);
            header.SetPadding(_baseStartPx, Dp(8), Dp(16), Dp(4));
            header.Clickable = true;
            header.Focusable = true;

            var title = new TextView(this) { Text = section.Title };
            title.SetTextSize(Android.Util.ComplexUnitType.Sp, 20);
            title.SetTextColor(heading);
            ApplyPageFont(title);
            title.SetTypeface(title.Typeface, TypefaceStyle.Bold);
            title.PaintFlags |= PaintFlags.UnderlineText;
            SetLabelIcon(title, section.IconRes, Kp2aTheme.C(this, section.Colour), floor: true);
            header.AddView(title, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

            var chevron = new TextView(this);
            chevron.SetTextSize(Android.Util.ComplexUnitType.Sp, 22);
            chevron.SetIncludeFontPadding(false);
            chevron.SetTextColor(heading);
            header.AddView(chevron);
            wrapper.AddView(header);

            var body = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Vertical };
            wrapper.AddView(body);

            section.Wrapper = wrapper;
            section.Body = body;
            section.Chevron = chevron;
            section.Built = false;
            header.Click += (s, e) => Unfold(section, body.Visibility != ViewStates.Visible);
            _container.AddView(wrapper);
            Unfold(section, open, store: false);
        }

        private void Unfold(Section section, bool open, bool store = true)
        {
            if (open && !section.Built)
            {
                _target = section.Body;
                try
                {
                    section.Build();
                }
                finally
                {
                    _target = _container;
                }
                section.Built = true;
            }
            section.Body.Visibility = open ? ViewStates.Visible : ViewStates.Gone;
            section.Chevron.Text = open ? "⌄" : "›";
            if (store)
                SetOpen(section.Key, open);
        }

        // ---- what the sections hold -----------------------------------------------------------------

        /// <summary>Every role of a section of the role table, each as a swatch row (and its font rows).</summary>
        private void AddRoles(SkSection section)
        {
            foreach (ColorSlotInfo info in ThemeColors.All)
            {
                if (info.Section != section)
                    continue;
                switch (info.Slot)
                {
                    case ThemeSlot.EntryTitle:
                        AddSubgroup(Resource.String.theme_subgroup_entries, 1);
                        break;
                    case ThemeSlot.GroupTitle:
                        AddSubgroup(Resource.String.theme_subgroup_groups, 1);
                        break;
                    case ThemeSlot.ToolbarTitle:
                        AddSubgroup(Resource.String.theme_section_chrome, 1);
                        break;
                    case ThemeSlot.TitlebarBackground:
                        AddSubgroup(Resource.String.theme_section_titlebar, 1);
                        break;
                    case ThemeSlot.SectionBase:
                        AddSubgroup(Resource.String.sk_ui_sub_section_icons, 1);
                        break;
                }
                AddSlot(info.Slot, 1);
            }
        }

        /// <summary>
        /// The measures of the filter look (frames, glow, badge, the fold-under's corner), one value
        /// row each under a sub-heading of the section "Filters". The list of a row offers "Default"
        /// first, which takes the stored value away.
        /// </summary>
        private void AddFilterMeasures()
        {
            AddSubgroup(Resource.String.sk_measure_subgroup, 1);
            foreach (var measure in SkFilterMeasures.All)
            {
                SkFilterMeasures.Measure m = measure;
                TextView value = null;
                Action refresh = () =>
                {
                    string shown = SkFilterMeasures.Format(m, SkFilterMeasures.Get(this, m));
                    value.Text = SkFilterMeasures.IsSet(this, m) ? shown : GetString(Resource.String.sk_measure_default_value, shown);
                };
                AddValueRow(m.LabelRes, 1, () => OpenMeasurePicker(m, refresh), out value, Resource.Drawable.baseline_sort_24);
                refresh();
            }
        }

        // a pure choice list: plain rows, no icons
        private void OpenMeasurePicker(SkFilterMeasures.Measure m, Action refresh)
        {
            var labels = new string[m.Choices.Length + 1];
            labels[0] = GetString(Resource.String.sk_measure_default_value, SkFilterMeasures.Format(m, m.Default));
            for (int i = 0; i < m.Choices.Length; i++)
                labels[i + 1] = SkFilterMeasures.Format(m, m.Choices[i]);
            var builder = new Google.Android.Material.Dialog.MaterialAlertDialogBuilder(this);
            builder.SetTitle(m.LabelRes);
            builder.SetItems(labels, (s, e) =>
            {
                SkFilterMeasures.Set(this, m, e.Which == 0 ? (float?)null : m.Choices[e.Which - 1]);
                refresh();
            });
            Kp2aTheme.ApplyAlertDialog(builder.Show());
        }

        private void BuildLanguage()
        {
            AddPillRow(GetString(Resource.String.sk_lang_row_label, SkLanguage.CurrentLabel(this)),
                GetString(Resource.String.sk_ui_language_desc), 1, main: true, opens: true,
                Resource.Drawable.sk_ic_globe, IconRole.View, false,
                () => SkLanguage.ShowPicker(this, Recreate));
        }

        /// <summary>Diagnostics (diagnostics-ui-settings skill): every trace behind its own switch, off by default.</summary>
        private void BuildDiagnostics()
        {
            var leakRow = AddDetailRow(Resource.String.diag_leaks_title, GetString(Resource.String.diag_leaks_desc), 1,
                null, out _, out _, Resource.Drawable.baseline_history_24, IconRole.View);
            AddTagLine(leakRow, GetString(Resource.String.diag_leaks_tag), GetString(Resource.String.diag_leaks_qualifier));
            AttachSwitch(leakRow, LeakTracer.IsEnabled(this), value => LeakTracer.SetEnabled(this, value));

            var timerRow = AddDetailRow(Resource.String.diag_timers_title, GetString(Resource.String.diag_timers_desc), 1,
                null, out _, out _, Resource.Drawable.baseline_history_24, IconRole.View);
            AddTagLine(timerRow, GetString(Resource.String.diag_timers_tag), GetString(Resource.String.diag_leaks_qualifier));
            AttachSwitch(timerRow, TimerTracer.IsEnabled(this), value => TimerTracer.SetEnabled(this, value));
        }

        private void BuildMaintenance()
        {
            AddPillRow(GetString(Resource.String.sk_ui_reset_order), GetString(Resource.String.sk_ui_reset_order_desc), 1,
                main: false, opens: false, Resource.Drawable.baseline_sync_24, IconRole.Connect, false, () =>
                {
                    ThemeConfig.SetString(this, ThemeConfig.SectionOrderKey, "");
                    BuildPage();
                });
            AddPillRow(GetString(Resource.String.sk_ui_reset_filter_order), GetString(Resource.String.sk_ui_reset_filter_order_desc), 1,
                main: false, opens: false, Resource.Drawable.sk_ic_filter, IconRole.Connect, false, () =>
                {
                    SkFilterHead.ResetOrder(this);
                    SkToast.MakeText(this, Resource.String.sk_ui_reset_filter_order_done, ToastLength.Short).Show();
                });
            AddPillRow(GetString(Resource.String.sk_ui_reset_colours), GetString(Resource.String.sk_ui_reset_colours_desc), 1,
                main: false, opens: false, Resource.Drawable.baseline_delete_24, IconRole.Delete, true, ConfirmResetColours);
        }

        private void ConfirmResetColours()
        {
            var builder = new Google.Android.Material.Dialog.MaterialAlertDialogBuilder(this);
            builder.SetTitle(Resource.String.sk_ui_reset_colours);
            builder.SetMessage(Resource.String.sk_ui_reset_colours_confirm);
            builder.SetPositiveButton(Resource.String.sk_ui_reset_colours, (EventHandler<DialogClickEventArgs>)((s, e) =>
            {
                ThemeConfig.ClearAllColors(this);
                AfterColorChange();
            }));
            builder.SetNegativeButton(Android.Resource.String.Cancel, (EventHandler<DialogClickEventArgs>)((s, e) => { }));
            Kp2aTheme.ShowThemed(builder, destructive: true);
        }

        private void AddSlot(ThemeSlot slot, int level)
        {
            ColorSlotInfo info = ThemeColors.Get(slot);
            if (info.HasColor)
                AddColorRow(slot, level);
            if (info.HasFont)
                AddFontRows(info.Key, level + (info.HasColor ? 1 : 0), Resource.String.theme_font_family);
        }

        /// <summary>A sub-heading: indented, underlined as wide as its words.</summary>
        private void AddSubgroup(int titleRes, int level)
        {
            var v = LayoutInflater.Inflate(Resource.Layout.item_theme_subgroup, _target, false);
            var title = v.FindViewById<TextView>(Resource.Id.subgroup_title);
            var underline = v.FindViewById<View>(Resource.Id.subgroup_divider);
            title.Text = GetString(titleRes);
            Color heading = Kp2aTheme.C(this, ThemeSlot.PageHeading);
            title.SetTextColor(heading);
            ApplyPageFont(title);
            underline.SetBackgroundColor(heading);
            Indent(v, level);
            _target.AddView(v);
        }

        /// <summary>The icon of a colour row, told from what the role paints.</summary>
        private static int RoleIcon(string key)
        {
            if (key.Contains("icon"))
                return Resource.Drawable.baseline_favorite_24;
            if (key.Contains("frame") || key.Contains("border") || key.Contains("outline") || key.Contains("divider"))
                return Resource.Drawable.baseline_label_24;
            if (key.Contains("text") || key.Contains("title") || key.Contains("label") || key.Contains("hint") ||
                key.Contains("username") || key.Contains("path") || key.Contains("value") || key.Contains("filename"))
                return Resource.Drawable.baseline_edit_24;
            if (key.Contains("delete"))
                return Resource.Drawable.baseline_delete_24;
            return Resource.Drawable.baseline_image_24;
        }

        private void AddColorRow(ThemeSlot slot, int level)
        {
            var v = LayoutInflater.Inflate(Resource.Layout.item_theme_color, _target, false);
            var label = v.FindViewById<TextView>(Resource.Id.row_label);
            var swatch = v.FindViewById<View>(Resource.Id.color_swatch);
            ColorSlotInfo info = ThemeColors.Get(slot);
            label.Text = GetString(info.LabelResId);
            ApplyPageLabel(label);
            SetLabelIcon(label, RoleIcon(info.Key), SkIconRoles.Color(this, IconRole.View), floor: true);
            _swatches[slot] = swatch;
            RefreshSwatch(slot);
            v.Click += (s, e) => OpenColorPicker(slot);
            Indent(v, level);
            _target.AddView(v);
        }

        private LinearLayout AddValueRow(int labelRes, int level, Action onClick, out TextView valueView, int iconRes)
        {
            var v = (LinearLayout)LayoutInflater.Inflate(Resource.Layout.item_theme_value, _target, false);
            var label = v.FindViewById<TextView>(Resource.Id.row_label);
            label.Text = GetString(labelRes);
            valueView = v.FindViewById<TextView>(Resource.Id.row_value);
            ApplyPageLabel(label);
            ApplyPageLabel(valueView);
            SetLabelIcon(label, iconRes, SkIconRoles.Color(this, IconRole.View), floor: true);
            if (onClick != null)
                v.Click += (s, e) => onClick();
            Indent(v, level);
            _target.AddView(v);
            return v;
        }

        /// <summary>
        /// Something to press (black-yellow-theme skill, "every pressable row is a pill"): an outlined
        /// pill — never filled — that hugs its label, with the row's icon inside it at the left, 3 dp
        /// and bold for the main action of its section, 1.25 dp otherwise; › inside it when it opens
        /// something; red when it deletes; the explanation beneath it, aligned with the label. The
        /// whole pill is the touch target, the explanation is not.
        /// </summary>
        private void AddPillRow(string labelText, string summaryText, int level, bool main, bool opens,
            int iconRes, IconRole role, bool destructive, Action onClick)
        {
            var row = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Horizontal };
            row.SetPadding(0, Dp(3), Dp(16), Dp(3));
            var column = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Vertical };

            Color frame = Kp2aTheme.C(this, destructive ? ThemeSlot.ButtonDelete : ThemeSlot.PagePillFrame);
            var label = new TextView(this) { Text = labelText };
            label.SetTextSize(Android.Util.ComplexUnitType.Sp, 16);
            ApplyPageLabel(label);
            if (destructive)
                label.SetTextColor(frame);
            if (main)
                label.SetTypeface(label.Typeface, TypefaceStyle.Bold);
            int icon = SetLabelIcon(label, iconRes, SkIconRoles.Color(this, role), floor: true);

            var pill = new LinearLayout(this) { Orientation = Android.Widget.Orientation.Horizontal };
            pill.SetGravity(GravityFlags.CenterVertical);
            pill.SetPadding(Dp(14), Dp(9), Dp(16), Dp(9));
            pill.Background = SkPills.Pill(this, frame, Color.Transparent, main);
            pill.Clickable = true;
            pill.Focusable = true;
            pill.Click += (s, e) => onClick();
            pill.AddView(label, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
            if (opens)
            {
                var chevron = new TextView(this) { Text = "›" };
                chevron.SetTextSize(Android.Util.ComplexUnitType.Sp, 22);
                chevron.SetIncludeFontPadding(false);
                chevron.SetTextColor(frame);
                if (main)
                    chevron.SetTypeface(chevron.Typeface, TypefaceStyle.Bold);
                var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
                lp.LeftMargin = Dp(10);
                pill.AddView(chevron, lp);
            }
            // the pill hugs its label: a short action is a small pill, never a banner across the line
            column.AddView(pill, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));

            var summary = new TextView(this) { Text = summaryText };
            summary.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
            // aligned with the label's words, past the pill's padding and the icon
            summary.SetPadding(Dp(14) + icon + icon / 2, Dp(3), 0, 0);
            ApplyPageNote(summary);
            column.AddView(summary);

            // the rule spans pill + explanation, as on the rows with explanations
            row.AddView(NoteRule(), RuleParams());
            row.AddView(column, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

            Indent(row, level);
            _target.AddView(row);
        }

        private void AddFontRows(string key, int level, int familyLabelRes)
        {
            AddValueRow(familyLabelRes, level, () => OpenFontPicker(key), out var family, Resource.Drawable.baseline_edit_24);
            AddValueRow(Resource.String.theme_font_weight, level, () => OpenWeightPicker(key), out var weight, Resource.Drawable.baseline_sort_24);
            AddValueRow(Resource.String.theme_font_size, level, () => OpenSizePicker(key), out var size, Resource.Drawable.baseline_sort_24);

            var sampleRow = (LinearLayout)LayoutInflater.Inflate(Resource.Layout.item_theme_value, _target, false);
            var sample = sampleRow.FindViewById<TextView>(Resource.Id.row_label);
            sample.Text = GetString(Resource.String.theme_font_sample);
            sampleRow.FindViewById<TextView>(Resource.Id.row_value).Visibility = ViewStates.Gone;
            Indent(sampleRow, level);
            _target.AddView(sampleRow);

            ApplyPageTextColor(sample);
            _fontRows[key] = new FontRowRefs { Family = family, Weight = weight, Size = size, Sample = sample };
            RefreshFontRows(key);
        }

        // ---- export / import ------------------------------------------------------------------------

        /// <summary>
        /// The first section of the page: the Export / Import panel, the backup directory, and — directly
        /// beneath those, never as a section of its own — the 保存復元 automation rows: the master switch
        /// (default ON), 「Use authorization token?」 (default OFF), and the token itself, which is shown
        /// only while it is actually being asked for.
        /// </summary>
        private void AddBackupSection()
        {
            AddPillRow(GetString(Resource.String.backup_open_row), GetString(Resource.String.backup_open_desc), 1,
                main: true, opens: true, Resource.Drawable.baseline_share_24, IconRole.Share, false, OpenExportImport);

            AddDetailRow(Resource.String.backup_dir_row, "", 1, EditBackupDir, out _backupDirSummary, out _,
                Resource.Drawable.baseline_folder_open_24, IconRole.Contact);
            RefreshBackupDir();

            AddSwitchRow(Resource.String.automation_title, Resource.String.automation_summary, 1,
                AutomationAuth.IsEnabled(this), value => AutomationAuth.SetEnabled(this, value));

            // Row 2 is what reveals row 3, and hides it again: a 48-character secret sitting under a
            // switch that is off invites 白い熊 to paste it somewhere it will do nothing.
            AddSwitchRow(Resource.String.automation_require_token_title,
                Resource.String.automation_require_token_summary, 1,
                AutomationAuth.RequiresToken(this), value =>
                {
                    AutomationAuth.SetRequiresToken(this, value);
                    if (_automationTokenRow != null)
                        _automationTokenRow.Visibility = value ? ViewStates.Visible : ViewStates.Gone;
                });

            AddTokenRow(1);
        }

        /// <summary>The directory, shown in warn-red until one is set — as the panel shows it.</summary>
        private void RefreshBackupDir()
        {
            if (_backupDirSummary == null)
                return;
            string dir = BackupConfig.GetExportDir(this);
            _backupDirSummary.Visibility = ViewStates.Visible;
            _backupDirSummary.Text = dir ?? GetString(Resource.String.backup_dir_unset);
            if (dir == null)
                _backupDirSummary.SetTextColor(Kp2aTheme.C(this, ThemeSlot.Delete));
            else
                ApplyPageNote(_backupDirSummary);
        }

        private void OpenExportImport() =>
            ExportImportDialog.Show(this, onChainFinished: Finish, onDismissed: RefreshBackupDir);

        /// <summary>Set the directory from the page itself, without opening the whole panel first.</summary>
        private void EditBackupDir() =>
            ExportImportDialog.EditDirectory(this, RefreshBackupDir);

        private void AddTokenRow(int level)
        {
            _automationTokenRow = AddDetailRow(Resource.String.automation_token_title,
                AutomationAuth.Abbreviate(AutomationAuth.Token(this)), level,
                CopyAutomationToken, out _automationTokenSummary, out var action,
                Resource.Drawable.baseline_vpn_key_24, IconRole.Block);
            // Shown only when the row above asks for a token (contract v2 §2).
            _automationTokenRow.Visibility =
                AutomationAuth.RequiresToken(this) ? ViewStates.Visible : ViewStates.Gone;

            action.Visibility = ViewStates.Visible;
            action.Text = GetString(Resource.String.automation_token_regenerate);
            Color accent = Kp2aTheme.C(this, ThemeSlot.PagePillFrame);
            ApplyPageTextColor(action);
            ApplyPageFont(action);
            // every tappable action is a pill — a regular one: thin frame, normal weight, never filled
            action.SetTypeface(action.Typeface, TypefaceStyle.Normal);
            action.Background = SkPills.Pill(this, accent, Color.Transparent, false);
            action.SetPadding(Dp(14), Dp(5), Dp(14), Dp(5));
            action.Click += (s, e) =>
            {
                string fresh = AutomationAuth.RegenerateToken(this);
                _automationTokenSummary.Text = AutomationAuth.Abbreviate(fresh);
                SkToast.MakeText(this, Resource.String.automation_token_regenerated, ToastLength.Long).Show();
            };
        }

        private void CopyAutomationToken()
        {
            var clipboard = (ClipboardManager)GetSystemService(ClipboardService);
            if (clipboard != null)
                clipboard.PrimaryClip = ClipData.NewPlainText(
                    GetString(Resource.String.automation_token_title), AutomationAuth.Token(this));
            SkToast.MakeText(this, Resource.String.automation_token_copied, ToastLength.Short).Show();
        }

        /// <summary>A row with a second line, an optional right-hand action and an optional widget slot.</summary>
        private View AddDetailRow(int labelRes, string summary, int level, Action onClick,
            out TextView summaryView, out TextView actionView, int iconRes, IconRole role)
        {
            var v = LayoutInflater.Inflate(Resource.Layout.item_theme_detail, _target, false);
            var label = v.FindViewById<TextView>(Resource.Id.row_label);
            summaryView = v.FindViewById<TextView>(Resource.Id.row_summary);
            actionView = v.FindViewById<TextView>(Resource.Id.row_action);

            label.Text = GetString(labelRes);
            summaryView.Text = summary ?? "";
            summaryView.Visibility = string.IsNullOrEmpty(summary) ? ViewStates.Gone : ViewStates.Visible;
            ApplyPageLabel(label);
            ApplyPageNote(summaryView);

            // black-yellow-theme skill, settings rows with explanations: bold label, dim-gold description,
            // a thin dim-gold rule down the item's left edge, tight padding.
            label.SetTypeface(label.Typeface, TypefaceStyle.Bold);
            SetLabelIcon(label, iconRes, SkIconRoles.Color(this, role), floor: true);
            ((LinearLayout)v).AddView(NoteRule(), 0, RuleParams());
            v.SetMinimumHeight(0);
            v.SetPadding(v.PaddingLeft, Dp(2), v.PaddingRight, Dp(2));

            if (onClick != null)
                v.Click += (s, e) => onClick();
            Indent(v, level);
            _target.AddView(v);
            return v;
        }

        private void AddSwitchRow(int labelRes, int summaryRes, int level, bool initial, Action<bool> onChanged)
        {
            var v = AddDetailRow(labelRes, GetString(summaryRes), level, null, out _, out _,
                Resource.Drawable.baseline_sync_24, IconRole.Connect);
            AttachSwitch(v, initial, onChanged);
        }

        private void AttachSwitch(View v, bool initial, Action<bool> onChanged)
        {
            var widget = v.FindViewById<FrameLayout>(Resource.Id.row_widget);

            var toggle = new AndroidX.AppCompat.Widget.SwitchCompat(this) { Checked = initial };
            toggle.SetMinimumHeight(0);
            toggle.SetMinHeight(0);
            // the outlined switch of the theme: never filled, a solid dot right when on, left when off
            SkSwitches.OnSwitch(toggle);
            widget.AddView(toggle);

            toggle.CheckedChange += (s, e) => onChanged(e.IsChecked);
            v.Click += (s, e) => toggle.Checked = !toggle.Checked;
        }

        // ---- refresh ------------------------------------------------------------------------------

        /// <summary>
        /// A colour was set or reset: the role resources get their new values, the window and the
        /// title row are repainted, and the page is drawn again from the roles (a default that names
        /// another role follows it, so more than one swatch may have changed).
        /// </summary>
        private void AfterColorChange()
        {
            SkPalette.Prepare(this);
            BuildPage();
            Window?.DecorView?.Post(() => Kp2aTheme.ApplyToolbarChrome(this, null));
        }

        private void RefreshSwatch(ThemeSlot slot)
        {
            if (!_swatches.TryGetValue(slot, out var swatch)) return;
            var d = new GradientDrawable();
            d.SetShape(ShapeType.Rectangle);
            d.SetCornerRadius(Dp(4));
            d.SetStroke(Dp(1), Kp2aTheme.C(this, ThemeSlot.PageNote));
            d.SetColor(Kp2aTheme.C(this, slot));
            swatch.Background = d;
        }

        private void RefreshFontRows(string key)
        {
            if (!_fontRows.TryGetValue(key, out var r)) return;
            string family = ThemeConfig.GetFontFamily(this, key);
            int weight = ThemeConfig.GetFontWeight(this, key);
            int sizeSp = ThemeConfig.GetFontSizeSp(this, key);

            r.Family.Text = FontDisplayName(family);
            r.Weight.Text = WeightLabel(weight);
            r.Size.Text = sizeSp > 0 ? sizeSp + " sp" : GetString(Resource.String.theme_default);

            r.Sample.Typeface = FontManager.FontTypeface(this, family, weight);
            r.Sample.SetTextSize(Android.Util.ComplexUnitType.Sp, sizeSp > 0 ? sizeSp : 18);
        }

        // ---- pickers ------------------------------------------------------------------------------

        /// <summary>The picker opens on the colour the role shows now; "Default" takes the stored colour away.</summary>
        private void OpenColorPicker(ThemeSlot slot)
        {
            ColorPickerDialog.Show(this, ThemeConfig.Resolve(this, slot),
                onPicked: argb => { ThemeConfig.SetColor(this, ThemeColors.KeyOf(slot), argb); AfterColorChange(); },
                onCleared: () => { ThemeConfig.ClearColor(this, ThemeColors.KeyOf(slot)); AfterColorChange(); });
        }

        private void OpenFontPicker(string key)
        {
            int weight = ThemeConfig.GetFontWeight(this, key);
            FontPickerDialog.Show(this, weight,
                onPick: fileName => { ThemeConfig.SetFontFamily(this, key, fileName); RefreshFontRows(key); },
                onAddFont: () => { _pendingFontKey = key; LaunchFontImport(); });
        }

        private string[] WeightLabels() => new[]
        {
            GetString(Resource.String.theme_default), GetString(Resource.String.sk_weight_100),
            GetString(Resource.String.sk_weight_300), GetString(Resource.String.sk_weight_400),
            GetString(Resource.String.sk_weight_500), GetString(Resource.String.sk_weight_600),
            GetString(Resource.String.sk_weight_700), GetString(Resource.String.sk_weight_900)
        };

        // weights and sizes are pure choice lists: plain rows, no icons
        private void OpenWeightPicker(string key)
        {
            var builder = new Google.Android.Material.Dialog.MaterialAlertDialogBuilder(this);
            builder.SetTitle(Resource.String.theme_font_weight);
            builder.SetItems(WeightLabels(), (s, e) =>
            {
                ThemeConfig.SetFontWeight(this, key, WeightValues[e.Which]);
                RefreshFontRows(key);
            });
            Kp2aTheme.ApplyAlertDialog(builder.Show());
        }

        private void OpenSizePicker(string key)
        {
            var labels = new string[SizeValues.Length];
            for (int i = 0; i < SizeValues.Length; i++)
                labels[i] = SizeValues[i] == 0 ? GetString(Resource.String.theme_default) : SizeValues[i] + " sp";
            var builder = new Google.Android.Material.Dialog.MaterialAlertDialogBuilder(this);
            builder.SetTitle(Resource.String.theme_font_size);
            builder.SetItems(labels, (s, e) =>
            {
                ThemeConfig.SetFontSizeSp(this, key, SizeValues[e.Which]);
                RefreshFontRows(key);
            });
            Kp2aTheme.ApplyAlertDialog(builder.Show());
        }

        // ---- font import --------------------------------------------------------------------------

        private void LaunchFontImport()
        {
            // Match the app's canonical document-picker (Util.ShowBrowseDialog): plain "*/*" + openable.
            // Do NOT add EXTRA_MIME_TYPES — most providers don't tag fonts with a font/* MIME, so a
            // font filter would hide every file and the picker would come back empty (silent failure).
            var intent = new Intent(Intent.ActionOpenDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType("*/*");
            try
            {
                StartActivityForResult(intent, ReqImportFont);
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: font import launch failed: " + e);
                SkToast.MakeText(this, Resource.String.theme_font_import_failed, ToastLength.Long).Show();
            }
        }

        protected override void OnActivityResult(int requestCode, Result resultCode, Intent data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            if (requestCode != ReqImportFont)
                return;
            string key = _pendingFontKey;
            _pendingFontKey = null;
            if (resultCode != Result.Ok || data?.Data == null)
                return;   // user cancelled

            string name = FontManager.ImportFont(this, data.Data);
            if (name == null)
            {
                SkToast.MakeText(this, Resource.String.theme_font_import_failed, ToastLength.Long).Show();
                return;
            }
            // The font is now available in the picker; if we know the slot, select it too.
            if (key != null)
            {
                ThemeConfig.SetFontFamily(this, key, name);
                RefreshFontRows(key);
            }
            SkToast.MakeText(this, FontDisplayName(name), ToastLength.Short).Show();
        }

        protected override void OnSaveInstanceState(Bundle outState)
        {
            base.OnSaveInstanceState(outState);
            if (_pendingFontKey != null)
                outState.PutString("pending_font_key", _pendingFontKey);
        }

        // ---- this page (background / text / font) -------------------------------------------------

        private void ApplyPageBackground()
        {
            Color c = Kp2aTheme.C(this, ThemeSlot.PageBackground);
            FindViewById(Android.Resource.Id.Content)?.SetBackgroundColor(c);
            _container?.SetBackgroundColor(c);
        }

        private void ApplyPageFont(TextView tv) =>
            Kp2aTheme.ApplyFont(tv, ThemeColors.KeyOf(ThemeSlot.PageText), this);

        private void ApplyPageTextColor(TextView tv) => tv.SetTextColor(Kp2aTheme.C(this, ThemeSlot.PageText));

        private void ApplyPageLabel(TextView tv)
        {
            ApplyPageTextColor(tv);
            ApplyPageFont(tv);
        }

        /// <summary>The dim-gold "Descriptions" role: explanations and their left rule share it.</summary>
        private Color NoteColor() => Kp2aTheme.C(this, ThemeSlot.PageNote);

        private void ApplyPageNote(TextView tv)
        {
            tv.SetTextColor(NoteColor());
            ApplyPageFont(tv);
        }

        private View NoteRule()
        {
            var rule = new View(this);
            rule.SetBackgroundColor(NoteColor());
            return rule;
        }

        private LinearLayout.LayoutParams RuleParams()
        {
            var lp = new LinearLayout.LayoutParams(Dp(2), ViewGroup.LayoutParams.MatchParent);
            lp.MarginEnd = Dp(10);
            return lp;
        }

        /// <summary>
        /// Puts an icon at the start of a label, sized by the label: 1.25 × its text size, and for a
        /// row never under 18 dp (black-yellow-theme skill, "Row icons"). Returns the icon's size.
        /// </summary>
        private int SetLabelIcon(TextView label, int iconRes, Color color, bool floor)
        {
            int size = (int)(label.TextSize * 1.25f);
            if (floor)
                size = Math.Max(Dp(18), size);
            Drawable icon = AndroidX.Core.Content.ContextCompat.GetDrawable(this, iconRes)?.Mutate();
            if (icon == null)
                return 0;
            icon.SetTint(color.ToArgb());
            icon.SetBounds(0, 0, size, size);
            label.SetCompoundDrawablesRelative(icon, null, null, null);
            label.CompoundDrawablePadding = size / 2;
            return size;
        }

        /// <summary>
        /// The optional tag line under a label: the tag in bold monospace accent, then "  ·  " and a short
        /// qualifier in dim gold (black-yellow-theme skill — only where the item has a natural tag).
        /// </summary>
        private void AddTagLine(View row, string tag, string qualifier)
        {
            var label = row.FindViewById<TextView>(Resource.Id.row_label);
            var texts = (LinearLayout)label.Parent;
            var line = new TextView(this);
            var sb = new Android.Text.SpannableStringBuilder();
            sb.Append(tag);
            int tagEnd = sb.Length();
            Color accent = Kp2aTheme.C(this, ThemeSlot.PageText);
            sb.SetSpan(new Android.Text.Style.ForegroundColorSpan(accent), 0, tagEnd, Android.Text.SpanTypes.ExclusiveExclusive);
            sb.SetSpan(new Android.Text.Style.StyleSpan(TypefaceStyle.Bold), 0, tagEnd, Android.Text.SpanTypes.ExclusiveExclusive);
            sb.SetSpan(new Android.Text.Style.TypefaceSpan("monospace"), 0, tagEnd, Android.Text.SpanTypes.ExclusiveExclusive);
            sb.Append("  ·  " + qualifier);
            sb.SetSpan(new Android.Text.Style.ForegroundColorSpan(NoteColor()), tagEnd, sb.Length(), Android.Text.SpanTypes.ExclusiveExclusive);
            line.SetText(sb, TextView.BufferType.Spannable);
            line.SetTextSize(Android.Util.ComplexUnitType.Sp, 13);
            texts.AddView(line, texts.IndexOfChild(label) + 1);
        }

        // ---- helpers ------------------------------------------------------------------------------

        private string FontDisplayName(string family)
        {
            if (string.IsNullOrEmpty(family))
                return GetString(Resource.String.theme_font_system_default);
            if (family == FontManager.Monospace)
                return GetString(Resource.String.theme_font_monospace);
            int dot = family.LastIndexOf('.');
            return dot > 0 ? family.Substring(0, dot) : family;
        }

        private string WeightLabel(int weight)
        {
            for (int i = 0; i < WeightValues.Length; i++)
                if (WeightValues[i] == weight)
                    return WeightLabels()[i];
            return weight.ToString();
        }

        private void Indent(View v, int level)
        {
            int start = _baseStartPx + level * _stepPx;
            v.SetPaddingRelative(start, v.PaddingTop, v.PaddingEnd, v.PaddingBottom);
        }

        private int Dp(int dp) => (int)(dp * Resources.DisplayMetrics.Density + 0.5f);
    }
}
