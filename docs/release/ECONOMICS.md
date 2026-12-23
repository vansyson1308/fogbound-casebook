# Economics of the first release

**The first release is free and earns nothing.** This model is for the version that sells Pack 1.

A model to edit, not a forecast. There is no market data in it: a number is either a published rule, a target from our own documents, an open owner decision, or an assumption with nothing behind it. The script labels each one.

```
python tools/economics.py                                    # table on screen
python tools/economics.py --set price_usd=4.99               # one input, all scenarios
python tools/economics.py --set base.buy_rate=0.03 --cost art=1200
python tools/economics.py --csv > docs/release/economics.csv # spreadsheet copy
```

## Formula

```
price without tax   = price / (1 + tax included in the price)
proceeds per sale   = price without tax x (1 - total store share)      one share per store, applied once
sales kept          = installs x finish rate x buy rate x (1 - refund rate)
contribution        = sales kept x proceeds per sale - promotion
installs to cover X = X / contribution per install
```

**No double counting.** Google now splits its share into a service fee and a billing fee. The input `fee_google` is their sum. Apple's 15 % or 30 % already includes payment processing. Never subtract card fees, "platform fees" or sales tax a second time. Where the store collects the tax, it is taken out before the share.

## Inputs

| Input | Low | Base | High | Kind | Where it comes from |
|---|---|---|---|---|---|
| Price, USD | 3.99 | 3.99 | 3.99 | owner | Proposed, not approved |
| Apple share | 30 % | 15 % | 15 % | rule | 15 % needs enrolment in the Small Business Program (matrix A22) |
| Google share, total | 30 % | 15 % | 15 % | rule | Play Console Help, read 2026-12-23 (matrix G17). First 1M USD a year: 10 % + 5 % billing in US, UK, EEA, Australia and Japan; 15 % elsewhere **only after enrolment** in the 15 % tier, else 30 % (low) |
| Installs from Apple | 50 % | 50 % | 50 % | assumption | None |
| Refunded purchases | 10 % | 5 % | 2 % | assumption | None |
| Installs that finish Chapter 1 | 5 % | 10 % | 20 % | assumption | None |
| Finishers who buy | 1 % | 2 % | 4 % | target | 2 % is the design target in `docs/TELEMETRY.md`, not something observed |
| Paid promotion per install | 0 | 0 | 0 | owner | None planned |

## Result per 1,000 installs (USD, before the publisher's income tax)

| | Low | Base | High |
|---|---|---|---|
| Proceeds per sale | 2.79 | 3.39 | 3.39 |
| Buyers | 0.5 | 2 | 8 |
| Contribution | 1.26 | 6.44 | 26.59 |
| Highest affordable cost per install | 0.0013 | 0.0064 | 0.0266 |
| Installs needed to cover the Apple membership alone (99 USD a year) | 78,769 | 15,364 | 3,724 |

**What this says.** Under these assumptions one 3.99 USD pack does not pay for bought installs: in the base case an install brings in about two thirds of a cent. The free game has to reach people without paid advertising, or the two rates (finishing and buying) must turn out far above the assumptions. A change in price helps less than either rate: 4.99 instead of 3.99 raises the base case from 6.44 to 8.06, while doubling the finish rate doubles it.

## Costs

Only the Apple membership (99 USD a year, Apple's enrolment page, opened 2026-12-23) is entered. The script prints the rest as **NOT ENTERED** instead of treating it as zero: Google registration, domain and mail, Cloudflare, Unity services, Pack 1 art, legal and tax advice, test devices. Add them with `--cost name=usd`.

## Left out on purpose

- Income tax, withholding tax and exchange costs: ask an accountant in the publisher's country.
- Apple and Google price tiers outside the US, and tax-inclusive prices: set `tax_in_price` per country.
- AI running costs: live AI is off.
- The Christmas case, hints and decorations: not on sale.
- Lifetime value, retention curves and organic uplift: we have no data for them.

## Replace assumptions with facts

At day 7 enter: finish rate and buy rate from store reports and analytics (`LAUNCH_KIT.md` section 1, mind the opt-in gap), refunds from both consoles, and the real proceeds per sale from the first financial reports. If the script then still needs more installs than the storefronts can bring, change the plan rather than the assumptions.
