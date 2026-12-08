#!/usr/bin/env python3
# This file is part of the 白い熊 鍵暗号 fork of Keepass2Android (GPLv3, see GPLv3.txt).
#
# fork-changelog.py <version being built>
#
# Writes the fork's entries of the in-app change log (src/keepass2android-app/ChangeLog.cs) from the
# "### 白い熊 鍵暗号" parts of CHANGELOG-shiroikuma.md, newest first, between the BEGIN/END markers.
# The "## Unreleased" section, when it has any lines, is labelled as the version being built with
# today's date, so a build shows what it contains. "####" headings are left out; every bullet, and
# every paragraph, becomes one item, with the Markdown marks (** ` [text](url)) taken away — the
# change log is plain text that BuildForkChangelogString escapes for its HTML view.
# Run by build-scripts/fork-build.sh before every build.

import datetime
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CHANGELOG = os.path.join(ROOT, "CHANGELOG-shiroikuma.md")
TARGET = os.path.join(ROOT, "src", "keepass2android-app", "ChangeLog.cs")
OURS = "### 白い熊 鍵暗号"
BEGIN = "// Fork (白い熊 鍵暗号): BEGIN generated from CHANGELOG-shiroikuma.md by build-scripts/fork-changelog.py — do not edit by hand"
END = "// Fork (白い熊 鍵暗号): END generated"
INDENT = "                "


def plain(text):
    text = re.sub(r"\[([^\]]+)\]\([^)]+\)", r"\1", text)
    text = text.replace("**", "").replace("`", "")
    return " ".join(text.split())


def sections(md):
    """Yields (title, lines) for every "## " section."""
    title, lines = None, []
    for line in md.split("\n"):
        if line.startswith("## "):
            if title is not None:
                yield title, lines
            title, lines = line[3:].strip(), []
        elif title is not None:
            lines.append(line)
    if title is not None:
        yield title, lines


def our_items(lines):
    """The items of the "### 白い熊 鍵暗号" part of one section."""
    items, inside, current = [], False, None
    for line in lines:
        if line.startswith("### "):
            inside = line.strip() == OURS
            current = None
            continue
        if not inside or line.startswith("#### ") or line.strip() == "---":
            current = None
            continue
        if not line.strip():
            current = None
            continue
        if line.startswith("- "):
            items.append(line[2:])
            current = len(items) - 1
        elif current is not None:
            items[current] += " " + line.strip()
        else:
            items.append(line.strip())
            current = len(items) - 1
    return [plain(i) for i in items if plain(i)]


def cs_string(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


def main():
    if len(sys.argv) != 2:
        sys.exit("usage: fork-changelog.py <version being built>")
    building = sys.argv[1]
    md = open(CHANGELOG, encoding="utf-8").read()

    entries = []
    for title, lines in sections(md):
        items = our_items(lines)
        if title == "Unreleased":
            if items:
                entries.append((building, datetime.date.today().isoformat(), items))
            continue
        m = re.match(r"^(\S+) — (\d{4}-\d{2}-\d{2})$", title)
        if not m:
            sys.exit("fork-changelog.py: a section title is neither \"Unreleased\" nor \"<version> — <yyyy-MM-dd>\": " + title)
        if m.group(1) == building:
            sys.exit("fork-changelog.py: " + building + " already has a dated section; the version being built must be new")
        if items:
            entries.append((m.group(1), m.group(2), items))

    out = [INDENT + BEGIN]
    for version, date, items in entries:
        out.append(INDENT + "BuildForkChangelogString(" + cs_string(version) + ", " + cs_string(date) + ", new[]{")
        out.append(",\n".join(INDENT + "    " + cs_string(i) for i in items) + "}),")
    out.append(INDENT + END)

    cs = open(TARGET, encoding="utf-8").read()
    a, b = cs.find(BEGIN), cs.find(END)
    if a < 0 or b < 0:
        sys.exit("fork-changelog.py: the BEGIN/END markers are missing from " + TARGET)
    a = cs.rfind("\n", 0, a) + 1
    b = cs.find("\n", b)
    new = cs[:a] + "\n".join(out) + cs[b:]
    if new != cs:
        with open(TARGET, "w", encoding="utf-8") as f:
            f.write(new)
    print(">>> in-app change log: %d fork entries, newest %s" % (len(entries), entries[0][0] if entries else "none"))


if __name__ == "__main__":
    main()
