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

package com.google.android.material.color;

import android.content.Context;
import android.content.res.Resources;
import android.content.res.loader.ResourcesLoader;
import android.os.Build;
import android.util.Log;
import java.util.Map;
import java.util.WeakHashMap;

/**
 * 白い熊 鍵暗号 fork — the door to Material's colour-resources loader.
 *
 * Material builds, for its dynamic colours, a resource table in memory that replaces the values of
 * chosen colour resources, and wraps it in a {@link ResourcesLoader}. That is exactly what the
 * fork's colour roles need (see {@code keepass2android.Theming.SkPalette}), but the class that does
 * it is package-private. This class lives in the same package for one reason: to call it.
 *
 * It also remembers which loader each {@link Resources} carries, so a newer set of colours replaces
 * the older loader instead of piling up on it. That book-keeping is kept on the Java side because
 * a managed wrapper of a Resources object may be collected and made anew while the object lives.
 */
public final class SkColorLoaderBridge {
    private static final String TAG = "SkColorLoaderBridge";

    private static final class Applied {
        final ResourcesLoader loader;
        final int generation;

        Applied(ResourcesLoader loader, int generation) {
            this.loader = loader;
            this.generation = generation;
        }
    }

    private static final WeakHashMap<Resources, Applied> APPLIED = new WeakHashMap<>();

    private SkColorLoaderBridge() {}

    /** True when {@code context}'s resources already carry the colours of {@code generation}. */
    public static synchronized boolean isCurrent(Context context, int generation) {
        Applied current = APPLIED.get(context.getResources());
        return current != null && current.generation == generation;
    }

    /**
     * Gives every colour resource id in the map its new ARGB value, in {@code context}'s resources.
     * Returns false when nothing could be laid over them (below Android 11, or on a failure).
     */
    public static synchronized boolean apply(Context context, Map<Integer, Integer> colors, int generation) {
        if (Build.VERSION.SDK_INT < Build.VERSION_CODES.R) {
            return false;
        }
        try {
            Resources resources = context.getResources();
            Applied current = APPLIED.get(resources);
            if (current != null && current.generation == generation) {
                return true;
            }
            ResourcesLoader loader = ColorResourcesLoaderCreator.create(context, colors);
            if (loader == null) {
                return false;
            }
            if (current != null) {
                resources.removeLoaders(current.loader);
            }
            resources.addLoaders(loader);
            APPLIED.put(resources, new Applied(loader, generation));
            return true;
        } catch (Throwable e) {
            Log.e(TAG, "Could not lay the colour roles over the resources", e);
            return false;
        }
    }
}
