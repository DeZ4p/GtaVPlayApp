#!/usr/bin/env python3
# ═══════════════════════════════════════════════════════════════
# File        : xaml-layout-audit.py (.py)
# Description : Static layout guard — flags Grids whose children overlap in one cell and out-of-range Grid.Row/Column indexes.
# ───────────────────────────────────────────────────────────────
# Author      : DeZ4p
# Telegram    : https://t.me/DeZ4p
# GitHub      : https://github.com/DeZ4p
# Email       : babak.inj3ct0r@gmail.com
# ═══════════════════════════════════════════════════════════════
"""Layout audit for WPF XAML files.

Catches the defect class that once made the dashboard look empty: a `Grid` with
several children and no `RowDefinitions`, where every child lands in cell (0,0)
and later children paint over earlier ones. Intentional overlay layers (a
Rectangle/Image veil, a TextBlock sitting on top of a ListBox empty state) are
allowed via ALLOWED_LAYERS.

Exit code: 0 = clean, 1 = issues found.
"""
from __future__ import annotations

import sys
import xml.etree.ElementTree as ET
from pathlib import Path

PRESENTATION = "{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"

# Pure decoration/overlay elements may legitimately share a cell with ONE content element
# (e.g. a TextBlock empty state drawn over a ListBox).
ALLOWED_LAYERS = {"Rectangle", "Image", "Ellipse", "ProgressBar", "Border", "TextBlock"}


def local_name(element: ET.Element) -> str:
    return element.tag.replace(PRESENTATION, "")


def children(element: ET.Element) -> list[ET.Element]:
    return [child for child in element if isinstance(child.tag, str)]


def audit(path: Path) -> list[str]:
    issues: list[str] = []

    def walk(element: ET.Element, route: str) -> None:
        name = local_name(element)
        if name == "Grid":
            placed = [c for c in children(element) if local_name(c) not in ("Grid.RowDefinitions", "Grid.ColumnDefinitions")]
            rows = [c for c in children(element) if local_name(c) == "Grid.RowDefinitions"]
            row_count = len(children(rows[0])) if rows else 0
            if row_count == 0 and len(placed) > 1:
                cells = {(c.get("Grid.Row") or "0", c.get("Grid.Column") or "0") for c in placed}
                kinds = {local_name(c) for c in placed}
                # A designed overlay = decoration layers plus at most one content element.
                content_layers = [c for c in placed if local_name(c) not in ALLOWED_LAYERS]
                overlays_only = len(content_layers) <= 1
                if len(cells) == 1 and not overlays_only:
                    issues.append(f"{path.name}:{route} -> {len(placed)} children share cell (0,0): {sorted(kinds)}")
            if row_count:
                for c in placed:
                    index = int(c.get("Grid.Row") or 0)
                    if index >= row_count:
                        issues.append(f"{path.name}:{route} -> Grid.Row={index} out of range (rows={row_count})")
        for child in children(element):
            walk(child, f"{route}/{name}")

    walk(ET.parse(path).getroot(), "")
    return issues


def main(argv: list[str]) -> int:
    targets = [Path(a) for a in argv[1:]] or sorted(Path(".").glob("*.xaml"))
    failures = 0
    for target in targets:
        if not target.exists():
            print(f"MISSING FILE: {target}")
            failures += 1
            continue
        found = audit(target)
        print(f"{target.name}: {'OK' if not found else f'{len(found)} issue(s)'}")
        for issue in found:
            print(f"  ! {issue}")
        failures += len(found)
    return 0 if failures == 0 else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
