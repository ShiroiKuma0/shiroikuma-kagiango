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
using System.Threading;
using Android.App;
using Android.Content;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Runtime;

namespace keepass2android.Theming
{
    /// <summary>
    /// How a colour role reaches the XML this fork does not edit (the "mixed way" of the
    /// black-yellow-theme skill, chosen for 鍵暗号 by 白い熊 on 2026-11-23: the fork follows upstream's
    /// release tags, so upstream's layouts and themes stay as upstream wrote them).
    ///
    /// The overlay ThemeOverlay.Sk (values/sk_theme.xml) points every colour attribute at a role
    /// colour resource (values/sk_roles.xml), and this class lays the stored colours over those
    /// resources with a ResourcesLoader, from Android 11 on. Below that each role's default shows.
    ///
    /// Apply must run on a context before anything is inflated from it; ThemeCallbacks does that
    /// for every activity, and the application calls it once for itself.
    /// </summary>
    public static class SkPalette
    {
        private static int _generation = 1;
        private static IntPtr _bridge = IntPtr.Zero;
        private static IntPtr _apply = IntPtr.Zero;
        private static IntPtr _isCurrent = IntPtr.Zero;
        private static bool _bridgeFailed;

        /// <summary>A colour was stored or cleared: every Resources gets a fresh loader when next seen.</summary>
        public static void Changed() => Interlocked.Increment(ref _generation);

        public static int Generation => _generation;

        public static void Apply(Context context)
        {
            if (context == null || Build.VERSION.SdkInt < BuildVersionCodes.R || _bridgeFailed)
                return;
            try
            {
                ApplyTo(context);
                Context application = context.ApplicationContext;
                if (application != null && !ReferenceEquals(application, context))
                    ApplyTo(application);
            }
            catch (Exception e)
            {
                _bridgeFailed = true;
                Kp2aLog.Log("Theme: colour loader failed: " + e);
            }
        }

        private static void EnsureBridge()
        {
            if (_bridge != IntPtr.Zero)
                return;
            _bridge = JNIEnv.FindClass("com/google/android/material/color/SkColorLoaderBridge");
            _apply = JNIEnv.GetStaticMethodID(_bridge, "apply", "(Landroid/content/Context;Ljava/util/Map;I)Z");
            _isCurrent = JNIEnv.GetStaticMethodID(_bridge, "isCurrent", "(Landroid/content/Context;I)Z");
        }

        private static void ApplyTo(Context context)
        {
            EnsureBridge();
            int generation = _generation;
            if (JNIEnv.CallStaticBooleanMethod(_bridge, _isCurrent, new JValue(context), new JValue(generation)))
                return;
            using (var map = new Java.Util.HashMap())
            {
                foreach (ColorSlotInfo info in ThemeColors.All)
                {
                    if (info.ColorResId == 0)
                        continue;
                    map.Put(Java.Lang.Integer.ValueOf(info.ColorResId),
                        Java.Lang.Integer.ValueOf(ThemeConfig.Resolve(context, info.Slot)));
                }
                // derived, not a role: the pressed state is the accent at 30 %
                int accent = ThemeConfig.Resolve(context, ThemeSlot.Accent);
                map.Put(Java.Lang.Integer.ValueOf(Resource.Color.sk_role_ripple),
                    Java.Lang.Integer.ValueOf((accent & 0x00FFFFFF) | (0x4D << 24)));
                // upstream's own colour names, where its layouts and code name them directly
                SkUpstreamColors.AddTo(context, map);
                JNIEnv.CallStaticBooleanMethod(_bridge, _apply, new JValue(context), new JValue(map), new JValue(generation));
            }
        }

        /// <summary>
        /// Puts the role overlay on an activity's theme and the stored colours under it, and repaints
        /// what the platform drew before any code ran (the window ground, black in the theme).
        /// Safe to call more than once.
        /// </summary>
        public static void Prepare(Activity activity)
        {
            if (activity == null)
                return;
            try
            {
                Apply(activity);
                activity.Theme?.ApplyStyle(Resource.Style.ThemeOverlay_Sk, true);
                var background = Kp2aTheme.C(activity, ThemeSlot.Background);
                activity.Window?.SetBackgroundDrawable(new ColorDrawable(background));
                if (Build.VERSION.SdkInt < BuildVersionCodes.VanillaIceCream && activity.Window != null)
                {
#pragma warning disable CA1422
                    activity.Window.SetNavigationBarColor(Kp2aTheme.C(activity, ThemeSlot.NavigationBar));
                    activity.Window.SetStatusBarColor(Kp2aTheme.C(activity, ThemeSlot.StatusBar));
#pragma warning restore CA1422
                }
            }
            catch (Exception e)
            {
                Kp2aLog.Log("Theme: Prepare failed: " + e);
            }
        }

        /// <summary>
        /// Registered once in the application: every activity — upstream's, the fork's, and the Java
        /// file chooser's — gets the overlay and the loader before it inflates anything, and an
        /// activity that was built from older colours rebuilds itself when it comes back.
        /// </summary>
        public sealed class ThemeCallbacks : Java.Lang.Object, Application.IActivityLifecycleCallbacks
        {
            private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Activity, object> _builtAt =
                new System.Runtime.CompilerServices.ConditionalWeakTable<Activity, object>();

            private void Remember(Activity activity)
            {
                _builtAt.Remove(activity);
                _builtAt.Add(activity, _generation);
            }

            public void OnActivityPreCreated(Activity activity, Bundle savedInstanceState)
            {
                Prepare(activity);
                Remember(activity);
            }

            public void OnActivityCreated(Activity activity, Bundle savedInstanceState)
            {
                // Android 9 and older have no pre-created call; this one still comes before the
                // activity's own SetContentView.
                Prepare(activity);
                Remember(activity);
            }

            public void OnActivityResumed(Activity activity)
            {
                if (_builtAt.TryGetValue(activity, out object built) && (int)built != _generation)
                {
                    Remember(activity);
                    activity.Recreate();
                }
            }

            public void OnActivityStarted(Activity activity) { }
            public void OnActivityPaused(Activity activity) { }
            public void OnActivityStopped(Activity activity) { }
            public void OnActivitySaveInstanceState(Activity activity, Bundle outState) { }
            public void OnActivityDestroyed(Activity activity) { }
        }
    }
}
