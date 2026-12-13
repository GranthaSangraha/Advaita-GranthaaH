#!/usr/bin/env python3
"""Apply the corpus typography to the texts already in the database.

``fetch_advaita_sharada.py`` runs the rules as it fetches; this re-runs them over
``resources/corpus.sqlite``, so a rule added later reaches the texts already
written there — and the Android JSON is exported from the database afterwards.
The rules are idempotent, so running this twice changes nothing.
"""
import json
import sqlite3
import sys
from pathlib import Path

import corpus_text

ROOT = Path(__file__).resolve().parent.parent
DB = ROOT / "resources" / "corpus.sqlite"


def main() -> int:
    db = sqlite3.connect(DB)
    cur = db.cursor()
    cur.execute("SELECT id, moola, bhashya, teeka, teekas_json FROM entries")
    rows = cur.fetchall()
    changed = 0
    for entry_id, moola, bhashya, teeka, teekas_json in rows:
        new_moola = corpus_text.tighten(moola or "")
        new_bhashya = corpus_text.tighten(bhashya or "")
        new_teeka = corpus_text.tighten(teeka or "")
        new_map = teekas_json
        if teekas_json:
            teekas = json.loads(teekas_json)
            new_map = json.dumps(
                {key: corpus_text.tighten(text) for key, text in teekas.items()},
                ensure_ascii=False,
            )
        if (new_moola, new_bhashya, new_teeka, new_map) != (moola, bhashya, teeka, teekas_json):
            cur.execute(
                "UPDATE entries SET moola = ?, bhashya = ?, teeka = ?, teekas_json = ? WHERE id = ?",
                (new_moola, new_bhashya, new_teeka, new_map, entry_id),
            )
            changed += 1
    db.commit()
    print(f"{changed} of {len(rows)} entries rewritten")
    for key, count in corpus_text.counts.items():
        print(f"  {key}: {count}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
