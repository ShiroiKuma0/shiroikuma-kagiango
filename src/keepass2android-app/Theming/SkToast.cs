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
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;

namespace keepass2android.Theming
{
    /// <summary>
    /// The toast of the black-yellow theme, a drop-in for Toast.MakeText: a rounded panel in the
    /// toast ground with the toast frame round it and the text in the toast text role, in the app
    /// font. The platform shows a view of our own only while the app is in the foreground, so with
    /// no activity started the stock toast is returned unchanged.
    /// </summary>
    public static class SkToast
    {
        private static int _started;
        private static bool _watching;

        /// <summary>Counts the started activities; registered once, from the application's OnCreate.</summary>
        public static void Watch(Application app)
        {
            if (app == null || _watching)
                return;
            _watching = true;
            app.RegisterActivityLifecycleCallbacks(new StartedCounter());
        }

        /// <summary>True while an activity of the app is started — a toast may carry our own view.</summary>
        public static bool InForeground => _started > 0;

        public static Toast MakeText(Context ctx, string text, ToastLength length) =>
            Themed(ctx, Toast.MakeText(ctx, text, length), text);

        public static Toast MakeText(Context ctx, int resId, ToastLength length) =>
            Themed(ctx, Toast.MakeText(ctx, resId, length), ctx?.GetString(resId));

        public static Toast MakeText(Context ctx, Java.Lang.ICharSequence text, ToastLength length) =>
            Themed(ctx, Toast.MakeText(ctx, text, length), text?.ToString());

        private static Toast Themed(Context ctx, Toast toast, string text)
        {
            if (toast == null || ctx == null || !InForeground)
                return toast;
            try
            {
                var label = new TextView(ctx);
                label.Text = text ?? "";
                label.SetTextColor(Kp2aTheme.C(ctx, ThemeSlot.ToastText));
                label.SetTextSize(Android.Util.ComplexUnitType.Sp, 15);
                label.Gravity = GravityFlags.Center;
                Kp2aTheme.ApplyFont(label, ThemeColors.AppFontKey, ctx);
                label.Background = SkPills.Panel(ctx, Kp2aTheme.C(ctx, ThemeSlot.ToastGround),
                    Kp2aTheme.C(ctx, ThemeSlot.ToastFrame), 22, 1.5f);
                int side = SkPills.Px(ctx, 20), top = SkPills.Px(ctx, 11);
                label.SetPadding(side, top, side, top);

                // a frame of our own round the panel: the toast window stretches its view, and the
                // margins keep a long text off the screen edges
                var frame = new FrameLayout(ctx);
                var lp = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent,
                    ViewGroup.LayoutParams.WrapContent, GravityFlags.Center);
                int margin = SkPills.Px(ctx, 24);
                lp.SetMargins(margin, 0, margin, 0);
                frame.AddView(label, lp);
#pragma warning disable CS0618, CA1422   // a custom toast view is deprecated, and still the only themed toast
                toast.View = frame;
#pragma warning restore CS0618, CA1422
            }
            catch (System.Exception e)
            {
                Kp2aLog.Log("Theme: toast failed: " + e);
            }
            return toast;
        }

        private sealed class StartedCounter : Java.Lang.Object, Application.IActivityLifecycleCallbacks
        {
            public void OnActivityCreated(Activity activity, Bundle savedInstanceState) { }
            public void OnActivityDestroyed(Activity activity) { }
            public void OnActivityPaused(Activity activity) { }
            public void OnActivityResumed(Activity activity) { }
            public void OnActivitySaveInstanceState(Activity activity, Bundle outState) { }
            public void OnActivityStarted(Activity activity) => _started++;
            public void OnActivityStopped(Activity activity) => _started = System.Math.Max(0, _started - 1);
        }
    }
}
