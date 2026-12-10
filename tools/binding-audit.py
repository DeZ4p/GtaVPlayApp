#!/usr/bin/env python3
# ═══════════════════════════════════════════════════════════════
# File        : binding-audit.py (.py)
# Description : Static WPF binding guard — fails when a TwoWay-by-default target (TextBox.Text, Run.Text, …) binds to a read-only VM member.
# ───────────────────────────────────────────────────────────────
# Author      : DeZ4p
# Telegram    : https://t.me/DeZ4p
# GitHub      : https://github.com/DeZ4p
# Email       : babak.inj3ct0r@gmail.com
# ═══════════════════════════════════════════════════════════════
"""Binding audit for WPF XAML + its ViewModel.

WPF throws ``InvalidOperationException`` ("A TwoWay or OneWayToSource binding
cannot work on the read-only property …") at load time when a TwoWay-by-default
target property is bound without an explicit Mode to a member that has no public
setter. That is a crash, not a warning — this guard catches it before shipping.

Exit code: 0 = clean, 1 = issues found.
"""
from __future__ import annotations

import re
import sys
from pathlib import Path

# Target properties whose default BindingMode is TwoWay.
TWO_WAY_DEFAULT = {
    ("TextBox", "Text"),
    ("Run", "Text"),
    ("ToggleButton", "IsChecked"),
    ("CheckBox", "IsChecked"),
    ("RadioButton", "IsChecked"),
    ("Slider", "Value"),
    ("ComboBox", "SelectedItem"),
    ("ComboBox", "Text"),
    ("ComboBox", "SelectedValue"),
    ("ListBox", "SelectedItem"),
    ("DatePicker", "SelectedDate"),
}

EXPLICIT_ONE_WAY = re.compile(r"Mode\s*=\s*(OneWay|OneTime|OneWayToSource)", re.IGNORECASE)


def _block_end(source: str, open_index: int) -> int:
    """Index just past the brace that closes the block opening at open_index."""
    depth = 0
    for index in range(open_index, len(source)):
        char = source[index]
        if char == "{":
            depth += 1
        elif char == "}":
            depth -= 1
            if depth == 0:
                return index + 1
    return len(source)


def read_only_members(view_model: Path) -> set[str]:
    """Members a TwoWay binding cannot write to.

    Read-only = expression-bodied property, or a property whose block exposes no
    *public* setter (WPF requires a public setter to push a value back).
    """
    source = view_model.read_text(encoding="utf-8")
    read_only: set[str] = set()

    pattern = re.compile(r"public\s+(?:static\s+)?[\w<>?\[\],.]+\s+(\w+)\s*(=>|\{)")
    for match in pattern.finditer(source):
        name, opener = match.group(1), match.group(2)
        if opener == "=>":
            read_only.add(name)
            continue

        body = source[match.end() - 1 : _block_end(source, match.end() - 1)]
        if not re.search(r"(?<!private\s)(?<!protected\s)set\s*[;{]", body):
            read_only.add(name)

    return read_only


def binding_paths(value: str) -> list[str]:
    """Root member names used by every {Binding …} inside an attribute value."""
    roots: list[str] = []
    for expression in re.findall(r"\{Binding\s+([^}]*)\}", value):
        for part in expression.split(","):
            part = part.strip()
            if not part or "=" in part:
                continue
            root = re.split(r"[.\[\s]", part)[0]
            if root and root != "Path" and not root.startswith("RelativeSource"):
                roots.append(root)
    return roots


def audit(xaml_path: Path, read_only: set[str]) -> list[str]:
    issues: list[str] = []
    text = xaml_path.read_text(encoding="utf-8")

    for tag_match in re.finditer(r"<([A-Za-z:]+)((?:\s+[^<>]*?)?)/?>", text, re.DOTALL):
        tag, attributes = tag_match.group(1), tag_match.group(2) or ""
        line = text.count("\n", 0, tag_match.start()) + 1
        for attribute in re.finditer(r'([A-Za-z:.]+)\s*=\s*"([^"]*)"', attributes):
            prop, value = attribute.group(1), attribute.group(2)
            if (tag, prop) not in TWO_WAY_DEFAULT:
                continue
            if EXPLICIT_ONE_WAY.search(value):
                continue
            for root in binding_paths(value):
                if root in read_only:
                    issues.append(
                        f"{xaml_path.name}:{line} <{tag} {prop}=\"{{Binding {root}}}\"> "
                        f"— TwoWay default vs read-only '{root}' (add Mode=OneWay)"
                    )
    return issues


def main(argv: list[str]) -> int:
    view_model = Path(argv[1]) if len(argv) > 1 else Path("ViewModels/MainViewModel.cs")
    targets = [Path(a) for a in argv[2:]] or sorted(Path(".").glob("*.xaml"))

    if not view_model.exists():
        print(f"MISSING FILE: {view_model}")
        return 1

    read_only = read_only_members(view_model)
    failures = 0
    for target in targets:
        if not target.exists():
            print(f"MISSING FILE: {target}")
            failures += 1
            continue
        found = audit(target, read_only)
        print(f"{target.name}: {'OK' if not found else f'{len(found)} issue(s)'}")
        for issue in found:
            print(f"  ! {issue}")
        failures += len(found)

    print(f"read-only members checked: {len(read_only)}")
    return 0 if failures == 0 else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
