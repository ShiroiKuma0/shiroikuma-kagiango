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
using Stopwatch = System.Diagnostics.Stopwatch;
using System.Linq;
using System.Reflection;
using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Preference;

namespace keepass2android
{
    /// <summary>
    /// Fork diagnostic (UI page → Diagnostics → Leak trace, off by default): finds screens that stay in
    /// memory after they were destroyed, and what holds them. EMUI hides the app's own logcat lines and
    /// refuses a heap dump of a release build, so this keeps a weak reference to every activity and, a
    /// few seconds after one is destroyed, forces a full managed + Java collection. A destroyed activity
    /// that survives is reported once with every route of fields leading to it, found by walking the
    /// managed object graph from four kinds of root: the app's static fields, the runtime's timers and
    /// queued work, the live activities, and every C# object Android itself keeps alive (a listener, a
    /// receiver, a runnable — these are what holds a screen when no static field does). A leak with no
    /// route at all is held by a plain Java reference. The trace also records what the app did (screens
    /// created and destroyed, lock, database closed, memory trimmed) and when a leaked screen was freed
    /// again, because what frees it points at what held it.
    /// The search for holders runs on a thread of its own and keeps to the kinds of object that can hold
    /// a screen — the app's own, those with a Java side, callbacks, collections, tasks and timers. It
    /// stays out of the runtime's weak tables and handles: 1.16-r2+002 walked into them on the main
    /// thread and ended the process with a native crash in eight searches out of nine. A line is written
    /// before the search starts, and a search that did not finish switches the search off in the next
    /// process, until the trace is switched off and on again.
    /// Writes &lt;external-files&gt;/diag/kagiango-leaks_&lt;yyyy-MM-dd&gt;.txt.
    /// </summary>
    public class LeakTracer : Java.Lang.Object, Application.IActivityLifecycleCallbacks
    {
        public const string PrefKey = "diag_leaks";
        private const string PrefSearchRunning = "diag_leaks_search_running";
        private const string PrefSearchOff = "diag_leaks_search_off";

        private const long CheckDelayMs = 5000;
        private const long MaxDayBytes = 8 * 1024 * 1024;
        private const int MaxNodes = 600_000;
        private const int MaxEdges = 3_000_000;
        private const int MaxParentsPerNode = 64;
        private const int MaxRoutesPerScreen = 25;
        private const long MaxWalkMs = 8000;
        private const long MaxLibraryRootsMs = 6000;
        private const long PollMs = 30_000;
        // Later looks, counted from the first: by the second, what holds a screen for a moment only (a
        // running delay, a posted callback) is gone. The trace of 2026-12-13 found every screen still
        // held at the second look and let go an hour later, when the idle app at last collected by
        // itself — so two more looks, each with a forced collection, say how long the hold really is.
        private static readonly long[] LookAfterMs = { 0, 30_000, 5 * 60_000, 20 * 60_000 };
        // Not a diagnostic: this long after the app left the front it collects once, see Tidy.
        private const long TidyDelayMs = 3 * 60_000;

        private class Tracked
        {
            public WeakReference<Activity> Ref;
            public string Name;
            public DateTime Created;
            public DateTime? Destroyed;
            public bool Reported;
            public int Looks;
            public DateTime FirstLook;
        }

        private static LeakTracer _instance;

        private readonly Application _app;
        private readonly Handler _handler = new Handler(Looper.MainLooper);
        private readonly List<Tracked> _tracked = new List<Tracked>();
        private int _serial;
        private Java.Lang.Runnable _checkRunnable;
        private Java.Lang.Runnable _tidyRunnable;
        private bool _pollPending;
        private volatile bool _searching;
        private readonly object _writeLock = new object();
        private int _started;
        private DateTime _lastLook = DateTime.Now;

        private LeakTracer(Application app)
        {
            _app = app;
        }

        public static void Install(Application app)
        {
            try
            {
                _instance = new LeakTracer(app);
                _instance._checkRunnable = new Java.Lang.Runnable(_instance.Check);
                _instance._tidyRunnable = new Java.Lang.Runnable(_instance.Tidy);
                app.RegisterActivityLifecycleCallbacks(_instance);
                MigrateOldTrace(app);
                _instance.NoteUnfinishedSearch();
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: install failed: " + e);
            }
        }

        public static bool IsEnabled(Context ctx) =>
            PreferenceManager.GetDefaultSharedPreferences(ctx).GetBoolean(PrefKey, false);

        /// <summary>
        /// A search that was started and never finished took the process with it. Say so, and leave the
        /// search off: the trace then still lists the leaked screens, without their holders.
        /// </summary>
        private void NoteUnfinishedSearch()
        {
            try
            {
                var prefs = PreferenceManager.GetDefaultSharedPreferences(_app);
                if (!prefs.GetBoolean(PrefSearchRunning, false))
                    return;
                prefs.Edit().PutBoolean(PrefSearchRunning, false).PutBoolean(PrefSearchOff, true).Commit();
                if (IsEnabled(_app))
                    Write("the holder search did not finish in the previous process, which ended during it — " +
                          "the search is off until the leak trace is switched off and on again");
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: unfinished-search note failed: " + e);
            }
        }

        public static void SetEnabled(Context ctx, bool value)
        {
            PreferenceManager.GetDefaultSharedPreferences(ctx).Edit().PutBoolean(PrefKey, value)
                .PutBoolean(PrefSearchOff, false).PutBoolean(PrefSearchRunning, false).Apply();
            if (value)
            {
                string version = "?";
                try
                {
                    version = ctx.PackageManager.GetPackageInfo(ctx.PackageName, 0).VersionName;
                }
                catch (Exception) { }
                _instance?.Write("diag leaks on, " + version);
            }
        }

        /// <summary>Records something the app did, so that a later "freed" line can be set against it.</summary>
        public static void Note(string what)
        {
            var i = _instance;
            if (i == null)
                return;
            try
            {
                if (IsEnabled(i._app))
                    i.Write("event: " + what);
            }
            catch (Exception)
            {
                // diagnostics must never break the app
            }
        }

        public static string DiagDir(Context ctx)
        {
            string root = ctx.GetExternalFilesDir(null)?.AbsolutePath;
            return root == null ? null : System.IO.Path.Combine(root, "diag");
        }

        /// <summary>The 1.15-r3+017 trace sat at the files root as leak-trace.txt; move it in.</summary>
        private static void MigrateOldTrace(Context ctx)
        {
            try
            {
                string root = ctx.GetExternalFilesDir(null)?.AbsolutePath;
                string dir = DiagDir(ctx);
                if (root == null || dir == null)
                    return;
                foreach (string name in new[] { "leak-trace.txt.1", "leak-trace.txt" })
                {
                    string old = System.IO.Path.Combine(root, name);
                    if (!System.IO.File.Exists(old))
                        continue;
                    System.IO.Directory.CreateDirectory(dir);
                    string day = System.IO.File.GetLastWriteTime(old).ToString("yyyy-MM-dd");
                    string target = System.IO.Path.Combine(dir, "kagiango-leaks_" + day + ".txt");
                    string text = System.IO.File.ReadAllText(old);
                    if (System.IO.File.Exists(target))
                        text += System.IO.File.ReadAllText(target);
                    System.IO.File.WriteAllText(target, text);
                    System.IO.File.Delete(old);
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: migration failed: " + e);
            }
        }

        public void OnActivityCreated(Activity activity, Bundle savedInstanceState)
        {
            _tracked.Add(new Tracked
            {
                Ref = new WeakReference<Activity>(activity),
                Name = activity.GetType().Name + "#" + (++_serial),
                Created = DateTime.Now
            });
            Note("created " + _tracked[_tracked.Count - 1].Name);
        }

        public void OnActivityDestroyed(Activity activity)
        {
            foreach (var t in _tracked)
            {
                if (t.Destroyed == null && t.Ref.TryGetTarget(out var a) && ReferenceEquals(a, activity))
                {
                    t.Destroyed = DateTime.Now;
                    Note("destroyed " + t.Name + (activity.IsFinishing ? "" : " (not finishing)"));
                    break;
                }
            }
            // a screen destroyed while the app is already in the background (closed by the lock) would
            // otherwise never get the background collection, which is set off by leaving the front
            if (_started == 0 && _tidyRunnable != null)
            {
                _handler.RemoveCallbacks(_tidyRunnable);
                _handler.PostDelayed(_tidyRunnable, TidyDelayMs);
            }
            // counted from the last destroy, not the first: a check that ran a second after a screen
            // was destroyed used to pass it over, and nothing looked at that screen again
            if (IsEnabled(_app))
                ScheduleCheck(CheckDelayMs);
        }

        private void ScheduleCheck(long delayMs)
        {
            if (_checkRunnable == null)
                return;
            _handler.RemoveCallbacks(_checkRunnable);
            _handler.PostDelayed(_checkRunnable, delayMs);
        }

        private void Check()
        {
            try
            {
                if (!IsEnabled(_app))
                    return;
                for (int i = 0; i < 3; i++)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Java.Lang.Runtime.GetRuntime()?.Gc();
                }
                GC.Collect();

                ReportFreed("at a forced collection");
                var now = DateTime.Now;
                var destroyed = _tracked.Where(t => t.Destroyed != null).ToList();
                var leaked = destroyed
                    .Where(t => (now - t.Destroyed.Value).TotalMilliseconds >= CheckDelayMs - 500)
                    .ToList();
                var alive = _tracked.Where(t => t.Destroyed == null).Select(t => t.Name);

                Write("live=[" + string.Join(", ", alive) + "]"
                      + " leaked=" + leaked.Count
                      + (leaked.Any()
                          ? " [" + string.Join(", ", leaked.Select(t =>
                              t.Name + " created " + t.Created.ToString("HH:mm:ss") +
                              " destroyed " + t.Destroyed.Value.ToString("HH:mm:ss"))) + "]"
                          : ""));

                // first look at once, the later ones when their time has come
                var first = leaked.Where(t => t.Looks == 0).ToList();
                var later = leaked.Where(t => t.Looks > 0 && t.Looks < LookAfterMs.Length &&
                                              (now - t.FirstLook).TotalMilliseconds >= LookAfterMs[t.Looks] - 1000).ToList();
                if (first.Count + later.Count > 0 && StartSearch(first, later))
                {
                    foreach (var t in first)
                    {
                        t.Looks = 1;
                        t.FirstLook = now;
                        t.Reported = true;
                    }
                    foreach (var t in later)
                        t.Looks++;
                }

                // a screen destroyed a moment ago was passed over: come back for it
                if (destroyed.Count > leaked.Count)
                    ScheduleCheck(CheckDelayMs);
                else
                {
                    var waits = leaked.Where(t => t.Looks > 0 && t.Looks < LookAfterMs.Length)
                        .Select(t => LookAfterMs[t.Looks] - (long)(now - t.FirstLook).TotalMilliseconds).ToList();
                    if (leaked.Any(t => t.Looks == 0))
                        waits.Add(CheckDelayMs);
                    if (waits.Count > 0)
                        ScheduleCheck(Math.Max(1000, waits.Min()));
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: check failed: " + e);
            }
            SchedulePoll();
        }

        /// <summary>
        /// Not a diagnostic, and not behind the switch. A screen that was destroyed stays in memory
        /// until both runtimes collect, and an app idling in the background does not collect for an hour
        /// or more: the trace of 2026-12-13 shows 4 and then 9 destroyed screens kept for 1 h 09 min and
        /// 1 h 23 min and then let go all at once, with nothing of the app's holding them. So a few
        /// minutes after the app left the front it collects once. The pause falls where nobody sees it.
        /// </summary>
        private void Tidy()
        {
            try
            {
                if (_started > 0)
                    return;
                for (int i = 0; i < 2; i++)
                {
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    Java.Lang.Runtime.GetRuntime()?.Gc();
                }
                GC.Collect();
                if (IsEnabled(_app))
                {
                    Write("event: background collection");
                    ReportFreed("at the background collection");
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: background collection failed: " + e);
            }
        }

        /// <summary>
        /// Hands the search to a thread of its own, so that it can neither stall the screen nor, should
        /// it fail, do so in the middle of a touch. False when it could not be started; the screens are
        /// then looked at again at the next check.
        /// </summary>
        private bool StartSearch(List<Tracked> first, List<Tracked> later)
        {
            var prefs = PreferenceManager.GetDefaultSharedPreferences(_app);
            if (prefs.GetBoolean(PrefSearchOff, false))
            {
                Write("  holders not searched: the search is off, it did not finish in an earlier process");
                return true;
            }
            if (_searching)
                return false;

            // everything the thread needs is taken here, on the main thread, which owns the list
            var targets = new List<KeyValuePair<object, string>>();
            foreach (var t in first)
                if (t.Ref.TryGetTarget(out var a))
                    targets.Add(new KeyValuePair<object, string>(a, t.Name));
            foreach (var t in later)
                if (t.Ref.TryGetTarget(out var a))
                    targets.Add(new KeyValuePair<object, string>(a, t.Name + " (look " + (t.Looks + 1) + ", held " +
                                                                    Span(DateTime.Now - t.Destroyed.Value) + ")"));
            var screens = new List<KeyValuePair<object, string>>();
            foreach (var t in _tracked)
                if (t.Ref.TryGetTarget(out var a))
                    screens.Add(new KeyValuePair<object, string>(a, (t.Destroyed == null ? "live " : "leaked ") + t.Name));
            if (targets.Count == 0)
                return true;

            _searching = true;
            Write("  search started: " + targets.Count + " screen(s)");
            // written through before the search, so that the next process knows if this one died in it
            prefs.Edit().PutBoolean(PrefSearchRunning, true).Commit();
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    foreach (string line in FindHolders(targets, screens))
                        Write("  " + line);
                }
                catch (Exception e)
                {
                    Write("  search failed: " + e.GetType().Name + ": " + e.Message);
                }
                finally
                {
                    try { prefs.Edit().PutBoolean(PrefSearchRunning, false).Commit(); }
                    catch (Exception) { }
                    _searching = false;
                }
            })
            { IsBackground = true, Name = "kagiango-leak-search" };
            thread.Start();
            return true;
        }

        /// <summary>
        /// Drops the screens that are gone and says so for those that had been reported as leaked. The
        /// poll below calls it without forcing a collection, so the time is the moment the runtime let
        /// go by itself, to within half a minute.
        /// </summary>
        private void ReportFreed(string how)
        {
            var now = DateTime.Now;
            var gone = _tracked.Where(t => !t.Ref.TryGetTarget(out _)).ToList();
            if (gone.Count > 0)
            {
                _tracked.RemoveAll(t => gone.Contains(t));
                var leaked = gone.Where(t => t.Reported && t.Destroyed != null).ToList();
                if (leaked.Count > 0)
                    Write("freed " + leaked.Count + " " + how + ", between " + _lastLook.ToString("HH:mm:ss") +
                          " and " + now.ToString("HH:mm:ss") + " [" + string.Join(", ", leaked.Select(t =>
                              t.Name + " held " + Span(now - t.Destroyed.Value))) + "]");
            }
            _lastLook = now;
        }

        private static string Span(TimeSpan t) =>
            t.TotalHours >= 1 ? ((int)t.TotalHours) + "h" + t.Minutes.ToString("00") + "m"
                              : t.Minutes + "m" + t.Seconds.ToString("00") + "s";

        private void SchedulePoll()
        {
            if (_pollPending || !_tracked.Any(t => t.Destroyed != null))
                return;
            _pollPending = true;
            _handler.PostDelayed(Poll, PollMs);
        }

        private void Poll()
        {
            _pollPending = false;
            try
            {
                if (IsEnabled(_app))
                    ReportFreed("by itself");
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: poll failed: " + e);
            }
            SchedulePoll();
        }

        // ---- holder search ----------------------------------------------------------------------

        private sealed class Edge
        {
            public object Parent;
            public string Name;
        }

        private static readonly Dictionary<Type, FieldInfo[]> FieldCache = new Dictionary<Type, FieldInfo[]>();

        private static FieldInfo[] InstanceFields(Type t)
        {
            if (FieldCache.TryGetValue(t, out var f))
                return f;
            var list = new List<FieldInfo>();
            for (Type c = t; c != null && c != typeof(object); c = c.BaseType)
            {
                // overlapping fields: what reads as a reference there may be anything
                if (c.IsExplicitLayout)
                    continue;
                foreach (var fi in c.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic |
                                               BindingFlags.DeclaredOnly))
                {
                    if (!IsLeaf(fi.FieldType))
                        list.Add(fi);
                }
            }
            f = list.ToArray();
            FieldCache[t] = f;
            return f;
        }

        private static bool IsLeaf(Type t) =>
            t.IsPrimitive || t.IsEnum || t.IsPointer || t.IsByRef || t.IsByRefLike || t.IsFunctionPointer ||
            t == typeof(string) || t == typeof(IntPtr) ||
            t == typeof(UIntPtr) || t == typeof(decimal) || t == typeof(DateTime) || t == typeof(TimeSpan) ||
            t == typeof(Guid) || typeof(MemberInfo).IsAssignableFrom(t) || typeof(Assembly).IsAssignableFrom(t) ||
            (t.IsArray && IsLeaf(t.GetElementType()));

        private static readonly Dictionary<Type, bool> DescendCache = new Dictionary<Type, bool>();

        /// <summary>
        /// The fence: the search reads the fields only of objects that can hold a screen and are safe to
        /// read. Everything else is a dead end — above all the runtime's weak tables, dependent handles
        /// and ephemerons, which the collector rewrites under a reader and which hold nothing alive.
        /// </summary>
        private static bool SkipDescending(object o)
        {
            Type t = o.GetType();
            lock (DescendCache)
            {
                if (DescendCache.TryGetValue(t, out bool known))
                    return !known;
            }
            bool may = MayDescend(t);
            lock (DescendCache)
                DescendCache[t] = may;
            return !may;
        }

        // Namespaces whose objects hold no screen and wrap native state.
        private static readonly string[] ClosedNamespaces =
        {
            "System.Reflection", "System.Runtime.InteropServices", "System.Runtime.Loader", "System.Globalization",
            "System.Text", "System.Resources", "System.IO", "System.Net", "System.Security",
            "System.Diagnostics", "Internal", "Interop", "Microsoft.Win32",
        };

        private static bool MayDescend(Type t)
        {
            string ns = t.Namespace ?? "";
            string full = t.FullName ?? t.Name;
            if (full.Contains("ConditionalWeakTable") || full.Contains("DependentHandle") ||
                full.Contains("Ephemeron") || full.Contains("WeakReference") || full.Contains("GCHandle"))
                return false;
            if (typeof(System.Threading.Thread).IsAssignableFrom(t) || typeof(Type).IsAssignableFrom(t) ||
                typeof(System.Runtime.InteropServices.SafeHandle).IsAssignableFrom(t))
                return false;
            // the database model holds thousands of objects and never an activity
            if (ns.StartsWith("KeePassLib", StringComparison.Ordinal))
                return false;
            if (t.IsArray)
                return MayDescendElement(t.GetElementType());
            foreach (string closed in ClosedNamespaces)
                if (ns == closed || ns.StartsWith(closed + ".", StringComparison.Ordinal))
                    return false;
            // Since +007 everything else is open. The narrower fence of +003 let the search see only the
            // app's own objects, and the heap dump of 2026-12-14 showed the holder to be a C# root that
            // such a search cannot reach — so the statics of every library are roots now, and the walk
            // has to be able to follow what they hold.
            return true;
        }

        /// <summary>
        /// Reading a static field runs its type's initialiser if that has not run yet. A type without
        /// one is always safe to read. With one, the types that bind a Java class are left alone (their
        /// initialisers look the Java class up), and so are the closed namespaces.
        /// </summary>
        private static bool MayReadStatics(Type t)
        {
            if (t.IsInterface || t.IsEnum || t.ContainsGenericParameters)
                return false;
            ConstructorInfo init;
            try { init = t.TypeInitializer; }
            catch (Exception) { return false; }
            if (init == null)
                return true;
            if (typeof(Java.Interop.IJavaPeerable).IsAssignableFrom(t))
                return false;
            string ns = t.Namespace ?? "";
            foreach (string closed in ClosedNamespaces)
                if (ns == closed || ns.StartsWith(closed + ".", StringComparison.Ordinal))
                    return false;
            return !ns.StartsWith("System.Runtime.Intrinsics", StringComparison.Ordinal) &&
                   !ns.StartsWith("System.Numerics", StringComparison.Ordinal);
        }

        private static bool MayDescendElement(Type e)
        {
            if (e == null || IsLeaf(e))
                return false;
            // an array of anything the fence may not rule out by its declared type: decided per element
            if (e == typeof(object) || e.IsInterface || e.IsAbstract)
                return true;
            return MayDescend(e);
        }


        // Roots in the order a reader wants them: a static field or a runtime queue is a holder for
        // certain; an Android-held callback is one only if Android still holds it; a view listener is
        // nearly always the screen's own and is listed last.
        private const int RankStatic = 0, RankLibrary = 1, RankRuntime = 2, RankLive = 3, RankLeaked = 4, RankPeer = 5, RankViewPeer = 6;

        private static readonly string[] RuntimeRootTypes =
        {
            "System.Threading.TimerQueue", "System.Threading.ThreadPool", "System.Threading.ThreadPoolWorkQueue",
            "System.Threading.Tasks.TaskScheduler", "System.Threading.SynchronizationContext",
        };

        private static readonly string[] AndroidRootTypes =
        {
            "Java.Lang.Thread+RunnableImplementor", "Android.App.SyncContext",
        };

        private IEnumerable<string> FindHolders(List<KeyValuePair<object, string>> targets,
                                                List<KeyValuePair<object, string>> screens)
        {
            var cmp = ReferenceEqualityComparer.Instance;
            var targetNames = new Dictionary<object, string>(cmp);
            foreach (var t in targets)
                targetNames[t.Key] = t.Value;

            var rootLabel = new Dictionary<object, string>(cmp);
            var rootRank = new Dictionary<object, int>(cmp);
            var seen = new HashSet<object>(cmp);
            var queue = new Queue<object>();
            // every edge, turned round: child -> the objects with a field pointing at it
            var parents = new Dictionary<object, List<Edge>>(cmp);
            int edges = 0;
            var sw = Stopwatch.StartNew();

            void AddRoot(object o, string label, int rank)
            {
                if (o == null || IsLeaf(o.GetType()) || targetNames.ContainsKey(o))
                    return;
                if (!rootLabel.ContainsKey(o))
                {
                    rootLabel[o] = label;
                    rootRank[o] = rank;
                }
                if (seen.Add(o))
                    queue.Enqueue(o);
            }

            void Link(object child, object parent, string name)
            {
                if (child == null || IsLeaf(child.GetType()))
                    return;
                if (edges < MaxEdges)
                {
                    if (!parents.TryGetValue(child, out var list))
                        parents[child] = list = new List<Edge>(1);
                    if (list.Count < MaxParentsPerNode || targetNames.ContainsKey(child))
                    {
                        list.Add(new Edge { Parent = parent, Name = name });
                        edges++;
                    }
                }
                if (seen.Add(child))
                    queue.Enqueue(child);
            }

            void AddStatics(Type type, string prefix, int rank)
            {
                if (type == null || type.ContainsGenericParameters)
                    return;
                FieldInfo[] statics;
                try
                {
                    statics = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                                             BindingFlags.DeclaredOnly);
                }
                catch (Exception) { return; }
                foreach (var fi in statics)
                {
                    if (fi.IsLiteral || IsLeaf(fi.FieldType))
                        continue;
                    try { AddRoot(fi.GetValue(null), prefix + type.Name + "." + fi.Name, rank); }
                    catch (Exception) { }
                }
            }

            // roots 1: every static field of the app's own assemblies
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string an = asm.GetName().Name ?? "";
                if (!(an.StartsWith("keepass2android", StringComparison.OrdinalIgnoreCase) ||
                      an.StartsWith("Kp2a", StringComparison.OrdinalIgnoreCase)))
                    continue;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                foreach (var type in types)
                    AddStatics(type, "static ", RankStatic);
            }
            // roots 1b: the static fields of every other loaded library — the runtime's, the Android
            // binding's, AndroidX's. What holds a screen there is not ours, but only so can it be named.
            int libraryTypes = 0;
            bool libraryCut = false;
            int rootsBefore = rootLabel.Count;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (libraryCut)
                    break;
                string an;
                try
                {
                    if (asm.IsDynamic)
                        continue;
                    an = asm.GetName().Name ?? "";
                }
                catch (Exception) { continue; }
                if (an.StartsWith("keepass2android", StringComparison.OrdinalIgnoreCase) ||
                    an.StartsWith("Kp2a", StringComparison.OrdinalIgnoreCase))
                    continue;
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                catch (Exception) { continue; }
                foreach (var type in types)
                {
                    if (sw.ElapsedMilliseconds > MaxLibraryRootsMs)
                    {
                        libraryCut = true;
                        break;
                    }
                    bool read;
                    try { read = MayReadStatics(type); }
                    catch (Exception) { read = false; }
                    if (!read)
                        continue;
                    libraryTypes++;
                    AddStatics(type, "library " + an + ": ", RankLibrary);
                }
            }
            int libraryRoots = rootLabel.Count - rootsBefore;
            // roots 2: the runtime's timers and queued work, and Android's posted runnables, by name —
            // most of them have an initialiser in a closed namespace and are not read above.
            foreach (string name in RuntimeRootTypes)
            {
                try { AddStatics(typeof(object).Assembly.GetType(name, false), "runtime ", RankRuntime); }
                catch (Exception) { }
            }
            foreach (string name in AndroidRootTypes)
            {
                try { AddStatics(typeof(Java.Lang.Object).Assembly.GetType(name, false), "runtime ", RankRuntime); }
                catch (Exception) { }
            }
            // roots 3: the activities that are still alive, and the leaked ones already reported
            foreach (var screen in screens)
                AddRoot(screen.Key, screen.Value,
                        screen.Value.StartsWith("live ", StringComparison.Ordinal) ? RankLive : RankLeaked);
            // roots 4: every C# object that has a Java side. Android keeps such an object alive for as
            // long as it holds the Java side — a registered receiver, a posted runnable, a listener.
            int peerCount = 0;
            try
            {
                foreach (var info in Java.Interop.JniEnvironment.Runtime.ValueManager.GetSurfacedPeers())
                {
                    if (info.SurfacedPeer == null || !info.SurfacedPeer.TryGetTarget(out var peer) || peer == null)
                        continue;
                    if (ReferenceEquals(peer, this) || ReferenceEquals(peer, _checkRunnable) ||
                        ReferenceEquals(peer, _tidyRunnable))
                        continue;
                    peerCount++;
                    string ns = peer.GetType().Namespace ?? "";
                    bool viewish = peer is Android.Views.View || ns == "Android.Views" || ns == "Android.Widget" ||
                                   ns.StartsWith("AndroidX.", StringComparison.Ordinal) ||
                                   ns.StartsWith("Google.Android.Material", StringComparison.Ordinal);
                    AddRoot(peer, "java-held " + ShortType(peer), viewish ? RankViewPeer : RankPeer);
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("LeakTracer: peers failed: " + e);
            }
            // the leaked screens themselves are walked too, so that a route through one shows
            foreach (object target in targetNames.Keys)
                if (seen.Add(target))
                    queue.Enqueue(target);

            int nodes = 0;
            bool truncated = false;
            var walk = Stopwatch.StartNew();
            while (queue.Count > 0)
            {
                if (++nodes > MaxNodes || walk.ElapsedMilliseconds > MaxWalkMs)
                {
                    truncated = true;
                    break;
                }
                object o = queue.Dequeue();
                if (SkipDescending(o))
                    continue;
                try
                {
                    if (o is Array arr)
                    {
                        int i = 0;
                        foreach (object el in arr)
                        {
                            if (el != null)
                                Link(el, o, "[" + i + "]");
                            if (++i > 50_000) break;
                        }
                        continue;
                    }
                    foreach (var fi in InstanceFields(o.GetType()))
                    {
                        object v;
                        try { v = fi.GetValue(o); }
                        catch (Exception) { continue; }
                        Link(v, o, fi.Name);
                    }
                }
                catch (Exception) { }
            }

            var lines = new List<string>();
            foreach (var kv in targetNames)
            {
                // backwards from the screen to every root that reaches it; a root ends its route
                var toward = new Dictionary<object, Edge>(cmp);
                var visited = new HashSet<object>(cmp) { kv.Key };
                var back = new Queue<object>();
                back.Enqueue(kv.Key);
                var hit = new List<object>();
                while (back.Count > 0 && visited.Count < MaxNodes)
                {
                    object n = back.Dequeue();
                    if (!ReferenceEquals(n, kv.Key) && rootLabel.ContainsKey(n))
                    {
                        hit.Add(n);
                        continue;
                    }
                    if (!parents.TryGetValue(n, out var ps))
                        continue;
                    foreach (var e in ps)
                    {
                        if (!visited.Add(e.Parent))
                            continue;
                        toward[e.Parent] = new Edge { Parent = n, Name = e.Name };
                        back.Enqueue(e.Parent);
                    }
                }

                if (hit.Count == 0)
                {
                    lines.Add(kv.Value + ": no managed route" + (truncated ? " (search truncated)" : "")
                              + " — held by a plain Java reference, or from a thread's stack");
                    continue;
                }

                // one line per distinct route, the same route through several objects counted once
                var routes = new Dictionary<string, int[]>();   // text -> { rank, count }
                foreach (object root in hit)
                {
                    var steps = new List<string>();
                    object cur = root;
                    while (!ReferenceEquals(cur, kv.Key) && toward.TryGetValue(cur, out var e) && steps.Count < 40)
                    {
                        steps.Add("." + e.Name + (ReferenceEquals(e.Parent, kv.Key) ? "" : " → " + ShortType(e.Parent)));
                        cur = e.Parent;
                    }
                    string text = rootLabel[root] + " " + string.Join(" ", steps);
                    if (routes.TryGetValue(text, out var rc))
                        rc[1]++;
                    else
                        routes[text] = new[] { rootRank[root], 1 };
                }
                var ordered = routes.OrderBy(r => r.Value[0]).ThenByDescending(r => r.Value[1]).ToList();
                lines.Add(kv.Value + " reached by " + ordered.Count + " route(s):");
                foreach (var r in ordered.Take(MaxRoutesPerScreen))
                    lines.Add("    " + (r.Value[1] > 1 ? r.Value[1] + "x " : "") + r.Key);
                if (ordered.Count > MaxRoutesPerScreen)
                    lines.Add("    … and " + (ordered.Count - MaxRoutesPerScreen) + " more, all " +
                              (ordered.Skip(MaxRoutesPerScreen).All(r => r.Value[0] == RankViewPeer)
                                  ? "view listeners" : "lower in this order"));
            }
            lines.Add("search: " + nodes + " objects, " + edges + " references, " + peerCount + " java-held, " +
                      libraryRoots + " library statics of " + libraryTypes + " types" + (libraryCut ? " (cut short)" : "") + ", " +
                      sw.ElapsedMilliseconds + " ms" + (truncated ? ", truncated" : ""));
            return lines;
        }

        private static string ShortType(object o)
        {
            if (o == null) return "null";
            Type t = o.GetType();
            string n = t.Name;
            if (t.DeclaringType != null) n = t.DeclaringType.Name + "+" + n;
            try
            {
                // a callback is named by the method it calls
                if (o is Delegate d && d.Method != null)
                    n += "(" + (d.Method.DeclaringType?.Name ?? "?") + "." + d.Method.Name + ")";
            }
            catch (Exception) { }
            return n;
        }

        // ---- output -----------------------------------------------------------------------------

        private void Write(string line)
        {
            try
            {
                string dir = DiagDir(_app);
                if (dir == null)
                    return;
                System.IO.Directory.CreateDirectory(dir);
                var now = DateTime.Now;
                string path = System.IO.Path.Combine(dir, "kagiango-leaks_" + now.ToString("yyyy-MM-dd") + ".txt");
                lock (_writeLock)
                {
                    var info = new System.IO.FileInfo(path);
                    if (info.Exists && info.Length > MaxDayBytes)
                        return;
                    System.IO.File.AppendAllText(path, now.ToString("yyyy-MM-dd HH:mm:ss") + " " + line + "\n");
                }
            }
            catch (Exception)
            {
                // diagnostics must never break the app
            }
        }

        public void OnActivityPaused(Activity activity) { }
        public void OnActivityResumed(Activity activity) { }
        public void OnActivitySaveInstanceState(Activity activity, Bundle outState) { }
        public void OnActivityStarted(Activity activity)
        {
            if (_tidyRunnable != null)
                _handler.RemoveCallbacks(_tidyRunnable);
            if (_started++ == 0)
                Note("foreground");
        }
        public void OnActivityStopped(Activity activity)
        {
            _started = Math.Max(0, _started - 1);
            if (_started == 0)
            {
                Note("background");
                if (_tidyRunnable != null)
                {
                    _handler.RemoveCallbacks(_tidyRunnable);
                    _handler.PostDelayed(_tidyRunnable, TidyDelayMs);
                }
            }
        }
    }
}
