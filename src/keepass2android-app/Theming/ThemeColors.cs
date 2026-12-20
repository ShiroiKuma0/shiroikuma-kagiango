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

using System.Collections.Generic;

namespace keepass2android.Theming
{
    /// <summary>The section of the 白い熊 鍵暗号 UI page a role is set in — the section of its item.</summary>
    public enum SkSection
    {
        GlobalFont,
        Foundation,
        Text,
        Buttons,
        Dialogs,
        Switches,
        Marks,
        Menus,
        Lists,
        Filters,
        Fields,
        Bars,
        Unlock,
        EntryList,
        ListIcons,
        Fab,
        EntryView,
        SettingsPages,
        Messages,
        UiPage
    }

    /// <summary>Every colour role (and font slot) of the app. One item, one role.</summary>
    public enum ThemeSlot
    {
        AppFont,
        Accent,
        Background,
        Divider,
        Delete,
        OnAccent,
        Container,
        Progress,
        Text,
        TextSecondary,
        TextHint,
        TextLink,
        IconTint,
        ButtonFrame,
        ButtonText,
        ButtonGround,
        ButtonIcon,
        ButtonDelete,
        DialogGround,
        DialogFrame,
        DialogTitle,
        DialogText,
        DialogButtonFrame,
        DialogButtonText,
        SwitchOnOutline,
        SwitchOnDot,
        SwitchOffOutline,
        SwitchOffDot,
        CheckOn,
        CheckOff,
        CheckLabel,
        RadioOn,
        RadioOff,
        MenuGround,
        MenuFrame,
        MenuLabel,
        MenuRowFrame,
        MenuDivider,
        MenuIconConnect,
        MenuIconMessage,
        MenuIconContact,
        MenuIconShare,
        MenuIconView,
        MenuIconBlock,
        MenuIconDelete,
        ListRowFrame,
        ListRowText,
        ListDivider,
        ListSelection,
        FieldText,
        FieldHint,
        FieldFrame,
        FieldGround,
        FieldCursor,
        FieldSelection,
        ToolbarTitle,
        TitlebarBackground,
        TitlebarText,
        TitlebarIcon,
        StatusBar,
        NavigationBar,
        UnlockBackground,
        UnlockLabel,
        UnlockPasswordText,
        UnlockButtonText,
        UnlockFilename,
        DrawerGround,
        DrawerText,
        ListBackground,
        EntryTitle,
        EntryUsername,
        EntryGroupPath,
        GroupTitle,
        GroupSubtitle,
        IconMain,
        IconSecondary,
        FabBackground,
        FabBorder,
        FabIcon,
        EntryViewBackground,
        EntryFieldLabel,
        EntryFieldValue,
        SettingsBackground,
        SettingsTitle,
        SettingsSubtitle,
        SettingsCategory,
        ToastGround,
        ToastText,
        ToastFrame,
        PageBackground,
        PageText,
        PageNote,
        PageHeading,
        PageDivider,
        PageChipFrame,
        PageChipText,
        PagePillFrame,
        SectionBase,
        SectionControls,
        SectionWords,
        SectionFrame,
        SectionReach,
        SectionWarning,
        SectionFlash,
        FilterHeadGround,
        FilterChipText,
        FilterCount,
        FilterCountTotal,
        FilterClear,
        FilterFoldFrame,
        FilterBadgeGround,
        FilterBadgeText,
        FilterPanelFrame,
        FilterPanelGround,
        FilterHelp,
        FilterGroupShow,
        FilterGroupSearchIn,
        FilterGroupSort,
        FilterExpired,
        FilterMode,
    }

    /// <summary>How a role gets its colour while nothing is stored for it.</summary>
    public enum RoleDefaultKind
    {
        None,
        Literal,
        Ref,
        Mix
    }

    /// <summary>Metadata describing one role.</summary>
    public sealed class ColorSlotInfo
    {
        public ThemeSlot Slot { get; }
        public string Key { get; }          // preference key suffix
        public int LabelResId { get; }
        public SkSection Section { get; }
        public bool HasColor => DefaultKind != RoleDefaultKind.None;
        public bool HasFont { get; }
        public RoleDefaultKind DefaultKind { get; }
        public int Literal { get; }
        public ThemeSlot RefA { get; }
        public ThemeSlot RefB { get; }
        public int MixPercent { get; }
        /// <summary>The colour resource this role feeds at run time (0 = applied in code only).</summary>
        public int ColorResId { get; }

        public ColorSlotInfo(ThemeSlot slot, string key, int labelResId, SkSection section, bool hasFont,
            RoleDefaultKind kind, int literal, ThemeSlot a, ThemeSlot b, int pct, int colorResId)
        {
            Slot = slot;
            Key = key;
            LabelResId = labelResId;
            Section = section;
            HasFont = hasFont;
            DefaultKind = kind;
            Literal = literal;
            RefA = a;
            RefB = b;
            MixPercent = pct;
            ColorResId = colorResId;
        }
    }

    /// <summary>
    /// The role table. The two primaries and the colours that carry meaning are written here once;
    /// every other default names another role, so a change of a foundation colour reaches all the
    /// items that were never given a colour of their own.
    /// </summary>
    public static class ThemeColors
    {
        /// <summary>Sentinel meaning "nothing stored for this role".</summary>
        public const int ThemeUnset = int.MinValue;

        /// <summary>Reserved key for the app-wide global font.</summary>
        public const string AppFontKey = "__app__";

        // The two primaries.
        public const int Yellow = unchecked((int)0xFFFFFF00);
        public const int Black = unchecked((int)0xFF000000);
        // Colours that carry meaning (black-yellow-theme skill; chosen for a Daltonic eye).
        public const int DimGold = unchecked((int)0xFFC8C800);
        public const int SwitchOff = unchecked((int)0xFF8C8C00);
        public const int Red = unchecked((int)0xFFFF0000);
        public const int DeepGreen = unchecked((int)0xFF00A550);
        public const int DeepBlue = unchecked((int)0xFF0066FF);
        public const int Sky = unchecked((int)0xFF00B0FF);
        public const int Orange = unchecked((int)0xFFFF8000);
        public const int Rose = unchecked((int)0xFFFF3D7F);

        private static ColorSlotInfo Lit(ThemeSlot s, string key, int label, SkSection sec, bool font, int argb, int res = 0) =>
            new ColorSlotInfo(s, key, label, sec, font, RoleDefaultKind.Literal, argb, s, s, 0, res);

        private static ColorSlotInfo Ref(ThemeSlot s, string key, int label, SkSection sec, bool font, ThemeSlot to, int res = 0) =>
            new ColorSlotInfo(s, key, label, sec, font, RoleDefaultKind.Ref, 0, to, to, 0, res);

        private static ColorSlotInfo Mix(ThemeSlot s, string key, int label, SkSection sec, bool font, ThemeSlot from, ThemeSlot to, int pct, int res = 0) =>
            new ColorSlotInfo(s, key, label, sec, font, RoleDefaultKind.Mix, 0, from, to, pct, res);

        private static ColorSlotInfo FontOnly(ThemeSlot s, string key, int label, SkSection sec) =>
            new ColorSlotInfo(s, key, label, sec, true, RoleDefaultKind.None, 0, s, s, 0, 0);

        public static readonly ColorSlotInfo[] All =
        {
            FontOnly(ThemeSlot.AppFont, AppFontKey, Resource.String.theme_app_font, SkSection.GlobalFont),
            Lit(ThemeSlot.Accent, "accent", Resource.String.theme_accent, SkSection.Foundation, false, Yellow, Resource.Color.sk_role_accent),
            Lit(ThemeSlot.Background, "background", Resource.String.theme_role_background, SkSection.Foundation, false, Black, Resource.Color.sk_role_background),
            Mix(ThemeSlot.Divider, "divider", Resource.String.theme_role_divider, SkSection.Foundation, false, ThemeSlot.Background, ThemeSlot.Accent, 70, Resource.Color.sk_role_divider),
            Lit(ThemeSlot.Delete, "delete", Resource.String.theme_role_delete, SkSection.Foundation, false, Red, Resource.Color.sk_role_delete),
            Ref(ThemeSlot.OnAccent, "on_accent", Resource.String.theme_role_on_accent, SkSection.Foundation, false, ThemeSlot.Background, Resource.Color.sk_role_on_accent),
            Ref(ThemeSlot.Container, "container", Resource.String.theme_role_container, SkSection.Foundation, false, ThemeSlot.Background, Resource.Color.sk_role_container),
            Ref(ThemeSlot.Progress, "progress", Resource.String.theme_role_progress, SkSection.Foundation, false, ThemeSlot.Accent),
            Ref(ThemeSlot.Text, "text", Resource.String.theme_role_text, SkSection.Text, false, ThemeSlot.Accent, Resource.Color.sk_role_text),
            Lit(ThemeSlot.TextSecondary, "text_secondary", Resource.String.theme_role_text_secondary, SkSection.Text, false, DimGold, Resource.Color.sk_role_text_secondary),
            Ref(ThemeSlot.TextHint, "text_hint", Resource.String.theme_role_text_hint, SkSection.Text, false, ThemeSlot.TextSecondary, Resource.Color.sk_role_text_hint),
            Ref(ThemeSlot.TextLink, "text_link", Resource.String.theme_role_text_link, SkSection.Text, false, ThemeSlot.Accent, Resource.Color.sk_role_text_link),
            Ref(ThemeSlot.IconTint, "icon_tint", Resource.String.theme_role_icon_tint, SkSection.Text, false, ThemeSlot.Accent, Resource.Color.sk_role_icon),
            Ref(ThemeSlot.ButtonFrame, "button_frame", Resource.String.theme_role_button_frame, SkSection.Buttons, false, ThemeSlot.Accent),
            Ref(ThemeSlot.ButtonText, "button_text", Resource.String.theme_role_button_text, SkSection.Buttons, false, ThemeSlot.Accent),
            Ref(ThemeSlot.ButtonGround, "button_ground", Resource.String.theme_role_button_ground, SkSection.Buttons, false, ThemeSlot.Background),
            Ref(ThemeSlot.ButtonIcon, "button_icon", Resource.String.theme_role_button_icon, SkSection.Buttons, false, ThemeSlot.Accent),
            Ref(ThemeSlot.ButtonDelete, "button_delete", Resource.String.theme_role_button_delete, SkSection.Buttons, false, ThemeSlot.Delete),
            Ref(ThemeSlot.DialogGround, "dialog_ground", Resource.String.theme_role_dialog_ground, SkSection.Dialogs, false, ThemeSlot.Background, Resource.Color.sk_role_dialog_ground),
            Ref(ThemeSlot.DialogFrame, "dialog_frame", Resource.String.theme_role_dialog_frame, SkSection.Dialogs, false, ThemeSlot.Accent),
            Ref(ThemeSlot.DialogTitle, "dialog_title", Resource.String.theme_role_dialog_title, SkSection.Dialogs, false, ThemeSlot.Text),
            Ref(ThemeSlot.DialogText, "dialog_text", Resource.String.theme_role_dialog_text, SkSection.Dialogs, false, ThemeSlot.Text),
            Ref(ThemeSlot.DialogButtonFrame, "dialog_button_frame", Resource.String.theme_role_dialog_button_frame, SkSection.Dialogs, false, ThemeSlot.ButtonFrame),
            Ref(ThemeSlot.DialogButtonText, "dialog_button_text", Resource.String.theme_role_dialog_button_text, SkSection.Dialogs, false, ThemeSlot.ButtonText),
            Ref(ThemeSlot.SwitchOnOutline, "switch_on_outline", Resource.String.theme_role_switch_on_outline, SkSection.Switches, false, ThemeSlot.Accent),
            Ref(ThemeSlot.SwitchOnDot, "switch_on_dot", Resource.String.theme_role_switch_on_dot, SkSection.Switches, false, ThemeSlot.Accent),
            Lit(ThemeSlot.SwitchOffOutline, "switch_off_outline", Resource.String.theme_role_switch_off_outline, SkSection.Switches, false, SwitchOff),
            Ref(ThemeSlot.SwitchOffDot, "switch_off_dot", Resource.String.theme_role_switch_off_dot, SkSection.Switches, false, ThemeSlot.SwitchOffOutline),
            Ref(ThemeSlot.CheckOn, "check_on", Resource.String.theme_role_check_on, SkSection.Marks, false, ThemeSlot.Accent, Resource.Color.sk_role_control_on),
            Ref(ThemeSlot.CheckOff, "check_off", Resource.String.theme_role_check_off, SkSection.Marks, false, ThemeSlot.SwitchOffOutline),
            Ref(ThemeSlot.CheckLabel, "check_label", Resource.String.theme_role_check_label, SkSection.Marks, false, ThemeSlot.Text),
            Ref(ThemeSlot.RadioOn, "radio_on", Resource.String.theme_role_radio_on, SkSection.Marks, false, ThemeSlot.Accent),
            Ref(ThemeSlot.RadioOff, "radio_off", Resource.String.theme_role_radio_off, SkSection.Marks, false, ThemeSlot.CheckOff),
            Ref(ThemeSlot.MenuGround, "menu_ground", Resource.String.theme_role_menu_ground, SkSection.Menus, false, ThemeSlot.Background, Resource.Color.sk_role_menu_ground),
            Ref(ThemeSlot.MenuFrame, "menu_frame", Resource.String.theme_role_menu_frame, SkSection.Menus, false, ThemeSlot.Accent),
            Ref(ThemeSlot.MenuLabel, "menu_label", Resource.String.theme_role_menu_label, SkSection.Menus, false, ThemeSlot.Text),
            Ref(ThemeSlot.MenuRowFrame, "menu_row_frame", Resource.String.theme_role_menu_row_frame, SkSection.Menus, false, ThemeSlot.Accent),
            Ref(ThemeSlot.MenuDivider, "menu_divider", Resource.String.theme_role_menu_divider, SkSection.Menus, false, ThemeSlot.Divider),
            Lit(ThemeSlot.MenuIconConnect, "menu_icon_connect", Resource.String.theme_role_menu_icon_connect, SkSection.Menus, false, DeepGreen),
            Lit(ThemeSlot.MenuIconMessage, "menu_icon_message", Resource.String.theme_role_menu_icon_message, SkSection.Menus, false, DeepBlue),
            Lit(ThemeSlot.MenuIconContact, "menu_icon_contact", Resource.String.theme_role_menu_icon_contact, SkSection.Menus, false, Sky),
            Lit(ThemeSlot.MenuIconShare, "menu_icon_share", Resource.String.theme_role_menu_icon_share, SkSection.Menus, false, Orange),
            Ref(ThemeSlot.MenuIconView, "menu_icon_view", Resource.String.theme_role_menu_icon_view, SkSection.Menus, false, ThemeSlot.Accent),
            Lit(ThemeSlot.MenuIconBlock, "menu_icon_block", Resource.String.theme_role_menu_icon_block, SkSection.Menus, false, Rose),
            Ref(ThemeSlot.MenuIconDelete, "menu_icon_delete", Resource.String.theme_role_menu_icon_delete, SkSection.Menus, false, ThemeSlot.Delete),
            Ref(ThemeSlot.ListRowFrame, "list_row_frame", Resource.String.theme_role_list_row_frame, SkSection.Lists, false, ThemeSlot.Accent),
            Ref(ThemeSlot.ListRowText, "list_row_text", Resource.String.theme_role_list_row_text, SkSection.Lists, false, ThemeSlot.Text),
            Ref(ThemeSlot.ListDivider, "list_divider", Resource.String.theme_role_list_divider, SkSection.Lists, false, ThemeSlot.Divider),
            Mix(ThemeSlot.ListSelection, "list_selection", Resource.String.theme_role_list_selection, SkSection.Lists, false, ThemeSlot.Background, ThemeSlot.Accent, 30),
            Ref(ThemeSlot.FieldText, "field_text", Resource.String.theme_role_field_text, SkSection.Fields, false, ThemeSlot.Text),
            Ref(ThemeSlot.FieldHint, "field_hint", Resource.String.theme_role_field_hint, SkSection.Fields, false, ThemeSlot.TextHint),
            Ref(ThemeSlot.FieldFrame, "field_frame", Resource.String.theme_role_field_frame, SkSection.Fields, false, ThemeSlot.Accent, Resource.Color.sk_role_frame),
            Ref(ThemeSlot.FieldGround, "field_ground", Resource.String.theme_role_field_ground, SkSection.Fields, false, ThemeSlot.Background, Resource.Color.sk_role_field_ground),
            Ref(ThemeSlot.FieldCursor, "field_cursor", Resource.String.theme_role_field_cursor, SkSection.Fields, false, ThemeSlot.Accent),
            Mix(ThemeSlot.FieldSelection, "field_selection", Resource.String.theme_role_field_selection, SkSection.Fields, false, ThemeSlot.Background, ThemeSlot.Accent, 40),
            Ref(ThemeSlot.ToolbarTitle, "toolbar_title", Resource.String.theme_toolbar_title, SkSection.Bars, true, ThemeSlot.Accent),
            Ref(ThemeSlot.TitlebarBackground, "titlebar_background", Resource.String.theme_titlebar_background, SkSection.Bars, false, ThemeSlot.Background),
            Ref(ThemeSlot.TitlebarText, "titlebar_text", Resource.String.theme_titlebar_text, SkSection.Bars, true, ThemeSlot.Accent),
            Ref(ThemeSlot.TitlebarIcon, "titlebar_icon", Resource.String.theme_titlebar_icon, SkSection.Bars, false, ThemeSlot.Accent),
            Ref(ThemeSlot.StatusBar, "status_bar", Resource.String.theme_role_status_bar, SkSection.Bars, false, ThemeSlot.TitlebarBackground),
            Ref(ThemeSlot.NavigationBar, "navigation_bar", Resource.String.theme_role_navigation_bar, SkSection.Bars, false, ThemeSlot.Background),
            Ref(ThemeSlot.UnlockBackground, "unlock_background", Resource.String.theme_unlock_background, SkSection.Unlock, false, ThemeSlot.Background),
            Ref(ThemeSlot.UnlockLabel, "unlock_label", Resource.String.theme_unlock_label, SkSection.Unlock, true, ThemeSlot.Text),
            Ref(ThemeSlot.UnlockPasswordText, "unlock_password_text", Resource.String.theme_unlock_password_text, SkSection.Unlock, true, ThemeSlot.Text),
            Ref(ThemeSlot.UnlockButtonText, "unlock_button_text", Resource.String.theme_unlock_button_text, SkSection.Unlock, true, ThemeSlot.ButtonText),
            Ref(ThemeSlot.UnlockFilename, "unlock_filename", Resource.String.theme_unlock_filename, SkSection.Unlock, true, ThemeSlot.Text),
            Ref(ThemeSlot.DrawerGround, "drawer_ground", Resource.String.theme_role_drawer_ground, SkSection.Unlock, false, ThemeSlot.Background),
            Ref(ThemeSlot.DrawerText, "drawer_text", Resource.String.theme_role_drawer_text, SkSection.Unlock, false, ThemeSlot.Text),
            Ref(ThemeSlot.ListBackground, "list_background", Resource.String.theme_list_background, SkSection.EntryList, false, ThemeSlot.Background),
            Ref(ThemeSlot.EntryTitle, "entry_title", Resource.String.theme_entry_title, SkSection.EntryList, true, ThemeSlot.Text),
            Ref(ThemeSlot.EntryUsername, "entry_username", Resource.String.theme_entry_username, SkSection.EntryList, false, ThemeSlot.Text),
            Ref(ThemeSlot.EntryGroupPath, "entry_group_path", Resource.String.theme_entry_group_path, SkSection.EntryList, false, ThemeSlot.Text),
            Ref(ThemeSlot.GroupTitle, "group_title", Resource.String.theme_group_title, SkSection.EntryList, true, ThemeSlot.Text),
            Ref(ThemeSlot.GroupSubtitle, "group_subtitle", Resource.String.theme_group_subtitle, SkSection.EntryList, false, ThemeSlot.Text),
            Ref(ThemeSlot.IconMain, "icon_main", Resource.String.theme_icon_main, SkSection.ListIcons, false, ThemeSlot.Accent),
            Ref(ThemeSlot.IconSecondary, "icon_secondary", Resource.String.theme_icon_secondary, SkSection.ListIcons, false, ThemeSlot.Background),
            Ref(ThemeSlot.FabBackground, "fab_background", Resource.String.theme_fab_background, SkSection.Fab, false, ThemeSlot.Background),
            Ref(ThemeSlot.FabBorder, "fab_border", Resource.String.theme_fab_border, SkSection.Fab, false, ThemeSlot.Accent),
            Ref(ThemeSlot.FabIcon, "fab_icon", Resource.String.theme_fab_icon, SkSection.Fab, false, ThemeSlot.Accent),
            Ref(ThemeSlot.EntryViewBackground, "entryview_background", Resource.String.theme_entryview_background, SkSection.EntryView, false, ThemeSlot.Background),
            Ref(ThemeSlot.EntryFieldLabel, "entryview_label", Resource.String.theme_entryview_label, SkSection.EntryView, true, ThemeSlot.Text),
            Ref(ThemeSlot.EntryFieldValue, "entryview_value", Resource.String.theme_entryview_value, SkSection.EntryView, true, ThemeSlot.Text),
            Ref(ThemeSlot.SettingsBackground, "settings_background", Resource.String.theme_settings_background, SkSection.SettingsPages, false, ThemeSlot.Background),
            Ref(ThemeSlot.SettingsTitle, "settings_title", Resource.String.theme_settings_title, SkSection.SettingsPages, true, ThemeSlot.Text),
            Ref(ThemeSlot.SettingsSubtitle, "settings_subtitle", Resource.String.theme_settings_subtitle, SkSection.SettingsPages, false, ThemeSlot.TextSecondary),
            Ref(ThemeSlot.SettingsCategory, "settings_category", Resource.String.theme_settings_category, SkSection.SettingsPages, false, ThemeSlot.Accent),
            Ref(ThemeSlot.ToastGround, "toast_ground", Resource.String.theme_role_toast_ground, SkSection.Messages, false, ThemeSlot.Background, Resource.Color.sk_role_toast_ground),
            Ref(ThemeSlot.ToastText, "toast_text", Resource.String.theme_role_toast_text, SkSection.Messages, false, ThemeSlot.Text, Resource.Color.sk_role_toast_text),
            Ref(ThemeSlot.ToastFrame, "toast_frame", Resource.String.theme_role_toast_frame, SkSection.Messages, false, ThemeSlot.Accent),
            Ref(ThemeSlot.PageBackground, "page_background", Resource.String.theme_page_background, SkSection.UiPage, false, ThemeSlot.Background),
            Ref(ThemeSlot.PageText, "page_text", Resource.String.theme_page_text, SkSection.UiPage, true, ThemeSlot.Text),
            Ref(ThemeSlot.PageNote, "page_note", Resource.String.theme_page_note, SkSection.UiPage, false, ThemeSlot.TextSecondary),
            Ref(ThemeSlot.PageHeading, "page_heading", Resource.String.theme_role_page_heading, SkSection.UiPage, false, ThemeSlot.Accent),
            Ref(ThemeSlot.PageDivider, "page_divider", Resource.String.theme_role_page_divider, SkSection.UiPage, false, ThemeSlot.Divider),
            Ref(ThemeSlot.PageChipFrame, "page_chip_frame", Resource.String.theme_role_page_chip_frame, SkSection.UiPage, false, ThemeSlot.Accent),
            Ref(ThemeSlot.PageChipText, "page_chip_text", Resource.String.theme_role_page_chip_text, SkSection.UiPage, false, ThemeSlot.PageText),
            Ref(ThemeSlot.PagePillFrame, "page_pill_frame", Resource.String.theme_role_page_pill_frame, SkSection.UiPage, false, ThemeSlot.ButtonFrame),
            Ref(ThemeSlot.SectionBase, "section_base", Resource.String.theme_role_section_base, SkSection.UiPage, false, ThemeSlot.Accent),
            Lit(ThemeSlot.SectionControls, "section_controls", Resource.String.theme_role_section_controls, SkSection.UiPage, false, DeepGreen),
            Lit(ThemeSlot.SectionWords, "section_words", Resource.String.theme_role_section_words, SkSection.UiPage, false, Sky),
            Lit(ThemeSlot.SectionFrame, "section_frame", Resource.String.theme_role_section_frame, SkSection.UiPage, false, DeepBlue),
            Lit(ThemeSlot.SectionReach, "section_reach", Resource.String.theme_role_section_reach, SkSection.UiPage, false, Orange),
            Lit(ThemeSlot.SectionWarning, "section_warning", Resource.String.theme_role_section_warning, SkSection.UiPage, false, Red),
            Lit(ThemeSlot.SectionFlash, "section_flash", Resource.String.theme_role_section_flash, SkSection.UiPage, false, Rose),
            Ref(ThemeSlot.FilterHeadGround, "filter_head_ground", Resource.String.theme_role_filter_head_ground, SkSection.Filters, false, ThemeSlot.Background),
            Ref(ThemeSlot.FilterChipText, "filter_chip_text", Resource.String.theme_role_filter_chip_text, SkSection.Filters, false, ThemeSlot.Text),
            Ref(ThemeSlot.FilterCount, "filter_count", Resource.String.theme_role_filter_count, SkSection.Filters, false, ThemeSlot.Text),
            Ref(ThemeSlot.FilterCountTotal, "filter_count_total", Resource.String.theme_role_filter_count_total, SkSection.Filters, false, ThemeSlot.TextSecondary),
            Lit(ThemeSlot.FilterClear, "filter_clear", Resource.String.theme_role_filter_clear, SkSection.Filters, false, Orange),
            Ref(ThemeSlot.FilterFoldFrame, "filter_fold_frame", Resource.String.theme_role_filter_fold_frame, SkSection.Filters, false, ThemeSlot.Accent),
            Ref(ThemeSlot.FilterBadgeGround, "filter_badge_ground", Resource.String.theme_role_filter_badge_ground, SkSection.Filters, false, ThemeSlot.Accent),
            Ref(ThemeSlot.FilterBadgeText, "filter_badge_text", Resource.String.theme_role_filter_badge_text, SkSection.Filters, false, ThemeSlot.OnAccent),
            Ref(ThemeSlot.FilterPanelFrame, "filter_panel_frame", Resource.String.theme_role_filter_panel_frame, SkSection.Filters, false, ThemeSlot.Accent),
            Ref(ThemeSlot.FilterPanelGround, "filter_panel_ground", Resource.String.theme_role_filter_panel_ground, SkSection.Filters, false, ThemeSlot.Background),
            Ref(ThemeSlot.FilterHelp, "filter_help", Resource.String.theme_role_filter_help, SkSection.Filters, false, ThemeSlot.TextSecondary),
            Lit(ThemeSlot.FilterGroupShow, "filter_group_show", Resource.String.theme_role_filter_group_show, SkSection.Filters, false, Sky),
            Lit(ThemeSlot.FilterGroupSearchIn, "filter_group_search_in", Resource.String.theme_role_filter_group_search_in, SkSection.Filters, false, DeepGreen),
            Ref(ThemeSlot.FilterGroupSort, "filter_group_sort", Resource.String.theme_role_filter_group_sort, SkSection.Filters, false, ThemeSlot.Accent),
            Lit(ThemeSlot.FilterExpired, "filter_expired", Resource.String.theme_role_filter_expired, SkSection.Filters, false, Orange),
            Lit(ThemeSlot.FilterMode, "filter_mode", Resource.String.theme_role_filter_mode, SkSection.Filters, false, Rose),
        };

        private static readonly Dictionary<ThemeSlot, ColorSlotInfo> BySlot = BuildIndex();

        private static Dictionary<ThemeSlot, ColorSlotInfo> BuildIndex()
        {
            var d = new Dictionary<ThemeSlot, ColorSlotInfo>();
            foreach (var s in All)
                d[s.Slot] = s;
            return d;
        }

        public static ColorSlotInfo Get(ThemeSlot slot) => BySlot[slot];

        public static string KeyOf(ThemeSlot slot) => BySlot[slot].Key;

        /// <summary>A colour part of the way from one to another, each channel on its own.</summary>
        public static int MixArgb(int from, int to, int percent)
        {
            int Channel(int shift)
            {
                int a = (from >> shift) & 0xFF, b = (to >> shift) & 0xFF;
                return (a + (b - a) * percent / 100) & 0xFF;
            }
            return (Channel(24) << 24) | (Channel(16) << 16) | (Channel(8) << 8) | Channel(0);
        }
    }
}
