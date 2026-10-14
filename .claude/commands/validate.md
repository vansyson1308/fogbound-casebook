Run the content validator and fix anything red:
1. `python tools/validate_cases.py --strings content/strings`
2. If `content/` changed, run `python tools/extract_strings.py` and `python tools/sync_content.py`.
3. Report failures/warnings in one table; fix FAILs in the JSON (never by weakening the validator); re-run until green.
