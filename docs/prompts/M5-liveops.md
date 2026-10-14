# M5 — LiveOps: daily schedule, weekly minis, Christmas case, achievements, Full Casebook

Prereq: M4 exit criteria met.

1. **Remote Config**: `daily_schedule` (JSON array of {date, miniId, variant}), `ai_enabled`, `ai_model_class`, `cdn_base`, `hint_price`, `interrogation_cap`. Write `tools/make_schedule.py` that generates 90 days of schedule from the mini pool (no repeats within 30 days) and prints the JSON for the dashboard. Document the dashboard steps in `docs/LIVEOPS.md`.
2. **Weekly minis**: `/new-case` workflow for minis; author 6 more minis (20 total); validator green; add them to the schedule.
3. **Seasonal — "A Christmas Poisoning"** (GDD §10.2): one long case, 3 variants, reuse `scene_hub_study` + existing portraits where plausible; list required new art in `docs/ART_REQUESTS.md`; time-limited sale flag via Remote Config.
4. **Achievements**: local list → Steam achievements + Game Center/Play Games mapping tables; "Full Casebook" per case; "Found every Inkwell"; "7-day streak".
5. **Casebook library polish**: re-readable write-ups, share any solved case card.
6. **Telemetry review**: dashboard queries doc for the KPIs in Design Bible §7; add any missing events.

Exit criteria: schedule generator output validated by a test; 20 minis green; Christmas case playable in all variants; achievements unlock in Editor (mock) and are listed for stores; `docs/LIVEOPS.md` complete.
