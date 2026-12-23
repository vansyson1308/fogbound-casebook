# Launch kit - first release

**The first release is free.** Steps F7b to F11 of the funnel, answers M1 to M4 and every check about payments wait for Pack 1 (`SELLING_PACK1.md`). What this release should teach us is F7: how many players finish Chapter 1. That number decides whether 105 more pictures are worth their price.

Nothing in this file has been switched on. Publishing, prices, storefronts and posts all need the owner's approval.

## 1. Funnel

Source: Unity Analytics events in `docs/TELEMETRY.md`. Users = distinct player ids. **Everything here describes only players who said yes to the statistics question** (off until answered; implemented in code, not yet observed on a device). They may play differently from the rest. Installs, revenue and refunds come from App Store Connect and Play Console; never divide a store number by an analytics number.

| # | Step | Numerator | Denominator | Window | Exclusions |
|---|---|---|---|---|---|
| F1 | Started a case | users with `case_open{caseId=c01_clockmaker}` | users with `app_open` for the first time | 24 h after first open | T |
| F2 | First clue | `funnel_c01_clockmaker{step=first_clue}` | F1 numerator | 24 h | T |
| F3 | First deduction | `step=first_deduction` | F2 numerator | 24 h | T |
| F4 | Tutorial done | milestone `tutorial_complete` | F1 numerator | 24 h | T |
| F5 | Accused in case 1 | `step=accused` | users with `step=briefing_seen` | 72 h | T |
| F6 | Finished case 1 | `funnel_c01_clockmaker{step=verdict_seen}` | F1 numerator | 72 h | T |
| F7 | Finished Chapter 1 | users with `free_arc_complete` | F1 numerator | 7 days | T |
| F7b | Saw the offer | users with `offer_view` | F7 numerator | 7 days | T |
| F8 | Tried to buy | `purchase_started{productId=pack1_lamplighter}` | F7 numerator; report buyers who skipped Chapter 1 separately | 7 days | T, S |
| F9 | Bought | `purchase{productId=pack1_lamplighter}` | F8 numerator | 24 h after F8 | T, S. A pending payment is not a failure |
| F10 | Failed purchase | `purchase_not_completed` | F8 numerator | 24 h | T, S. Split by `status`; `cancelled` and `deferred` are not faults |
| F11 | Played what was bought | `case_open{caseId=c04_lamplighter_1}` | F9 numerator | 48 h after F9 | T, S |
| F12 | Came back for the daily | `daily_complete` on at least 2 dates | users with one `daily_complete` | 7 days | T |

**T** = remove owner, team and tester ids, builds that are not the store build, and platforms `OSXEditor`, `WindowsEditor`, `LinuxEditor`. **S** = remove sandbox and test purchases; use the store report as the truth for F9.

Known holes, to be fixed or remembered:

- `shop_open{source}` and `caseId` on `accusation` are new (implemented in code, not yet observed on a device). Until both are seen in the dashboard, do not report F7b or the pack-conversion query in `docs/TELEMETRY.md`; `funnel_c03_telegram` is the fallback.
- Players who bought but refused statistics appear in the stores only, so F9 is always lower than sales.
- An event missing from the dashboard's Event Manager is dropped silently. Test every event with the release candidate.
- Refused, unanswered or switched-off statistics leave no trace, so the size of that group is unknown. Compare first-time `app_open` users with store installs as a rough hint only.
- With few users, write counts ("3 of 11"), not percentages. Do not judge a step below 100 users in its denominator (house rule, not a statistical guarantee).

## 2. Storefronts: proposal for approval

Principle: few, English-language, reversible. The game laws and tax rules of these countries were **not** researched for this file.

| Stage | Storefronts | Condition | Approved? |
|---|---|---|---|
| 0 | TestFlight and Google closed testing | Accounts exist; 12 testers for 14 days if the Google account needs it | [ ] |
| 1 | New Zealand, Australia | Google keeps 15 % of the first 1M USD in New Zealand only after **enrolment** in the 15 % tier (matrix G17). All blockers in `POLICY_MATRIX.md` section A closed; regional age ratings read | [ ] |
| 2 | Canada | Stage 1 stable for 7 days; French-language duties checked for Quebec | [ ] |
| 3 | United States | Google cannot exclude a single state (G19). Counsel has answered on Texas (in force since June 2026) and California (Play signals from January 2027) | [ ] |
| Not selected | Vietnam | Licence question open | - |
| Not selected | EEA, UK | Consent, trader status, controller and transfer terms open | - |
| Not selected | Everywhere else | Not reviewed. Brazil has age-signal and rating rules of its own | - |

Reasons to start small: Google cannot halt the **first** release on a track, and Apple's phased release exists only for updates. A short country list is the only throttle on day one.

## 3. Checkpoints

Owner of each check: the person on duty, named before launch. No name, no launch.

**Before pressing release:** gates in `POLICY_MATRIX.md` section A closed; one deletion done on the store build on each platform (when selling: also a purchase, restore and refund); `daily_schedule` published. The schedule file in the repo ends on **29 January 2027**: extend it first. Someone has rehearsed `ROLLBACK_RUNBOOK.md`.

| When | Look at | Act if |
|---|---|---|
| **Launch, first 2 hours** | Store page in each country; install from the store on both phones; first case, daily, delete my data. When selling: price, product, purchase, restore, Worker `/healthz` | A crash at start: runbook R5. When selling, a payment without a pack: R1 or R2 |
| **24 hours** | Crashes and ANRs in both consoles; F1-F4; unanswered mail; first reviews. When selling: `purchase_not_completed` by status, Worker `retry` and `rejected` counts | A crash above 1 % of sessions (house rule). When selling, a buyer without access: solve that before anything else |
| **72 hours** | F5, F6; daily board loads. When selling, **Google acknowledgement:** no order unacknowledged or automatically refunded; refunds against sales; store orders against ledger rows | Fewer than half of the openers finish case 1 (house rule): look at F2-F5 first. When selling, one automatic refund for missing acknowledgement: stop sales (R2) and fix |
| **Day 7** | F7 and F12 in counts, into `tools/economics.py`; list of the five most common complaints; storefront stage decision | Decide: continue, fix, or stop. Write down why |

## 4. Support answers

Fill REPLACE_WITH_ values. Never ask for card numbers, passwords or identity papers. Never ask for a good review in return for help.

| Case | English | Tiếng Việt |
|---|---|---|
| **M1 Paid, still locked** | Thank you for writing, and I am sorry the pack did not open. Please check that you are online and signed in with the store account you paid with. Then open Office, Shop, and tap Restore purchases. If it stays locked, send us the order number and date from the store's email. Please do not buy it again. | Cảm ơn bạn đã viết, và xin lỗi vì gói vụ án chưa mở. Bạn hãy kiểm tra máy có mạng và đang đăng nhập đúng tài khoản cửa hàng đã trả tiền. Sau đó mở Văn phòng, Cửa hàng, rồi chạm Khôi phục giao dịch. Nếu vẫn khóa, hãy gửi chúng tôi mã đơn hàng và ngày mua trong email của cửa hàng. Bạn đừng mua lại nhé. |
| **M2 Payment pending** | Your payment is still being confirmed by the store. This can take a while with some payment methods. The pack opens after the confirmation. You do not need to pay again. | Cửa hàng vẫn đang xác nhận thanh toán của bạn. Với một số cách trả tiền, việc này có thể mất thời gian. Gói sẽ mở sau khi được xác nhận. Bạn không cần trả tiền lần nữa. |
| **M3 Refund** | Refunds are decided by the store you paid. For Apple: reportaproblem.apple.com. For Google: your order history in Google Play. After a refund the pack is locked again and the rest of your progress stays. If something is broken, tell us as well, so that we can fix it. | Cửa hàng nơi bạn trả tiền quyết định việc hoàn tiền. Với Apple: reportaproblem.apple.com. Với Google: lịch sử đơn hàng trong Google Play. Sau khi hoàn tiền, gói sẽ khóa lại, tiến trình khác của bạn vẫn còn. Nếu có lỗi, bạn cũng hãy cho chúng tôi biết để sửa. |
| **M4 Other platform** | A purchase belongs to the store where it was made. We cannot move it between Apple and Google. | Món đã mua thuộc về cửa hàng nơi bạn mua. Chúng tôi không chuyển được giữa Apple và Google. |
| **M5 Delete my data** | In the game: Settings, Delete my data, Delete everything, while you are online. If part of it has to wait, the game tells you and finishes the next time you open it online. If you no longer have the game, or want a daily board entry removed, send us your player code from Settings, or your device type, country and the dates you played. We answer within REPLACE_WITH_RESPONSE_TIME. | Trong trò chơi: Cài đặt, Xóa dữ liệu của tôi, Xóa tất cả, khi máy có mạng. Nếu có phần phải chờ, trò chơi sẽ báo và làm nốt ở lần mở sau khi có mạng. Nếu bạn không còn trò chơi, hoặc muốn xóa một dòng trên bảng xếp hạng ngày, hãy gửi mã người chơi trong Cài đặt, hoặc loại máy, quốc gia và những ngày bạn đã chơi. Chúng tôi trả lời trong REPLACE_WITH_RESPONSE_TIME. |
| **M6 The suspect did not understand me** | Suspects answer from lines written for the case. What you type is matched to them, and some questions have no match. The suggested questions are enough to solve every case. | Nghi phạm trả lời bằng những câu viết sẵn cho vụ án. Câu bạn gõ được so với các câu đó, và có câu không khớp. Chỉ cần câu hỏi gợi ý là đủ để giải mọi vụ. |
| **M7 Crash or lost progress** | I am sorry. Please send your device, system version, game version and what you did just before it happened. Please do not delete the game yet: your progress may still be on the device. | Rất xin lỗi bạn. Bạn hãy gửi loại máy, phiên bản hệ điều hành, phiên bản trò chơi và việc bạn làm ngay trước đó. Bạn khoan xóa trò chơi nhé: tiến trình có thể vẫn còn trên máy. |
| **M8 Is it made with AI?** | The game makes no live AI calls, and the suspects' lines are written in advance. AI tools helped us with code and text during development. | Trò chơi không gọi AI trực tiếp, và lời nghi phạm được viết sẵn. Trong lúc làm trò chơi, chúng tôi có dùng công cụ AI hỗ trợ viết mã và viết chữ. |
| **M9 Wrong solution or clue** | Please tell us the case, what you accused and which card seems wrong. We check it against the case file. | Bạn hãy cho biết vụ án, bạn đã buộc tội ai và thẻ nào có vẻ sai. Chúng tôi sẽ đối chiếu với hồ sơ vụ án. |

If asked about pictures (M8), do not guess: use the art register once it exists.

## 5. Creative hooks

Three hooks are in `docs/store/listing.md` section 10. Three post ideas to go with them, using only footage of the release build:

| Idea | What is shown | What it must not say |
|---|---|---|
| "Which clue is lying?" | Two c01 cards side by side for three seconds, then the board. No answer; ask viewers to comment | Who did it |
| "One card changes the story" | A suspect's line before and after a clue card | "Talk to suspects", "ask anything" |
| "Same scene, three culprits" | The same room opened three times | That there are endless cases |

Rules: no AI promise, no "handmade", no ranking words, no invented reviews or player numbers, no price, and "free" only for Chapter 1 and the Morning Edition. Mark paid posts as advertising. Measure a hook by store page visits in the consoles, not by likes.
