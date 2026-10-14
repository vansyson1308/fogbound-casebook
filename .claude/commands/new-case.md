Author a new case JSON in content/cases/ for: $ARGUMENTS
Follow docs/CASE_AUTHORING.md (if missing, follow Case 1 as the exemplar) and content/schema/case.schema.json:
- 3 variants, shared scene with variant slots (overlays, variantText), 2–3 herrings, every culprit with ≥ 3 breaking deductions and ≥ 3 Pressure reachable from triggers, aliases on every topic (EN + VI), clueTokens on every fact, reveal steps per variant, scripted confession + breakLines.
- No Sherlock Holmes canon. No gore. Deaths discovered, never shown.
- Run /validate until green, then `python tools/extract_strings.py` and add the evidence icon IDs you need to docs/ART_REQUESTS.md if they don't exist in Art/Evidence.
