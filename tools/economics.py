#!/usr/bin/env python3
"""Unit economics of the one paid pack. Every input is visible and editable; nothing here is a forecast.

    python tools/economics.py                                  # low / base / high, per 1,000 installs
    python tools/economics.py --set price_usd=4.99             # change one input in every scenario
    python tools/economics.py --set base.buy_rate=0.03         # change one scenario
    python tools/economics.py --cost art=1200 --cost tax_advice=300   # enter one-off or first-year costs in USD
    python tools/economics.py --csv > docs/release/economics.csv

Fee rule: `fee_apple` and `fee_google` are the TOTAL share a store keeps (on Google: service fee plus billing fee).
It is applied once, to the price without tax. Do not also subtract a processing fee.
Documentation: docs/release/ECONOMICS.md. Standard library only.
"""
import argparse
import csv
import math
import sys

SCENARIOS = ("low", "base", "high")
# name: ((low, base, high), kind, note). kind: rule = published, owner = undecided, target = design target,
# assumption = a guess with NO data behind it.
INPUTS = {
    "price_usd": ((3.99, 3.99, 3.99), "owner", "proposed US price without sales tax, not approved"),
    "tax_in_price": ((0.0, 0.0, 0.0), "rule", "0 where the shown price excludes tax (US). Use e.g. 0.10 where tax is inside the price"),
    "fee_apple": ((0.30, 0.15, 0.15), "rule", "15 % only after enrolment in the Small Business Program; low = not enrolled"),
    "fee_google": ((0.30, 0.15, 0.15), "rule", "first 1M USD: 10 % service + 5 % billing in US/UK/EEA/AU/JP; 15 % elsewhere only if enrolled; low = not enrolled"),
    "apple_share": ((0.5, 0.5, 0.5), "assumption", "share of installs that come from Apple"),
    "refund_rate": ((0.10, 0.05, 0.02), "assumption", "share of purchases refunded or voided"),
    "finish_rate": ((0.05, 0.10, 0.20), "assumption", "installs that finish all three Chapter 1 cases"),
    "buy_rate": ((0.01, 0.02, 0.04), "target", "finishers who buy; base = the 2 % design target in docs/TELEMETRY.md"),
    "ad_cost_per_install": ((0.0, 0.0, 0.0), "owner", "paid promotion; 0 = none planned"),
}
# First-year costs in USD. None = not known: shown as missing, never treated as zero silently.
COSTS = {
    "apple_membership": 99.0,       # developer.apple.com/programs/enroll, opened 2026-12-23, per year
    "google_registration": None,    # one-off; confirm in Play Console
    "domain_and_mail": None,
    "cloudflare": None,             # the pricing page could not be opened
    "unity_services": None,         # secondary sources describe free tiers; confirm in the dashboard
    "art": None,
    "legal_and_tax_advice": None,
    "test_devices": None,
}


def defaults():
    return {s: {k: v[0][i] for k, v in INPUTS.items()} for i, s in enumerate(SCENARIOS)}


def model(x, installs=1000.0):
    """One scenario. Money in USD, before the publisher's income tax."""
    for k, v in x.items():
        if k in ("price_usd", "ad_cost_per_install"):
            ok = v >= 0
        elif k == "tax_in_price":
            ok = 0 <= v < 1
        else:
            ok = 0 <= v <= 1
        if not ok:
            raise ValueError(f"{k}={v} is out of range")
    net_price = x["price_usd"] / (1 + x["tax_in_price"])
    apple, google = net_price * (1 - x["fee_apple"]), net_price * (1 - x["fee_google"])
    per_sale = apple * x["apple_share"] + google * (1 - x["apple_share"])
    buyers = installs * x["finish_rate"] * x["buy_rate"]
    kept = buyers * (1 - x["refund_rate"])  # a refunded sale brings in nothing
    proceeds = kept * per_sale
    ads = installs * x["ad_cost_per_install"]
    return {
        "proceeds_per_sale_apple": apple,
        "proceeds_per_sale_google": google,
        "buyers": buyers,
        "sales_kept": kept,
        "proceeds": proceeds,
        "promotion": ads,
        "contribution": proceeds - ads,
        "contribution_per_install": (proceeds - ads) / installs if installs else 0.0,
        "max_affordable_cost_per_install": proceeds / installs if installs else 0.0,
    }


def installs_needed(fixed, x):
    per = model(x)["contribution_per_install"]
    return math.ceil(fixed / per) if per > 0 else None


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--set", action="append", default=[], metavar="[scenario.]input=value")
    ap.add_argument("--cost", action="append", default=[], metavar="name=usd")
    ap.add_argument("--installs", type=float, default=1000.0)
    ap.add_argument("--csv", action="store_true")
    a = ap.parse_args()
    x, costs = defaults(), dict(COSTS)
    try:
        for item in a.set:
            key, value = item.split("=", 1)
            scenario, _, name = key.rpartition(".")
            if name not in INPUTS or (scenario and scenario not in SCENARIOS):
                ap.error(f"unknown input {key}")
            for s in [scenario] if scenario else SCENARIOS:
                x[s][name] = float(value)
        for item in a.cost:
            key, value = item.split("=", 1)
            costs[key] = float(value)
        if a.installs <= 0:
            ap.error("--installs must be above 0")
        out = {s: model(x[s], a.installs) for s in SCENARIOS}
    except ValueError as e:
        ap.error(str(e))
    known = sum(v for v in costs.values() if v is not None)
    missing = [k for k, v in costs.items() if v is None]

    if a.csv:
        w = csv.writer(sys.stdout, lineterminator="\n")
        w.writerow(["row", "kind", *SCENARIOS, "note"])
        for k, (_, kind, note) in INPUTS.items():
            w.writerow([k, kind, *(x[s][k] for s in SCENARIOS), note])
        for k in out["base"]:
            w.writerow([k, "result", *(round(out[s][k], 4) for s in SCENARIOS), f"for {a.installs:g} installs"])
        for k, v in costs.items():
            w.writerow([k, "cost", *(["" if v is None else v] * 3), "NOT ENTERED" if v is None else "first year, USD"])
        w.writerow(["installs_to_cover_entered_costs", "result", *(installs_needed(known, x[s]) or "never" for s in SCENARIOS), "ignores costs marked NOT ENTERED"])
        return 0

    print(f"{'INPUT':34}{'kind':12}" + "".join(f"{s:>10}" for s in SCENARIOS))
    for k, (_, kind, _) in INPUTS.items():
        print(f"{k:34}{kind:12}" + "".join(f"{x[s][k]:>10.3f}" for s in SCENARIOS))
    print(f"\nRESULT for {a.installs:g} installs (USD, before income tax)")
    for k in out["base"]:
        print(f"{k:46}" + "".join(f"{out[s][k]:>10.4f}" for s in SCENARIOS))
    print(f"\nCosts entered: {known:.2f} USD. NOT ENTERED: {', '.join(missing) or 'none'}")
    print(f"{'installs needed to cover the entered costs':46}" + "".join(f"{installs_needed(known, x[s]) or 'never':>10}" for s in SCENARIOS))
    print("\nThese are assumptions, not a forecast. Replace them with our own numbers at day 7.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
