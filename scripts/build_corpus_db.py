#!/usr/bin/env python3
"""
Builds the read-only SQLite FTS5 corpus database (`resources/corpus.sqlite`)
from the JSON files produced by `scripts/fetch_advaita_sharada.py`
(the `corpus_json/` directory: `catalog.json` + one JSON per grantha).

Zero external dependencies (Python stdlib only).
Usage:
  python3 scripts/build_corpus_db.py --input corpus_json --output resources/corpus.sqlite
  python3 scripts/build_corpus_db.py --seed-demo
"""

import argparse
import json
import os
import sqlite3
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from corpus_text import format_entry  # noqa: E402

DEVA_MARKS = "".join(
    chr(c)
    for start, end in [(0x0900, 0x0903), (0x093A, 0x094F), (0x0951, 0x0957), (0x0962, 0x0963)]
    for c in range(start, end + 1)
)

SCHEMA_SQL = f"""
PRAGMA foreign_keys = ON;

DROP TABLE IF EXISTS entries_fts;
DROP TABLE IF EXISTS entries;
DROP TABLE IF EXISTS chapters;
DROP TABLE IF EXISTS books;
DROP TABLE IF EXISTS meta;

CREATE TABLE meta (
    key TEXT PRIMARY KEY,
    value TEXT NOT NULL
);

CREATE TABLE books (
    id TEXT PRIMARY KEY,
    collection TEXT NOT NULL DEFAULT 'prasthana',
    category TEXT NOT NULL DEFAULT 'upanishad',
    title_sa TEXT NOT NULL,
    title_en TEXT NOT NULL,
    author_sa TEXT NOT NULL DEFAULT '',
    prose_label_sa TEXT NOT NULL DEFAULT 'श्रीशाङ्करभाष्यम्',
    teeka_name_sa TEXT NOT NULL DEFAULT '',
    teeka_options_json TEXT NOT NULL DEFAULT '[]',
    chapter_count INTEGER NOT NULL DEFAULT 0,
    sort_order INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE chapters (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    book_id TEXT NOT NULL REFERENCES books(id) ON DELETE CASCADE,
    number INTEGER NOT NULL,
    title_sa TEXT NOT NULL,
    title_en TEXT NOT NULL,
    entry_count INTEGER NOT NULL DEFAULT 0,
    UNIQUE(book_id, number)
);

CREATE TABLE entries (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    book_id TEXT NOT NULL REFERENCES books(id) ON DELETE CASCADE,
    chapter_number INTEGER NOT NULL,
    entry_index INTEGER NOT NULL,
    entry_id TEXT NOT NULL,
    heading TEXT NOT NULL DEFAULT '',
    sub_section TEXT NOT NULL DEFAULT '',
    adhikarana TEXT NOT NULL DEFAULT '',
    moola TEXT NOT NULL DEFAULT '',
    bhashya TEXT NOT NULL DEFAULT '',
    teeka TEXT NOT NULL DEFAULT '',
    teekas_json TEXT NOT NULL DEFAULT '{{}}',
    UNIQUE(book_id, chapter_number, entry_index)
);

CREATE INDEX idx_chapters_book ON chapters(book_id, number);
CREATE INDEX idx_entries_lookup ON entries(book_id, chapter_number, entry_index);

-- Keep Devanagari vowel signs / matras intact with remove_diacritics 0
CREATE VIRTUAL TABLE entries_fts USING fts5(
    book_id UNINDEXED,
    chapter_number UNINDEXED,
    entry_index UNINDEXED,
    entry_id UNINDEXED,
    heading,
    adhikarana,
    moola,
    bhashya,
    teeka,
    content='entries',
    content_rowid='id',
    tokenize='unicode61 remove_diacritics 0 tokenchars ''{DEVA_MARKS}'''
);

CREATE TRIGGER entries_ai AFTER INSERT ON entries BEGIN
    INSERT INTO entries_fts(
        rowid, book_id, chapter_number, entry_index, entry_id,
        heading, adhikarana, moola, bhashya, teeka
    ) VALUES (
        new.id, new.book_id, new.chapter_number, new.entry_index, new.entry_id,
        new.heading, new.adhikarana, new.moola, new.bhashya, new.teeka
    );
END;
"""


def get_demo_books() -> list[dict]:
    """Fallback seed data for Phase 1 MVP verification when full scraped JSONs are not yet present."""
    shankara = "श्रीशङ्करभगवत्पूज्यपादाः"
    return [
        {
            "id": "brahmasutra",
            "collection": "prasthana",
            "category": "sutra",
            "titleSa": "ब्रह्मसूत्राणि",
            "titleEn": "Brahma Sutras",
            "authorSa": shankara,
            "proseLabelSa": "श्रीशाङ्करभाष्यम्",
            "teekaNameSa": "रत्नप्रभा",
            "teekaOptions": [
                {"id": "RP", "nameSa": "रत्नप्रभा"},
                {"id": "NN", "nameSa": "न्यायनिर्णयः"},
                {"id": "BH", "nameSa": "भामती"},
                {"id": "PP", "nameSa": "पञ्चपादिका"},
            ],
            "chapters": [
                {
                    "number": 1,
                    "titleSa": "प्रथमोऽध्यायः (समन्वयाध्यायः)",
                    "titleEn": "Chapter 1: Samanvaya",
                    "entries": [
                        {
                            "id": "1.1",
                            "heading": "प्रथमः पादः • सूत्रम् १",
                            "subSection": "प्रथमः पादः",
                            "adhikarana": "जिज्ञासाधिकरणम्",
                            "moola": "अथातो ब्रह्मजिज्ञासा ॥ १ ॥",
                            "bhashya": (
                                "युष्मदस्मत्प्रत्ययगोचरयोर्विषयविषयिणोस्तमःप्रकाशवद्विरुद्धस्वभावयोरितरेतरभावानुपपत्तौ "
                                "सिद्धायां तद्धर्माणामपि सुतरामितरेतरभावानुपपत्तिः ।\n\n"
                                "अतः अस्मत्प्रत्ययगोचरे विषयिणि चिदात्मके युष्मत्प्रत्ययगोचरस्य विषयस्य तद्धर्माणां "
                                "चाध्यासः, तद्विपर्ययेण विषयिणस्तद्धर्माणां च विषयेऽध्यासो मिथ्येति भवितुं युक्तम् ।"
                            ),
                            "teeka": (
                                "भाष्यरत्नप्रभाव्याख्या श्रीरामानन्दयतिप्रणीता । यमिह कारुणिकं शरणं गतोऽप्यरिसहोदर आप महत्पदम् । "
                                "तमहमात्मगुहाशयमच्युतं वरदमच्युतपादमुपाश्रये ॥\n\n"
                                "प्रारिप्सितस्य ग्रन्थस्य निर्विघ्नपरिसमाप्त्यर्थं शिष्टाचारानुमितश्रुतिबोधितकर्तव्यताकं "
                                "मङ्गलमाचरति — युष्मदिति ।"
                            ),
                            "teekas": {
                                "RP": (
                                    "भाष्यरत्नप्रभाव्याख्या श्रीरामानन्दयतिप्रणीता । यमिह कारुणिकं शरणं गतोऽप्यरिसहोदर आप महत्पदम् । "
                                    "तमहमात्मगुहाशयमच्युतं वरदमच्युतपादमुपाश्रये ॥\n\n"
                                    "प्रारिप्सितस्य ग्रन्थस्य निर्विघ्नपरिसमाप्त्यर्थं शिष्टाचारानुमितश्रुतिबोधितकर्तव्यताकं "
                                    "मङ्गलमाचरति — युष्मदिति ।"
                                ),
                                "NN": "न्यायनिर्णयः (श्रीआनन्दगिरिः) — इह खलु भगवान् भाष्यकारः शास्तारम्भप्रयोजनं विषयादिकं च दर्शयितुम् अध्यासभाष्यमवतारयति ।",
                                "BH": "भामती (श्रीवाचस्पतिमिश्रः) — अनिर्वाच्याविद्याद्वितयसचिवस्य प्रभवतो विवर्ता यस्यैते वियदनिलतेजोऽब्वनयः ।",
                                "PP": "पञ्चपादिका (श्रीपद्मपादाचार्यः) — अनाद्यनन्तं जगदात्मतत्त्वं नमस्यति श्रीशङ्करभगवत्पूज्यपादशिष्यः ।",
                            },
                        },
                        {
                            "id": "1.2",
                            "heading": "प्रथमः पादः • सूत्रम् २",
                            "subSection": "प्रथमः पादः",
                            "adhikarana": "जन्माद्यधिकरणम्",
                            "moola": "जन्माद्यस्य यतः ॥ २ ॥",
                            "bhashya": (
                                "जन्म उत्पत्तिः आद्यस्य इति तद्गुणसंविज्ञानो बहुव्रीहिः । "
                                "अस्य जगतो नामरूपाभ्यां व्याकृतस्य अनेककर्तृभोक्तृसंयुक्तस्य प्रतिनियतदेशकालनिमित्तक्रियाफलाश्रयस्य "
                                "मनसाप्यचिन्त्यरचनारूपस्य जन्मस्थितिभङ्गं यतः सर्वज्ञात् सर्वशक्तेः कारणाद्भवति, तद्ब्रह्मेति वाक्यशेषः ।"
                            ),
                            "teeka": "रत्नप्रभा — जिज्ञासितस्य ब्रह्मणो लक्षणमाह सूत्रेण — जन्माद्यस्य यतः इति । अस्य प्रपञ्चस्य सृष्ट्यादिकारणत्वं ब्रह्मणो लक्षणम् ।",
                            "teekas": {
                                "RP": "रत्नप्रभा — जिज्ञासितस्य ब्रह्मणो लक्षणमाह सूत्रेण — जन्माद्यस्य यतः इति । अस्य प्रपञ्चस्य सृष्ट्यादिकारणत्वं ब्रह्मणो लक्षणम् ।",
                                "NN": "न्यायनिर्णयः — लक्षणप्रमाणाभ्यां वस्तुसिद्धिः इति न्यायात् पूर्वसूत्रे ब्रह्मजिज्ञासां प्रतिज्ञाय इदानीं तल्लक्षणमाह ।",
                                "BH": "भामती — तदेवं ब्रह्मजिज्ञासायाः प्रयोजनं प्रतिपाद्य, इदानीं जिज्ञास्यस्य ब्रह्मणः स्वरूपलक्षणतटस्थालक्षणे दर्शयति ।",
                            },
                        },
                        {
                            "id": "1.3",
                            "heading": "प्रथमः पादः • सूत्रम् ३",
                            "subSection": "प्रथमः पादः",
                            "adhikarana": "शास्त्रयोनित्वाधिकरणम्",
                            "moola": "शास्त्रयोनित्वात् ॥ ३ ॥",
                            "bhashya": "महतो ऋग्वेदादेः शास्त्रस्य अनेकविद्यास्थानोपबृंहितस्य प्रदीपवत् सर्वार्थद्योतिनः सर्वज्ञकल्पस्य योनिः कारणं ब्रह्म ।",
                            "teeka": "रत्नप्रभा — सर्वज्ञत्वं ब्रह्मणः शास्त्रप्रमाणकत्वेन द्रढयति — शास्त्रयोनित्वादिति ।",
                            "teekas": {
                                "RP": "रत्नप्रभा — सर्वज्ञत्वं ब्रह्मणः शास्त्रप्रमाणकत्वेन द्रढयति — शास्त्रयोनित्वादिति ।",
                                "NN": "न्यायनिर्णयः — शास्त्रस्य वेदराशेर्योनित्वात् कारणत्वात् सर्वज्ञं ब्रह्म ।",
                            },
                        },
                    ],
                },
                {
                    "number": 2,
                    "titleSa": "द्वितीयोऽध्यायः (अविरोधाध्यायः)",
                    "titleEn": "Chapter 2: Avirodha",
                    "entries": [
                        {
                            "id": "2.1",
                            "heading": "प्रथमः पादः • सूत्रम् १",
                            "subSection": "प्रथमः पादः",
                            "adhikarana": "स्मृत्यधिकरणम्",
                            "moola": "स्मृत्यनवकाशदोषप्रसङ्ग इति चेन्नान्यस्मृत्यनवकाशदोषप्रसङ्गात् ॥ १ ॥",
                            "bhashya": "प्रथमेऽध्याये सर्वज्ञं सर्वेश्वरं ब्रह्म जगत उत्पत्त्यादिकारणमिति वेदान्तवाक्येभ्यः समन्वितम् । इदानीं स्मृतिन्यायविरोधपरिहारः क्रियते ।",
                            "teeka": "रत्नप्रभा — द्वितीयेऽध्याये स्वपक्षदोषपरिहारः परपक्षदूषणं च प्रतिपाद्यते ।",
                            "teekas": {
                                "RP": "रत्नप्रभा — द्वितीयेऽध्याये स्वपक्षदोषपरिहारः परपक्षदूषणं च प्रतिपाद्यते ।",
                            },
                        }
                    ],
                },
                {
                    "number": 3,
                    "titleSa": "तृतीयोऽध्यायः (साधनाध्यायः)",
                    "titleEn": "Chapter 3: Sadhana",
                    "entries": [
                        {
                            "id": "3.1",
                            "heading": "प्रथमः पादः • सूत्रम् १",
                            "subSection": "प्रथमः पादः",
                            "adhikarana": "तदन्तरप्रतिपत्त्यधिकरणम्",
                            "moola": "तदन्तरप्रतिपत्तौ रंहति संपरिष्वक्तः प्रश्ननिरूपणाभ्याम् ॥ १ ॥",
                            "bhashya": "अथेदानीं वैराग्योत्पादनाय जीवस्य संसारगत्यागमनं निरूप्यते ।",
                            "teeka": "रत्नप्रभा — तृतीयेऽध्याये साधनानि विचार्यन्ते ।",
                            "teekas": {"RP": "रत्नप्रभा — तृतीयेऽध्याये साधनानि विचार्यन्ते ।"},
                        }
                    ],
                },
                {
                    "number": 4,
                    "titleSa": "चतुर्थोऽध्यायः (फलाध्यायः)",
                    "titleEn": "Chapter 4: Phala",
                    "entries": [
                        {
                            "id": "4.1",
                            "heading": "प्रथमः पादः • सूत्रम् १",
                            "subSection": "प्रथमः पादः",
                            "adhikarana": "आवृत्त्यधिकरणम्",
                            "moola": "आवृत्तिरसकृदुपदेशात् ॥ १ ॥",
                            "bhashya": "तृतीयेऽध्याये विद्यासाधनानि निरूपितानि । चतुर्थे तु विद्याफलं मोक्षो निरूप्यते ।",
                            "teeka": "रत्नप्रभा — आवृत्तिः श्रवणमनननिदिध्यासनानामसकृदुपदेशात् कर्तव्या ।",
                            "teekas": {"RP": "रत्नप्रभा — आवृत्तिः श्रवणमनननिदिध्यासनानामसकृदुपदेशात् कर्तव्या ।"},
                        }
                    ],
                },
            ],
        },
        {
            "id": "gita",
            "collection": "prasthana",
            "category": "gita",
            "titleSa": "श्रीमद्भगवद्गीता",
            "titleEn": "Srimad Bhagavad Gita",
            "authorSa": shankara,
            "proseLabelSa": "श्रीशाङ्करभाष्यम्",
            "teekaNameSa": "आनन्दगिरिटीका",
            "teekaOptions": [{"id": "AG", "nameSa": "आनन्दगिरिटीका"}],
            "chapters": [
                {
                    "number": 2,
                    "titleSa": "द्वितीयोऽध्यायः (साङ्ख्ययोगः)",
                    "titleEn": "Chapter 2: Sankhya Yoga",
                    "entries": [
                        {
                            "id": "2.11",
                            "heading": "श्लोकः ११",
                            "subSection": "",
                            "adhikarana": "",
                            "moola": "अशोच्यानन्वशोचस्त्वं प्रज्ञावादांश्च भाषसे ।\nगतासूनगतासूंश्च नानुशोचन्ति पण्डिताः ॥ २-११ ॥",
                            "bhashya": "तत्रैवमशोक्येषु भीष्मद्रोणादिषु अनुशोचन्तमर्जुनं प्रति भगवान् वासुदेवः परमात्मतत्त्वमुपदिशति — अशोच्यानिति ।",
                            "teeka": "आनन्दगिरिटीका — गीताशास्त्रस्य मुख्यं तात्पर्यं परमात्मज्ञानेनैव मोक्ष इति दर्शयति ।",
                            "teekas": {"AG": "आनन्दगिरिटीका — गीताशास्त्रस्य मुख्यं तात्पर्यं परमात्मज्ञानेनैव मोक्ष इति दर्शयति ।"},
                        }
                    ],
                }
            ],
        },
    ]


def ingest_book(conn: sqlite3.Connection, book: dict, sort_order: int):
    book_id = book["id"]
    collection = book.get("collection", "prasthana")
    category = book.get("category", "upanishad")
    title_sa = book.get("titleSa", book_id)
    title_en = book.get("titleEn", book_id)
    author_sa = book.get("authorSa", "")
    prose_label_sa = book.get("proseLabelSa", "श्रीशाङ्करभाष्यम्")
    teeka_name_sa = book.get("teekaNameSa", "")
    teeka_options = book.get("teekaOptions", [])
    if not teeka_options and teeka_name_sa:
        teeka_options = [{"id": "default", "nameSa": teeka_name_sa}]

    chapters = book.get("chapters", [])

    conn.execute(
        """
        INSERT OR REPLACE INTO books (
            id, collection, category, title_sa, title_en, author_sa,
            prose_label_sa, teeka_name_sa, teeka_options_json, chapter_count, sort_order
        ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
        """,
        (
            book_id,
            collection,
            category,
            title_sa,
            title_en,
            author_sa,
            prose_label_sa,
            teeka_name_sa,
            json.dumps(teeka_options, ensure_ascii=False),
            len(chapters),
            sort_order,
        ),
    )

    for chap in chapters:
        chap_num = int(chap.get("number", 1))
        chap_title_sa = chap.get("titleSa", f"अध्यायः {chap_num}")
        chap_title_en = chap.get("titleEn", f"Chapter {chap_num}")
        entries = chap.get("entries", [])

        conn.execute(
            """
            INSERT OR REPLACE INTO chapters (book_id, number, title_sa, title_en, entry_count)
            VALUES (?, ?, ?, ?, ?)
            """,
            (book_id, chap_num, chap_title_sa, chap_title_en, len(entries)),
        )

        for idx, entry in enumerate(entries):
            entry = format_entry(entry)
            teekas_map = entry.get("teekas", {})
            teeka_primary = entry.get("teeka", "")
            if not teekas_map and teeka_primary:
                first_id = teeka_options[0]["id"] if teeka_options else "default"
                teekas_map = {first_id: teeka_primary}

            # Concatenate all teekas into FTS5 teeka column so every commentary is searchable
            all_teeka_text = "\n\n".join(v for v in teekas_map.values() if v) or teeka_primary

            conn.execute(
                """
                INSERT INTO entries (
                    book_id, chapter_number, entry_index, entry_id,
                    heading, sub_section, adhikarana, moola, bhashya, teeka, teekas_json
                ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)
                """,
                (
                    book_id,
                    chap_num,
                    idx,
                    str(entry.get("id", f"{chap_num}.{idx + 1}")),
                    entry.get("heading", ""),
                    entry.get("subSection", ""),
                    entry.get("adhikarana", ""),
                    entry.get("moola", ""),
                    entry.get("bhashya", ""),
                    all_teeka_text,
                    json.dumps(teekas_map, ensure_ascii=False),
                ),
            )


def build_db(input_dir: Path | None, output_path: Path, seed_demo: bool):
    output_path.parent.mkdir(parents=True, exist_ok=True)
    if output_path.exists():
        output_path.unlink()

    conn = sqlite3.connect(str(output_path))
    conn.execute("PRAGMA journal_mode = OFF;")
    conn.execute("PRAGMA synchronous = OFF;")
    conn.executescript(SCHEMA_SQL)

    books_loaded: list[dict] = []
    seen_ids: set[str] = set()

    if input_dir and input_dir.exists():
        catalog_path = input_dir / "catalog.json"
        if catalog_path.exists():
            catalog = json.loads(catalog_path.read_text(encoding="utf-8"))
            for item in catalog:
                book_file = input_dir / item["file"]
                if book_file.exists():
                    book_data = json.loads(book_file.read_text(encoding="utf-8"))
                    books_loaded.append(book_data)
                    seen_ids.add(book_data["id"])
        else:
            for p in sorted(input_dir.glob("*.json")):
                if p.name == "catalog.json":
                    continue
                book_data = json.loads(p.read_text(encoding="utf-8"))
                books_loaded.append(book_data)
                seen_ids.add(book_data["id"])

    if seed_demo or "brahmasutra" not in seen_ids:
        for demo in get_demo_books():
            if demo["id"] not in seen_ids:
                books_loaded.append(demo)
                seen_ids.add(demo["id"])

    for order, book in enumerate(books_loaded):
        ingest_book(conn, book, order)

    conn.execute("INSERT INTO meta(key, value) VALUES ('schema_version', '1')")
    conn.execute("INSERT INTO meta(key, value) VALUES ('book_count', ?)", (str(len(books_loaded)),))
    conn.execute("INSERT INTO entries_fts(entries_fts) VALUES('optimize');")
    conn.commit()
    conn.execute("VACUUM;")
    conn.close()

    size_kb = output_path.stat().st_size / 1024.0
    print(f"Built {output_path} ({len(books_loaded)} books, {size_kb:.1f} KB)")


def main():
    parser = argparse.ArgumentParser(description="Build SQLite FTS5 corpus database")
    parser.add_argument(
        "--input",
        type=Path,
        default=Path("corpus_json"),
        help="Directory containing catalog.json and book JSON files "
        "(fetch_advaita_sharada.py output; default: corpus_json)",
    )
    parser.add_argument(
        "--output",
        type=Path,
        default=Path("resources/corpus.sqlite"),
        help="Output SQLite database path (default: resources/corpus.sqlite)",
    )
    parser.add_argument(
        "--seed-demo",
        action="store_true",
        help="Include demo Prasthana Trayi entries if not present in input",
    )
    args = parser.parse_args()
    build_db(args.input, args.output, args.seed_demo)


if __name__ == "__main__":
    main()
