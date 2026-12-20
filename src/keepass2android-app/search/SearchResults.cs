/*
This file is part of Keepass2Android, Copyright 2013 Philipp Crocoll. This file is based on Keepassdroid, Copyright Brian Pellin.

  Keepass2Android is free software: you can redistribute it and/or modify
  it under the terms of the GNU General Public License as published by
  the Free Software Foundation, either version 3 of the License, or
  (at your option) any later version.

  Keepass2Android is distributed in the hope that it will be useful,
  but WITHOUT ANY WARRANTY; without even the implied warranty of
  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
  GNU General Public License for more details.

  You should have received a copy of the GNU General Public License
  along with Keepass2Android.  If not, see <http://www.gnu.org/licenses/>.
  */
using System;
using System.Collections.Generic;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Preferences;
using Android.Views;
using Android.Widget;
using keepass2android.view;
using keepass2android;
using KeePassLib;

namespace keepass2android.search
{
  /// <summary>
  /// Activity to show search results
  /// </summary>
  [Activity(Label = "@string/app_name", Theme = "@style/Kp2aTheme_NoActionBar", LaunchMode = Android.Content.PM.LaunchMode.SingleTop, Permission = "keepass2android." + AppNames.PackagePart + ".permission.KP2aInternalSearch", ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden, Exported = true)]
#if NoNet
    [MetaData("android.app.searchable", Resource = "@xml/searchable_offline")]
#else
#if DEBUG
  [MetaData("android.app.searchable", Resource = "@xml/searchable_debug")]
#else
    [MetaData("android.app.searchable", Resource = "@xml/searchable")]
#endif
#endif
  [MetaData("android.app.default_searchable", Value = "keepass2android.search.SearchResults")]
  [IntentFilter(new[] { Intent.ActionSearch }, Categories = new[] { Intent.CategoryDefault })]
  public class SearchResults : GroupBaseActivity
  {
    protected override void OnCreate(Bundle bundle)
    {
      //we don't want any background thread to update/reload the database while we're in this activity. We're showing a temporary group, so background updating doesn't work well.
      if (!App.Kp2a.DatabasesBackgroundModificationLock.TryEnterReadLock(TimeSpan.FromSeconds(5)))
      {
        App.Kp2a.ShowMessage(this, GetString(Resource.String.failed_to_access_database), MessageSeverity.Error);
        Finish();
        return;
      }

      base.OnCreate(bundle);

      if (IsFinishing)
      {
        return;
      }

      SetResult(KeePass.ExitNormal);

      ProcessIntent(Intent);
    }

    protected override void OnDestroy()
    {
      base.OnDestroy();
      App.Kp2a.DatabasesBackgroundModificationLock.ExitReadLock();
    }

    public override bool EntriesBelongToCurrentDatabaseOnly
    {
      get { return false; }
    }

    public override ElementAndDatabaseId FullGroupId
    {
      get { return null; }
    }


    protected override void OnNewIntent(Intent intent)
    {
      ProcessIntent(intent);
    }

    private void ProcessIntent(Intent intent)
    {
      // Likely the app has been killed exit the activity 
      if (!App.Kp2a.DatabaseIsUnlocked)
      {
        Finish();
      }

      if (intent.Action == Intent.ActionView)
      {
        var entryIntent = new Intent(this, typeof(EntryActivity));
        ElementAndDatabaseId id;
        try
        {
          id = new ElementAndDatabaseId(intent.Data.LastPathSegment);
        }
        catch (Exception e)
        {
          Kp2aLog.Log("Failed to transform " + intent.Data.LastPathSegment + " to an ElementAndDatabaseId object. ");
          App.Kp2a.ShowMessage(this, "Bad path passed. Please provide database and element ID.", MessageSeverity.Error);
          Finish();
          return;
        }
        entryIntent.PutExtra(EntryActivity.KeyEntry, id.FullId);
        entryIntent.AddFlags(ActivityFlags.ForwardResult);
        Finish(); // Close this activity so that the entry activity is navigated to from the main activity, not this one.
        StartActivity(entryIntent);

      }
      else
      {
        // Action may either by ActionSearch (from search widget) or null (if called from SearchActivity directly)
        Query(getSearch(intent));
      }
    }

    private void Query(SearchParameters searchParams)
    {
      _skParams = searchParams;
      //kind of an easter egg: if the user types this exact string into the search, it immediately allows to disable the donation options
      if (searchParams.SearchString == "allow disable donation")
      {
        ISharedPreferences prefs = PreferenceManager.GetDefaultSharedPreferences(this);
        ISharedPreferencesEditor edit = prefs.Edit();
        edit.PutLong(GetString(Resource.String.UsageCount_key), 1000);
        edit.PutBoolean("DismissedDonateReminder", true);
        edit.Commit();
        App.Kp2a.ShowMessage(this, "Please go to Settings - App - Display to disable donation requests.", MessageSeverity.Error);
      }


      Group = null;
      try
      {
        foreach (var db in App.Kp2a.OpenDatabases)
        {
          PwGroup resultsForThisDb = db.Search(searchParams, null);
          if (Group == null)
            Group = resultsForThisDb;
          else
          {
            foreach (var entry in resultsForThisDb.Entries)
            {
              Group.AddEntry(entry, false);
            }
          }
        }
      }
      catch (Exception e)
      {
        Kp2aLog.LogUnexpectedError(e);
        App.Kp2a.ShowMessage(this, Util.GetErrorMessage(e), MessageSeverity.Error);
        Finish();
        return;
      }

      bool empty = Group == null || (!Group.Entries.Any());
      // Fork (白い熊 鍵暗号 UI): with the filter head the screen stays, so that a filter can be switched
      // back; "No search results" is a line under the head.
      if (empty && _filterHead == null)
      {
        SetContentView(Resource.Layout.group_empty);
      }

      SetGroupTitle();
      SkAfterQuery(searchParams, empty);

      FragmentManager.FindFragmentById<GroupListFragment>(Resource.Id.list_fragment).ListAdapter = new PwGroupListAdapter(this, Group);
    }

    private SearchParameters getSearch(Intent queryIntent)
    {
      // get and process search query here
      SearchParameters sp = new SearchParameters();
      sp.SearchString = queryIntent.GetStringExtra(SearchManager.Query);
      sp.SearchInTitles = queryIntent.GetBooleanExtra("SearchInTitles", sp.SearchInTitles);
      sp.SearchInUrls = queryIntent.GetBooleanExtra("SearchInUrls", sp.SearchInUrls);
      sp.SearchInPasswords = queryIntent.GetBooleanExtra("SearchInPasswords", sp.SearchInPasswords);
      sp.SearchInUserNames = queryIntent.GetBooleanExtra("SearchInUserNames", sp.SearchInUserNames);
      sp.SearchInNotes = queryIntent.GetBooleanExtra("SearchInNotes", sp.SearchInNotes);
      sp.SearchInGroupNames = queryIntent.GetBooleanExtra("SearchInGroupNames", sp.SearchInGroupNames);
      sp.SearchInOther = queryIntent.GetBooleanExtra("SearchInOther", sp.SearchInOther);
      sp.SearchInTags = queryIntent.GetBooleanExtra("SearchInTags", sp.SearchInTags);
      sp.RegularExpression = queryIntent.GetBooleanExtra("RegularExpression", sp.RegularExpression);
      sp.ExcludeExpired = queryIntent.GetBooleanExtra("ExcludeExpired", sp.ExcludeExpired);
      sp.ComparisonMode = queryIntent.GetBooleanExtra("CaseSensitive", false) ?
          StringComparison.InvariantCulture :
              StringComparison.InvariantCultureIgnoreCase;

      // Fork (白い熊 鍵暗号 UI): the filters of the head. A search from the "Advanced Search" form sets
      // them; any other search uses them as they stand.
      if (_filterHead != null)
      {
        if (queryIntent.HasExtra("SearchInTitles"))
          SkStoreFilters(sp);
        else
          SkLoadFilters(sp);
      }

      return sp;

    }

    // Fork (白い熊 鍵暗号 UI): the filter look (black-yellow-theme skill, "Filters") ------------------
    private SearchParameters _skParams;
    private int _skTyping;

    protected override string SkFilterScreen
    {
      get { return "results"; }
    }

    protected override string[] SkFilterDefaultPins
    {
      get { return new[] { "expired" }; }
    }

    private const string SkFilterPrefix = "theme_ui_filter_results_";

    private sealed class SkField
    {
      public string Key;
      public int LabelRes;
      public int IconRes;
      public Func<SearchParameters, bool> Get;
      public Action<SearchParameters, bool> Set;
    }

    private static readonly SkField[] SkFields =
    {
      new SkField { Key = "in_title", LabelRes = Resource.String.entry_title, IconRes = Resource.Drawable.baseline_edit_24,
        Get = p => p.SearchInTitles, Set = (p, v) => p.SearchInTitles = v },
      new SkField { Key = "in_url", LabelRes = Resource.String.entry_url, IconRes = Resource.Drawable.baseline_link_24,
        Get = p => p.SearchInUrls, Set = (p, v) => p.SearchInUrls = v },
      new SkField { Key = "in_user", LabelRes = Resource.String.entry_user_name, IconRes = Resource.Drawable.baseline_account_circle_24,
        Get = p => p.SearchInUserNames, Set = (p, v) => p.SearchInUserNames = v },
      new SkField { Key = "in_password", LabelRes = Resource.String.entry_password, IconRes = Resource.Drawable.baseline_password_24,
        Get = p => p.SearchInPasswords, Set = (p, v) => p.SearchInPasswords = v },
      new SkField { Key = "in_notes", LabelRes = Resource.String.entry_comment, IconRes = Resource.Drawable.baseline_comment_24,
        Get = p => p.SearchInNotes, Set = (p, v) => p.SearchInNotes = v },
      new SkField { Key = "in_other", LabelRes = Resource.String.sk_filter_other_fields, IconRes = Resource.Drawable.baseline_more_horiz_24,
        Get = p => p.SearchInOther, Set = (p, v) => p.SearchInOther = v },
      new SkField { Key = "in_tags", LabelRes = Resource.String.entry_tags, IconRes = Resource.Drawable.baseline_label_24,
        Get = p => p.SearchInTags, Set = (p, v) => p.SearchInTags = v },
      new SkField { Key = "in_group", LabelRes = Resource.String.hint_group_name, IconRes = Resource.Drawable.baseline_folder_24,
        Get = p => p.SearchInGroupNames, Set = (p, v) => p.SearchInGroupNames = v },
    };

    private bool SkStored(string key, bool standard)
    {
      return PreferenceManager.GetDefaultSharedPreferences(this).GetBoolean(SkFilterPrefix + key, standard);
    }

    private void SkStore(string key, bool value)
    {
      PreferenceManager.GetDefaultSharedPreferences(this).Edit().PutBoolean(SkFilterPrefix + key, value).Apply();
    }

    /// <summary>Puts the head's filters into a search.</summary>
    private void SkLoadFilters(SearchParameters sp)
    {
      var standard = new SearchParameters();
      foreach (var field in SkFields)
        field.Set(sp, SkStored(field.Key, field.Get(standard)));
      sp.ExcludeExpired = SkStored("expired", standard.ExcludeExpired);
    }

    /// <summary>Makes the head's filters what a search from the form asked for.</summary>
    private void SkStoreFilters(SearchParameters sp)
    {
      foreach (var field in SkFields)
        SkStore(field.Key, field.Get(sp));
      SkStore("expired", sp.ExcludeExpired);
    }

    private static bool SkCaseSensitive(SearchParameters sp)
    {
      StringComparison mode = sp.ComparisonMode;
      return mode != StringComparison.CurrentCultureIgnoreCase &&
             mode != StringComparison.InvariantCultureIgnoreCase &&
             mode != StringComparison.OrdinalIgnoreCase;
    }

    protected override List<keepass2android.Theming.SkFilterGroup> SkFilterGroups()
    {
      var standard = new SearchParameters();

      var show = new keepass2android.Theming.SkFilterGroup
      {
        Key = "show",
        Title = GetString(Resource.String.sk_filter_show_only),
        IconRes = Resource.Drawable.sk_ic_filter,
        Colour = keepass2android.Theming.ThemeSlot.FilterGroupShow
      };
      show.Items.Add(new keepass2android.Theming.SkFilterItem
      {
        Key = "expired",
        Label = GetString(Resource.String.sk_filter_exclude_expired),
        IconRes = Resource.Drawable.baseline_schedule_24,
        Default = standard.ExcludeExpired,
        IsOn = () => SkStored("expired", standard.ExcludeExpired),
        Set = on => SkStore("expired", on),
        Explain = GetString(Resource.String.sk_filter_explain_expired)
      });

      var searchIn = new keepass2android.Theming.SkFilterGroup
      {
        Key = "in",
        Title = GetString(Resource.String.sk_filter_search_in),
        IconRes = Resource.Drawable.baseline_search_24,
        Colour = keepass2android.Theming.ThemeSlot.FilterGroupSearchIn
      };
      foreach (var field in SkFields)
      {
        var f = field;
        bool normal = f.Get(standard);
        string label = GetString(f.LabelRes);
        searchIn.Items.Add(new keepass2android.Theming.SkFilterItem
        {
          Key = f.Key,
          Label = label,
          IconRes = f.IconRes,
          Default = normal,
          IsOn = () => SkStored(f.Key, normal),
          Set = on => SkStore(f.Key, on),
          Explain = GetString(Resource.String.sk_filter_explain_in, label)
        });
      }

      // The search modes of the "Advanced Search" form are no filters: they have no chip in the
      // fold-under. While one is on, a token says so, and its ✕ switches it off.
      var modes = new keepass2android.Theming.SkFilterGroup
      {
        Key = "mode",
        Title = "",
        IconRes = Resource.Drawable.baseline_search_24,
        Colour = keepass2android.Theming.ThemeSlot.FilterMode,
        Hidden = true
      };
      modes.Items.Add(new keepass2android.Theming.SkFilterItem
      {
        Key = "regex",
        Label = GetString(Resource.String.regular_expression),
        IconRes = Resource.Drawable.baseline_explicit_24,
        Default = false,
        IsOn = () => _skParams != null && _skParams.RegularExpression,
        Set = on => { if (_skParams != null) _skParams.RegularExpression = on; },
        Explain = GetString(Resource.String.sk_filter_explain_mode)
      });
      modes.Items.Add(new keepass2android.Theming.SkFilterItem
      {
        Key = "case",
        Label = GetString(Resource.String.caseSensitive),
        IconRes = Resource.Drawable.baseline_edit_24,
        Default = false,
        IsOn = () => _skParams != null && SkCaseSensitive(_skParams),
        Set = on =>
        {
          if (_skParams != null)
            _skParams.ComparisonMode = on ? StringComparison.InvariantCulture : StringComparison.InvariantCultureIgnoreCase;
        },
        Explain = GetString(Resource.String.sk_filter_explain_mode)
      });

      return new List<keepass2android.Theming.SkFilterGroup> { show, searchIn, modes, SkSortGroup() };
    }

    /// <summary>Searches again with the query and modes of the last search and the filters as they stand.</summary>
    private void SkRequery(string text)
    {
      if (_skParams == null || IsFinishing || !App.Kp2a.DatabaseIsUnlocked)
        return;
      if (text != null)
        _skParams.SearchString = text;
      SkLoadFilters(_skParams);
      Query(_skParams);
    }

    protected override void SkOnFilterChanged()
    {
      SkRequery(null);
    }

    protected override bool SkOnSearchTextChanged(string text)
    {
      if (_filterHead == null)
        return false;
      if (_filterHead.SettingText)
        return true;
      // Narrow as it is typed — not a regular expression, which is not valid until it is finished.
      int typing = ++_skTyping;
      if (!String.IsNullOrEmpty(text) && _skParams != null && !_skParams.RegularExpression)
      {
        _filterHead.SearchView?.PostDelayed(() =>
        {
          if (typing == _skTyping)
            SkRequery(text);
        }, 300);
      }
      return true;
    }

    protected override bool SkOnSearchSubmitted(string query)
    {
      if (_filterHead == null || _skParams == null)
        return false;
      ++_skTyping;
      SkRequery(query);
      _filterHead.SearchView?.ClearFocus();
      return true;
    }

    /// <summary>After a search: the title without the query, the query in the field, the count, the empty line.</summary>
    private void SkAfterQuery(SearchParameters searchParams, bool empty)
    {
      if (_filterHead == null)
        return;
      try
      {
        SupportActionBar.Title = GetString(Resource.String.search_results);
        _filterHead.SetQueryText(searchParams.SearchString);
        int found = Group == null ? 0 : (int)Group.Entries.UCount;
        int total = App.Kp2a.OpenDatabases.Sum(db => db.EntriesById.Count);
        _filterHead.SetCount(found, total);
        _filterHead.SetEmptyNote(empty);
        _filterHead.Refresh();
      }
      catch (Exception e)
      {
        Kp2aLog.Log("Theme: filter head after search failed: " + e);
      }
    }

    // Fork (白い熊 鍵暗号 UI): the platform context menu (OnCreateContextMenu / OnContextItemSelected)
    // that stood here was dead — no list registers for it, long-press starts the selection bar, and
    // its rows are not ClickViews. Removed, so that no menu the theme cannot draw can come back;
    // a long-press menu is an AppCompat PopupMenu shown through SkMenuPills.Show.


    public override bool OnSearchRequested()
    {
      Intent i = new Intent(this, typeof(SearchActivity));
      this.AppTask.ToIntent(i);
      i.SetFlags(ActivityFlags.ForwardResult);
      StartActivity(i);
      return true;
    }

    public override bool IsSearchResult
    {
      get { return true; }
    }
  }
}

