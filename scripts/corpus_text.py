#!/usr/bin/env python3
"""The corpus typography, in one place.

Everything that decides where a space goes in the corpus lives here, so the same
rules are applied when text is written into ``resources/corpus.sqlite`` and when
it is exported back out to the Android JSON assets. The rules are idempotent:
applying them twice changes nothing.

Two layers, because they are not the same text:

Every layer keeps its line breaks, because the source writes them that way:
``a line is a quoted sūtra or mantra, the gloss on it, or a pāda, not a wrapped
paragraph. An earlier rule joined a single newline into a space, which ran the
maṅgala verses of a ṭīkā together into one paragraph, so it is gone:
checked over all 40 texts, no commentary block is wrapped prose — 38,668 blocks
end every line with punctuation, and the rest are verses whose pādas continue
into the next line without one.

The one break that is not a line is the one a gloss takes: the source ends its
line right after a dash, and the word after the dash opens the next line — 38 of
the 38 dashes in बृहदारण्यक 1.1's आनन्दगिरीटीका. That break is a space, so the
gloss wraps with the rest of its sentence rather than standing alone on a short
line with the line behind it empty. The edition's long dash is a small hyphen.

The rules themselves:

1. a verse number is one unit: ``॥ १ ॥`` becomes ``॥१॥``;
2. the line break after a gloss's dash is a space, and the dash a hyphen
   (``—\\n`` becomes ``- ``);
3. no space at all before ``,`` ``;`` ``|``;
4. one **non-breaking** space between a word and a following daṇḍa (``।`` /
   ``॥``). The space is kept — it is how the corpus is set — but it cannot be a
   line-break opportunity, so a line can never begin with a bare daṇḍa.
"""
import re

NBSP = "\u00A0"
VERSE_NUMBER = re.compile(r"॥[ \u00A0]*([०-९0-9](?:[\u200C\u200D]?[०-९0-9])*)[ \u00A0]*॥")
SPACE_AFTER_DANDA_NUMBER = re.compile(r"([।॥])[ \u00A0]+(?=[०-९0-9])")
SPACE_BEFORE_WESTERN = re.compile(r"[ \u00A0]+(?=[,;|])")
# A gloss's dash: the break after it is a space, and the dash a small hyphen.
GLOSS_DASH_BREAK = re.compile(r"[ \u00A0]*[\u2014\u2013][ \u00A0]*\n[ \u00A0]*")
GLOSS_DASH = re.compile(r"[ \u00A0]*[\u2014\u2013][ \u00A0]*")
# The hyphen of a gloss stands between spaces: ``word - word``.
GLOSS_HYPHEN = re.compile(r"(?<![ \u00A0\n])-[ \u00A0]+")
DANDA = "।॥"
# The fields that hold a ṭīkā per key.
PROSE_MAP_FIELDS = {"teekas"}

COUNT_KEYS = (
    "verse numbers tightened",
    "spaces removed after a daṇḍa before a number",
    "spaces removed before , ; |",
    "daṇḍa spaces made non-breaking",
    "line breaks after a gloss's dash joined",
    "gloss dashes made hyphens",
    "spaces put before a gloss's hyphen",
)

counts = {key: 0 for key in COUNT_KEYS}


def tighten(text: str) -> str:
    """Verse numbers, the gloss's dash, western punctuation, the daṇḍa space."""
    text, added = VERSE_NUMBER.subn(r"॥\1॥", text)
    counts["verse numbers tightened"] += added
    text, added = GLOSS_DASH_BREAK.subn("- ", text)
    counts["line breaks after a gloss's dash joined"] += added
    text, added = GLOSS_DASH.subn("- ", text)
    counts["gloss dashes made hyphens"] += added
    text, added = GLOSS_HYPHEN.subn(" - ", text)
    counts["spaces put before a gloss's hyphen"] += added
    text, added = SPACE_AFTER_DANDA_NUMBER.subn(r"\1", text)
    counts["spaces removed after a daṇḍa before a number"] += added
    text, added = SPACE_BEFORE_WESTERN.subn("", text)
    counts["spaces removed before , ; |"] += added

    out = []
    made = 0
    for ch in text:
        if ch in DANDA:
            while out and out[-1] in (" ", NBSP):
                out.pop()
            prev = out[-1] if out else "\n"
            if (
                prev not in "\n\r"
                and not prev.isspace()
                and not ("०" <= prev <= "९")
                and not prev.isdigit()
            ):
                out.append(NBSP)
                made += 1
        out.append(ch)
    counts["daṇḍa spaces made non-breaking"] += made
    return "".join(out)


def format_node(node, key: str | None = None):
    """Apply the rules to a JSON tree of any shape."""
    if isinstance(node, str):
        return tighten(node)
    if isinstance(node, list):
        return [format_node(item, key) for item in node]
    if isinstance(node, dict):
        return {name: format_node(value, name) for name, value in node.items()}
    return node


def format_entry(entry: dict) -> dict:
    """One verse and its commentaries, ready for the database or the JSON."""
    return format_node(entry)
