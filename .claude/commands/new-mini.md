Author a new Morning Edition mini in content/minis/ for: $ARGUMENTS
Follow docs/CASE_AUTHORING.md and copy the structure of an existing mini (content/minis/m01_mainspring.json):
- `daily: true`, `free: true`, `chapter: 0`, next free `order`, `maxAttempts: 1`, `tutorial: false`, `par: 10`; exactly 1 scene, 2–3 Chapter 1 suspects (existing portraits), 3 variants (a different culprit each where possible; shared culprits need different motive/method/proof).
- Cozy small crime, set before the story cases; never reuse a story case's clues, motive or solution, and never repeat an existing mini's premise (list m01…mNN titles first).
- Chips-only solvable: proof of 2–3 cards reachable via scene + suggested questions + Board; every culprit reaches Pressure ≥ 3 from triggers; one Inkwell hotspot; hotspots placed over drawn objects (look at the scene PNG).
- Strings: `python tools/extract_strings.py content/minis/<id>.json`, then `--lang vi` and translate every TODO (word clue tokens need `|` VI alternates).
- Run /validate until green, then `python tools/make_schedule.py --start <first day> --days 90` and paste the JSON into Remote Config `daily_schedule` (docs/LIVEOPS.md).
