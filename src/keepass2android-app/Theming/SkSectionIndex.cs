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
using Android.Content;
using Android.Runtime;
using Android.Views;

namespace keepass2android.Theming
{
    /// <summary>
    /// The chip index of the 白い熊 鍵暗号 UI page: chips of variable length, each as wide as its
    /// content, wrapping from line to line.
    /// </summary>
    [Register("shiroikuma/kagiango/theming/SkFlowLayout")]
    public class SkFlowLayout : ViewGroup
    {
        private int _gapH, _gapV;

        public SkFlowLayout(Context context) : base(context)
        {
            float d = context.Resources.DisplayMetrics.Density;
            _gapH = (int)(6 * d + 0.5f);
            _gapV = (int)(6 * d + 0.5f);
        }

        protected SkFlowLayout(IntPtr javaReference, JniHandleOwnership transfer) : base(javaReference, transfer)
        {
        }

        protected override void OnMeasure(int widthMeasureSpec, int heightMeasureSpec)
        {
            int width = MeasureSpec.GetSize(widthMeasureSpec);
            int avail = Math.Max(0, width - PaddingLeft - PaddingRight);
            int childWidth = MeasureSpec.MakeMeasureSpec(avail, MeasureSpecMode.AtMost);
            int childHeight = MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified);
            int x = 0, y = 0, rowHeight = 0;
            for (int i = 0; i < ChildCount; i++)
            {
                View child = GetChildAt(i);
                if (child.Visibility == ViewStates.Gone)
                    continue;
                child.Measure(childWidth, childHeight);
                int cw = child.MeasuredWidth, ch = child.MeasuredHeight;
                if (x > 0 && x + cw > avail)
                {
                    x = 0;
                    y += rowHeight + _gapV;
                    rowHeight = 0;
                }
                x += cw + _gapH;
                rowHeight = Math.Max(rowHeight, ch);
            }
            SetMeasuredDimension(width, y + rowHeight + PaddingTop + PaddingBottom);
        }

        protected override void OnLayout(bool changed, int l, int t, int r, int b)
        {
            int avail = Math.Max(0, r - l - PaddingLeft - PaddingRight);
            int x = 0, y = 0, rowHeight = 0;
            for (int i = 0; i < ChildCount; i++)
            {
                View child = GetChildAt(i);
                if (child.Visibility == ViewStates.Gone)
                    continue;
                int cw = child.MeasuredWidth, ch = child.MeasuredHeight;
                if (x > 0 && x + cw > avail)
                {
                    x = 0;
                    y += rowHeight + _gapV;
                    rowHeight = 0;
                }
                child.Layout(PaddingLeft + x, PaddingTop + y, PaddingLeft + x + cw, PaddingTop + y + ch);
                x += cw + _gapH;
                rowHeight = Math.Max(rowHeight, ch);
            }
        }

        /// <summary>The child under a point of this layout, or null.</summary>
        public View ChildAt(float x, float y)
        {
            for (int i = 0; i < ChildCount; i++)
            {
                View child = GetChildAt(i);
                if (x >= child.Left && x < child.Right && y >= child.Top && y < child.Bottom)
                    return child;
            }
            return null;
        }
    }

    /// <summary>
    /// The drag of a chip: the chips reorder live under the finger, and the new order is handed
    /// over when the chip is dropped.
    /// </summary>
    public sealed class SkChipDragListener : Java.Lang.Object, View.IOnDragListener
    {
        private readonly Action _dropped;
        private View _last;

        public SkChipDragListener(Action dropped)
        {
            _dropped = dropped;
        }

        public bool OnDrag(View v, DragEvent e)
        {
            var flow = v as SkFlowLayout;
            var dragged = e.LocalState as View;
            if (flow == null)
                return false;
            switch (e.Action)
            {
                case DragAction.Started:
                    return dragged != null;
                case DragAction.Location:
                    if (dragged == null)
                        return true;
                    View over = flow.ChildAt(e.GetX(), e.GetY());
                    if (over == null || over == dragged)
                    {
                        _last = null;
                        return true;
                    }
                    // the chip just passed stays under the finger for a moment: do not move back
                    if (over == _last)
                        return true;
                    int to = flow.IndexOfChild(over);
                    flow.RemoveView(dragged);
                    flow.AddView(dragged, Math.Min(to, flow.ChildCount));
                    _last = over;
                    return true;
                case DragAction.Ended:
                    _last = null;
                    if (dragged != null)
                        dragged.Alpha = 1f;
                    flow.Post(() => _dropped());
                    return true;
                default:
                    return true;
            }
        }
    }
}
