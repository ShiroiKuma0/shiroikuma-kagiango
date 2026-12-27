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
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using Android.Content;
using AndroidX.Preference;

namespace keepass2android
{
    /// <summary>
    /// Fork diagnostic (UI page → Diagnostics → Timer trace, off by default): once a minute, lists every
    /// active .NET timer of the process — the code it runs, the object it belongs to, its interval — and
    /// how much work the thread pool did since the last look. Written for the background load of
    /// 2026-12-27: with the app idle, the runtime's timer thread woke about 23 times a second and the
    /// thread pool about 140 times, and nothing in the source explained it. A delay awaited inside an
    /// async method is named by that method's state machine.
    /// The trace runs on one plain thread that sleeps between looks, so that it adds no timer and no
    /// thread-pool work of its own to what it measures. It reads the runtime's private timer lists by
    /// reflection, without their lock: a look that meets a list being changed may miss a timer, which a
    /// minute later is seen again. Writes &lt;external-files&gt;/diag/kagiango-timers_&lt;yyyy-MM-dd&gt;.txt.
    /// </summary>
    public static class TimerTracer
    {
        public const string PrefKey = "diag_timers";
        private const int LookEveryMs = 60_000;
        private const long MaxDayBytes = 8 * 1024 * 1024;
        private const int MaxTimersPerList = 20_000;
        private const int MaxDescribeDepth = 3;

        private static Context _app;
        private static Thread _thread;
        private static readonly object _lock = new object();
        private static long _lastCompleted = -1;
        private static DateTime _lastLook;

        public static bool IsEnabled(Context ctx) =>
            PreferenceManager.GetDefaultSharedPreferences(ctx).GetBoolean(PrefKey, false);

        public static void Install(Context app)
        {
            try
            {
                _app = app.ApplicationContext ?? app;
                if (IsEnabled(_app))
                    Start("app started");
            }
            catch (Exception e)
            {
                Kp2aLog.Log("TimerTracer: install failed: " + e);
            }
        }

        public static void SetEnabled(Context ctx, bool value)
        {
            _app ??= ctx.ApplicationContext ?? ctx;
            PreferenceManager.GetDefaultSharedPreferences(ctx).Edit().PutBoolean(PrefKey, value).Apply();
            if (value)
                Start("switched on");
            else
                Write("diag timers off");
        }

        private static void Start(string why)
        {
            lock (_lock)
            {
                if (_thread != null && _thread.IsAlive)
                    return;
                string version = "?";
                try
                {
                    version = _app.PackageManager.GetPackageInfo(_app.PackageName, 0).VersionName;
                }
                catch (Exception) { }
                Write("diag timers on (" + why + "), " + version);
                _lastCompleted = -1;
                _thread = new Thread(Loop) { IsBackground = true, Name = "kagiango-timer-trace" };
                _thread.Start();
            }
        }

        private static void Loop()
        {
            while (true)
            {
                try
                {
                    if (!IsEnabled(_app))
                        return;
                    Look();
                }
                catch (Exception e)
                {
                    Write("look failed: " + e.GetType().Name + ": " + e.Message);
                }
                Thread.Sleep(LookEveryMs);
            }
        }

        // keeps the runtime's private timer fields through trimming, so that reflection finds them
        [DynamicDependency(DynamicallyAccessedMemberTypes.All, "System.Threading.TimerQueue", "System.Private.CoreLib")]
        [DynamicDependency(DynamicallyAccessedMemberTypes.All, "System.Threading.TimerQueueTimer", "System.Private.CoreLib")]
        [DynamicDependency(DynamicallyAccessedMemberTypes.All, "System.Threading.Tasks.Task", "System.Private.CoreLib")]
        private static void Look()
        {
            var now = DateTime.Now;
            var sb = new StringBuilder();

            long completed = ThreadPool.CompletedWorkItemCount;
            string rate = "";
            if (_lastCompleted >= 0)
            {
                double secs = Math.Max(1, (now - _lastLook).TotalSeconds);
                rate = ", " + ((completed - _lastCompleted) / secs).ToString("0.0") + " work items/s since the last look";
            }
            _lastCompleted = completed;
            _lastLook = now;

            sb.Append("look: ").Append(Timer.ActiveCount).Append(" active timer(s), thread pool ")
              .Append(ThreadPool.ThreadCount).Append(" thread(s), ")
              .Append(ThreadPool.PendingWorkItemCount).Append(" pending").Append(rate)
              .Append(", database ").Append(DatabaseState());

            var timers = ReadTimers(sb);
            var groups = timers.GroupBy(t => t.Key).OrderByDescending(g => g.Count()).ThenBy(g => g.Key);
            foreach (var g in groups)
            {
                var dues = g.Select(t => t.Value).OrderBy(d => d).ToList();
                sb.Append("\n  ").Append(g.Count()).Append(" × ").Append(g.Key)
                  .Append(" — next due in ").Append(Ms(dues.First()));
                if (dues.Count > 1)
                    sb.Append(" … ").Append(Ms(dues.Last()));
            }
            Write(sb.ToString());
        }

        private static string DatabaseState()
        {
            try
            {
                var app = App.Kp2a;
                if (app == null)
                    return "?";
                if (app.QuickLocked)
                    return "quick-locked";
                return app.DatabaseIsUnlocked ? "unlocked" : "closed";
            }
            catch (Exception)
            {
                return "?";
            }
        }

        private static string Ms(long ms) => ms < 0 ? "overdue" : ms < 10_000 ? ms + " ms" : (ms / 1000) + " s";

        /// <summary>Every active timer as (description, ms until it is due).</summary>
        private static List<KeyValuePair<string, long>> ReadTimers(StringBuilder sb)
        {
            var result = new List<KeyValuePair<string, long>>();
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Type queueType = typeof(Timer).Assembly.GetType("System.Threading.TimerQueue");
            Type timerType = typeof(Timer).Assembly.GetType("System.Threading.TimerQueueTimer");
            if (queueType == null || timerType == null)
            {
                sb.Append("\n  timer types not found");
                return result;
            }

            // the queues: whatever static field of TimerQueue holds a TimerQueue or an array of them
            var queues = new List<object>();
            foreach (var f in queueType.GetFields(all).Where(f => f.IsStatic))
            {
                object v = f.GetValue(null);
                if (v is Array arr)
                    queues.AddRange(arr.Cast<object>().Where(o => o != null && queueType.IsInstanceOfType(o)));
                else if (v != null && queueType.IsInstanceOfType(v))
                    queues.Add(v);
            }
            if (queues.Count == 0)
            {
                sb.Append("\n  no timer queue found; static fields: ")
                  .Append(string.Join(", ", queueType.GetFields(all).Where(f => f.IsStatic).Select(f => f.Name)));
                return result;
            }

            var heads = queueType.GetFields(all).Where(f => !f.IsStatic && f.FieldType == timerType).ToList();
            FieldInfo next = timerType.GetField("_next", all);
            FieldInfo callback = timerType.GetField("_timerCallback", all);
            FieldInfo state = timerType.GetField("_state", all);
            FieldInfo period = timerType.GetField("_period", all);
            FieldInfo dueTime = timerType.GetField("_dueTime", all);
            FieldInfo startTicks = timerType.GetField("_startTicks", all);
            FieldInfo canceled = timerType.GetField("_canceled", all);
            if (heads.Count == 0 || next == null || callback == null)
            {
                sb.Append("\n  timer fields not found; queue: ")
                  .Append(string.Join(", ", queueType.GetFields(all).Select(f => f.Name)))
                  .Append("; timer: ").Append(string.Join(", ", timerType.GetFields(all).Select(f => f.Name)));
                return result;
            }

            long nowTicks = Environment.TickCount64;
            foreach (object q in queues)
            {
                foreach (var head in heads)
                {
                    object t = head.GetValue(q);
                    int n = 0;
                    while (t != null && n++ < MaxTimersPerList)
                    {
                        try
                        {
                            if (canceled == null || !(bool)canceled.GetValue(t))
                            {
                                uint per = period == null ? uint.MaxValue : Convert.ToUInt32(period.GetValue(t));
                                long due = -1;
                                if (dueTime != null && startTicks != null)
                                    due = Convert.ToInt64(startTicks.GetValue(t)) + Convert.ToUInt32(dueTime.GetValue(t)) - nowTicks;
                                string what = Describe(callback.GetValue(t), 0) + " | state " +
                                              Describe(state?.GetValue(t), 0) +
                                              " | " + (per == uint.MaxValue ? "once" : "every " + per + " ms");
                                result.Add(new KeyValuePair<string, long>(what, due));
                            }
                        }
                        catch (Exception e)
                        {
                            result.Add(new KeyValuePair<string, long>("unreadable timer: " + e.GetType().Name, -1));
                        }
                        t = next.GetValue(t);
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// Names what a timer will run: a delegate by its method and target, a task by what waits on it
        /// (for an awaited delay, the async method's state machine), a collection by its elements.
        /// </summary>
        private static string Describe(object o, int depth)
        {
            if (o == null)
                return "null";
            if (depth > MaxDescribeDepth)
                return o.GetType().FullName;
            try
            {
                if (o is Delegate d)
                {
                    var m = d.Method;
                    string s = (m.DeclaringType?.FullName ?? "?") + "." + m.Name;
                    if (d.Target != null && d.Target.GetType() != m.DeclaringType)
                        s += " on " + Describe(d.Target, depth + 1);
                    return s;
                }
                if (o is System.Threading.Tasks.Task task)
                {
                    var cont = typeof(System.Threading.Tasks.Task).GetField("m_continuationObject",
                        BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(task);
                    string s = o.GetType().FullName;
                    if (cont != null)
                        s += " awaited by " + Describe(cont, depth + 1);
                    return s;
                }
                if (o is IList list && !(o is string))
                {
                    var parts = new List<string>();
                    foreach (object e in list)
                        parts.Add(Describe(e, depth + 1));
                    return "[" + string.Join("; ", parts) + "]";
                }
                return o.GetType().FullName;
            }
            catch (Exception e)
            {
                return o.GetType().FullName + " (" + e.GetType().Name + ")";
            }
        }

        private static void Write(string line)
        {
            try
            {
                if (_app == null)
                    return;
                string dir = LeakTracer.DiagDir(_app);
                if (dir == null)
                    return;
                System.IO.Directory.CreateDirectory(dir);
                var now = DateTime.Now;
                string path = System.IO.Path.Combine(dir, "kagiango-timers_" + now.ToString("yyyy-MM-dd") + ".txt");
                lock (_lock)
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
    }
}
