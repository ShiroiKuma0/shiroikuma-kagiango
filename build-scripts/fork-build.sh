#!/usr/bin/env bash
#
# fork-build.sh — build the signed NoNet APK of the 白い熊 鍵暗号 fork, copy it to ~/tmp, and raise
# the fork's build counter and version code.
#
# Version (the global fork rules, ~/.claude/skills/up/RULES.md, section 3):
#   - upstream's literals in AndroidManifest_nonet.xml are left as upstream ships them;
#   - our version lives in the tracked fork.properties: BUILD_NUMBER (the +NNN counter, reset to 0 by
#     "up" on every new upstream release) and FORK_VERSION_CODE (one higher with every build, never reset);
#   - this script stamps "<upstream versionName>+<NNN>" and FORK_VERSION_CODE into the manifest for the
#     build only and puts upstream's text back afterwards, so a rebase never conflicts on them.
# Before building it generates the fork's entries of the in-app change log (ChangeLog.cs) from
# CHANGELOG-shiroikuma.md, with the "Unreleased" section labelled as the version being built.
# The build is arm64-v8a only (make apk_arm64); the artefact is
#   ~/tmp/shiroikuma-kagiango_<version>_arm64-v8a.apk
# and an existing file of that name is never overwritten.
#
# Prerequisites (the Makefile also enforces the env vars):
#   - dotnet (with the android workload), nuget, a JDK (17+), and the Android SDK + NDK.
#   - ANDROID_SDK_ROOT, ANDROID_HOME, ANDROID_NDK_ROOT exported (build-env.sh, gitignored).
#   - keystore.properties present at the repo root (gitignored) for release signing.
#
# Usage:  ./build-scripts/fork-build.sh
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$REPO_ROOT"

# Load machine-local build env (JDK/SDK/NDK/dotnet/nuget paths) if present.
if [[ -f build-env.sh ]]; then
  # shellcheck disable=SC1091
  source build-env.sh
fi

MANIFEST="src/keepass2android-app/Manifests/AndroidManifest_nonet.xml"
FORK_PROPS="fork.properties"
FLAVOR="NoNet"
# Single-ABI build: arm64-v8a only. A RID-specific publish lands under its own <rid>/publish dir.
RID="android-arm64"
ABI="arm64-v8a"
PUBLISH_DIR="src/keepass2android-app/bin/Release/net9.0-android/${RID}/publish"
APK_PREFIX="shiroikuma-kagiango"
TMP_DIR="${HOME}/tmp"

# --- the version: upstream's name from the manifest, our counter and code from fork.properties ------
up_name="$(grep -oE 'android:versionName="[^"]+"' "$MANIFEST" | head -1 | sed -E 's/.*="([^"]+)"/\1/')"
if [[ -z "$up_name" || "$up_name" == *+* ]]; then
  echo "ERROR: $MANIFEST should carry upstream's own versionName, found '${up_name}'." >&2
  exit 1
fi
build_n="$(grep -E '^BUILD_NUMBER=' "$FORK_PROPS" | cut -d= -f2 | tr -d '[:space:]')"
vcode="$(grep -E '^FORK_VERSION_CODE=' "$FORK_PROPS" | cut -d= -f2 | tr -d '[:space:]')"
if [[ ! "$build_n" =~ ^[0-9]+$ || ! "$vcode" =~ ^[0-9]+$ ]]; then
  echo "ERROR: $FORK_PROPS must define BUILD_NUMBER and FORK_VERSION_CODE as plain numbers." >&2
  exit 1
fi
# 10# forces base 10: bash reads a leading-zero literal as OCTAL ("value too great for base" on 008).
build_n=$(( 10#$build_n ))
vname="${up_name}+$(printf '%03d' "${build_n}")"

mkdir -p "${TMP_DIR}"
out="${TMP_DIR}/${APK_PREFIX}_${vname}_${ABI}.apk"
if [[ -e "$out" ]]; then
  echo "ERROR: ${out} already exists. A build never overwrites an older artefact —" >&2
  echo "       raise BUILD_NUMBER and FORK_VERSION_CODE in ${FORK_PROPS} instead." >&2
  exit 1
fi

echo ">>> building ${APK_PREFIX}_${vname}_${ABI}  (versionCode ${vcode}, flavor ${FLAVOR}, ${RID})"

# --- the in-app change log: the fork's entries come from CHANGELOG-shiroikuma.md --------------------
python3 build-scripts/fork-changelog.py "${vname}"

# --- stamp our version into the manifest for this build; put upstream's text back on any exit -------
# Written in place (cat >), not replaced: make's manifestlink hardlinks this file to AndroidManifest.xml.
manifest_saved="$(mktemp)"
cp "$MANIFEST" "$manifest_saved"
restore_manifest() {
  if [[ -f "$manifest_saved" ]]; then
    cat "$manifest_saved" > "$MANIFEST"
    rm -f "$manifest_saved"
  fi
}
trap restore_manifest EXIT
trap 'exit 130' INT TERM
sed -E "0,/android:versionCode=\"[0-9]+\"/s//android:versionCode=\"${vcode}\"/; 0,/android:versionName=\"[^\"]+\"/s//android:versionName=\"${vname}\"/" \
  "$manifest_saved" > "$MANIFEST"

# --- signing (release) ----------------------------------------------------------------------------
MAKE_SIGN_ARGS=()
if [[ -f keystore.properties ]]; then
  # shellcheck disable=SC1091
  source keystore.properties
  export MyAndroidSigningStorePass="${storePassword}"
  export MyAndroidSigningKeyPass="${keyPassword}"
  MAKE_SIGN_ARGS=(KeyStore="${storeFile}" KeyAlias="${keyAlias}")
else
  echo "WARNING: keystore.properties not found — APK will be debug-signed and may not install." >&2
fi

# --- build (native + java + nuget + manifestlink + signed publish) --------------------------------
# MSBuild's incremental packaging has produced stale signed APKs (old versionCode/code) even though
# `dotnet publish` ran — purge the packaging outputs so the APK is always regenerated.
rm -rf "${PUBLISH_DIR}"
rm -f src/keepass2android-app/bin/Release/net9.0-android/*.apk
rm -f "src/keepass2android-app/bin/Release/net9.0-android/${RID}"/*.apk
rm -f src/keepass2android-app/obj/Release/net9.0-android/android/bin/*.apk
rm -f "src/keepass2android-app/obj/Release/net9.0-android/${RID}"/android/bin/*.apk

make apk_arm64 Flavor="${FLAVOR}" Configuration=Release "${MAKE_SIGN_ARGS[@]}"

restore_manifest

# --- locate the signed APK ------------------------------------------------------------------------
apk="$(ls -t "${PUBLISH_DIR}"/*-Signed.apk 2>/dev/null | head -1 || true)"
[[ -z "$apk" ]] && apk="$(ls -t "${PUBLISH_DIR}"/*.apk 2>/dev/null | head -1 || true)"
if [[ -z "$apk" ]]; then
  echo "ERROR: no APK found in ${PUBLISH_DIR}. Inspect the build output above." >&2
  exit 1
fi

# --- verify the APK carries ONE ABI, and the right one -------------------------------------------
# A single-ABI build that silently fell back to the universal one would be three times the size and
# would still install, so nothing downstream would notice. Check rather than assume.
abis="$(unzip -l "$apk" | grep -oE 'lib/[^/]+/' | sort -u | cut -d/ -f2 | tr '\n' ' ' | sed 's/ $//')"
if [[ "$abis" != "$ABI" ]]; then
  echo "ERROR: expected only ${ABI} in the APK, found: ${abis:-none}. Not copying." >&2
  exit 1
fi

# --- verify the APK really carries the version we set out to build --------------------------------
aapt_bin="$(ls "${ANDROID_SDK_ROOT}"/build-tools/*/aapt 2>/dev/null | tail -1 || true)"
if [[ -n "$aapt_bin" ]]; then
  badging="$("$aapt_bin" dump badging "$apk" 2>/dev/null || true)"
  built_vcode="$(printf '%s\n' "$badging" | grep -oE "versionCode='[0-9]+'" | grep -oE '[0-9]+' | head -1)"
  built_vname="$(printf '%s\n' "$badging" | grep -oE "versionName='[^']+'" | head -1 | sed -E "s/.*='([^']+)'/\1/")"
  if [[ "$built_vcode" != "$vcode" || "$built_vname" != "$vname" ]]; then
    echo "ERROR: stale build — APK has ${built_vname} (${built_vcode}), expected ${vname} (${vcode}). Not copying." >&2
    exit 1
  fi
fi

# --- copy to ~/tmp with the fork filename, never over an existing file -----------------------------
cp -n "$apk" "$out"
echo ">>> ${out}"
echo ">>> versionCode ${vcode}"

# --- raise the counter and the version code for the next build (only after a successful build) -----
next_n=$(( build_n + 1 ))
next_code=$(( vcode + 1 ))
sed -i -E "s/^BUILD_NUMBER=.*/BUILD_NUMBER=${next_n}/; s/^FORK_VERSION_CODE=.*/FORK_VERSION_CODE=${next_code}/" "$FORK_PROPS"
echo ">>> next build will be ${up_name}+$(printf '%03d' "${next_n}") (versionCode ${next_code})"
