#!/usr/bin/env python3
"""Validate a community RDS JSON catalog; never modifies it. Python 3 stdlib."""
import argparse
import json
import re
import string
import sys
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
EN = HERE / "en.json" if (HERE / "en.json").is_file() else HERE.parent / "src/Translations/en.json"

def unique(pairs):
    out = {}
    for key, value in pairs:
        if key in out:
            raise ValueError(f"Duplicate key: {key}")
        out[key] = value
    return out

def read(path):
    if path.stat().st_size > 4 * 1024 * 1024:
        raise ValueError("Catalog exceeds 4 MiB")
    data = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)
    if not isinstance(data, dict) or any(not isinstance(v, str) for v in data.values()):
        raise ValueError("Expected flat JSON object with string values")
    return data

def signature(text):
    fields = Counter()
    for _, field, spec, conv in string.Formatter().parse(text):
        if field is not None:
            if not re.fullmatch(r"[0-9]+(?:,-?[0-9]+)?", field) or conv is not None or "{" in spec or "}" in spec:
                raise ValueError(f"Unsupported format field: {field}")
            if int(field.split(",")[0]) >= 32:
                raise ValueError(f"Format field index not supported: {field}")
            fields[(field, spec)] += 1
    return fields, re.findall(r"<[^<>]+>", text)

def validate(path, reference):
    if not re.fullmatch(r"[a-zA-Z]{2,3}(?:[-_][a-zA-Z0-9]{2,8}){0,3}", path.stem):
        raise ValueError("Filename must be a locale, e.g. es.json or pt-BR.json")
    data = read(path)
    good, bad = 0, []
    for k, v in data.items():
        if k not in reference:
            bad.append(f"{k}: unknown key")
            continue
        try:
            if not v.strip() or signature(v) != signature(reference[k]):
                raise ValueError("empty or mismatched placeholders/markup")
        except ValueError as e:
            bad.append(f"{k}: {e}")
            continue
        good += 1
    return good, len(reference) - good, bad

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("catalog", type=Path)
    parser.add_argument("--reference", type=Path, default=EN)
    args = parser.parse_args()
    try:
        reference = read(args.reference)
        good, missing, bad = validate(args.catalog, reference)
    except (OSError, ValueError) as e:
        print(f"ERROR: {e}", file=sys.stderr)
        return 1
    for error in bad:
        print("ERROR:", error, file=sys.stderr)
    print(f"{good}/{len(reference)} translated; {missing} fallbacks; {len(bad)} invalid entries.")
    if good == 0:
        print("No usable entries: locale will not be selectable.", file=sys.stderr)
    return int(bool(bad) or good == 0)

if __name__ == "__main__":
    sys.exit(main())
