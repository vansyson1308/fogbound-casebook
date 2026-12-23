# Selling Pack 1: how to switch it on

The first release is free (owner's decision, 23 December 2026). It contains no store at all: not a hidden shop, but no purchase code from Unity, no paid cases and no server address. This file is the way back. Do it in one branch, then run every check again.

**Why the package is out and not only unused:** Unity IAP 5.4.4 registers itself with Unity's services and sends device and player ids at every online sign-in, even when nothing is on sale and no shop is opened (`IapCoreInitializeCallback.cs`, `SessionEventEmitter.cs`; `DATA_MAP.md` D13). A free game has no reason to send that.

**The switch is one line:** `"com.unity.purchasing": "5.4.4"` in `UnityProject/Packages/manifest.json`. The game, the build scripts, `release_check.py` and `check_listing.py` all follow it.

| | Without the line (now) | With the line |
|---|---|---|
| Shop button, locked doors, pack offer | absent | shown when the store answers |
| c04-c06 in an Internal or Release build | left out | inside the app |
| `FOGBOUND_COMMERCE_URL` | must be empty | required |
| Sale evidence in `release_manifest.json` | not asked | required |
| Store texts | must not mention a purchase | must contain the pack |

A Dev build and the Editor keep the scripted store and the packs, so the paid path stays testable.

## Before the switch

1. Pack 1 has its final art and `artPending` is gone from c04-c06 because the art is in, not to open the shop (`ART_MANIFEST.md`).
2. The owner has approved the price and the countries, and signed the payment agreements in both consoles.
3. The production Worker is deployed (`COMMERCE_SERVER.md`) and `/healthz` is good.
4. Ask Unity how to switch off the automatic reports (D13), or accept them and say so in the policy.

## Steps

1. Add the line to `manifest.json`, open the project in Unity once, commit `packages-lock.json`. Run **Fogbound > Content > Build Pack Groups**.
2. Put the texts below back, in both languages. Players who said yes to statistics before keep that answer; the question already names shop visits.
3. Listing: add `description.pack` from `docs/store/listing-pack1.md` to both descriptions, replace the reviewer notes, create the product, answer "yes" to in-app purchases in both consoles and in the rating questionnaire.
4. `docs/store/disclosure.md`: Purchase History becomes "yes", Device ID and technical data become "not optional" (D9, D10, D13).
5. `python tools/release_check.py offline` and `python tools/check_listing.py`: both now ask for what a sale needs.
6. Build with `FOGBOUND_COMMERCE_URL`, then do the seven steps of "The decisive test" in `COMMERCE_REPORT.md` on each platform.
7. The first product goes to review **together with this app version** (Apple; matrix A10).

## Privacy policy, English

Section 2 (add):

- If you buy a case pack, Apple or Google takes the payment. We check the purchase, but never see your card.

Also end the sentence about play statistics with: "Unity's purchase component sends Unity some technical data either way; it is listed below." Take out "nothing is sold in it".

Section 3 (add rows; the save-file row gets "Which packs you own is kept on your device only", the statistics row gets "visits to the shop and purchases"; the IP address row names Unity, Cloudflare, Apple and Google, and "We do not write it to our own logs. To limit abuse our server uses a scrambled form that changes every day"):

| **Technical data sent by Unity's purchase component**, when the game goes online and when you buy: installation and player ids, device model, language, system version, app version, and for a purchase the product, price, transaction number and the store's proof of purchase <!-- D13 --> | Unity uses it to run and measure its purchase service. **It is sent whatever you answer about play statistics** | Unity | REPLACE_WITH_ANALYTICS_RETENTION |
| **Purchase check**: the product and the store's proof of purchase (transaction or order number, time, purchase token and the store's signature) | To confirm a purchase, restore it, handle refunds and prevent fraud | Our server, run on Cloudflare, which asks Apple or Google | We keep a purchase record: a scrambled code, the product, its status, dates, and the store's reference in encrypted form so that we can ask the store again. No name, account or price, and not the receipt. Kept while the purchase is valid, and 400 days after a refund <!-- S6 --> |

Section 5 (add):

- We keep the purchase record described above, so that you can restore what you bought and so that refunds work. Apple and Google keep their own purchase records.

Section 6 names Unity, Cloudflare, Apple and Google. Ledger contents and periods come from `proxy/src/commerce/ledger.ts`: change both together.

## Privacy policy, Vietnamese

Mục 2 (thêm):

- Khi bạn mua gói vụ án, Apple hoặc Google thu tiền. Chúng tôi chỉ kiểm tra giao dịch và không bao giờ thấy thẻ của bạn.

Câu về thống kê thêm: "Dù bạn chọn thế nào, thành phần mua hàng của Unity vẫn gửi cho Unity một số dữ liệu kỹ thuật, có ghi bên dưới." Bỏ "không bán món gì".

Mục 3 (thêm dòng; dòng tệp lưu thêm "Các gói bạn sở hữu chỉ lưu trên máy", dòng thống kê thêm "lượt vào cửa hàng và giao dịch mua"; dòng địa chỉ IP ghi Unity, Cloudflare, Apple, Google và "Chúng tôi không ghi vào nhật ký của mình. Để chống lạm dụng, máy chủ dùng một dạng xáo trộn được đổi mỗi ngày"):

| **Dữ liệu kỹ thuật do thành phần mua hàng của Unity gửi**, khi trò chơi có mạng và khi bạn mua: mã cài đặt và mã người chơi, loại máy, ngôn ngữ, phiên bản hệ thống, phiên bản trò chơi; khi mua còn có sản phẩm, giá, mã giao dịch và bằng chứng mua hàng của cửa hàng <!-- D13 --> | Unity dùng để vận hành và đo lường dịch vụ mua hàng. **Dữ liệu này được gửi dù bạn trả lời thế nào về thống kê chơi** | Unity | REPLACE_WITH_ANALYTICS_RETENTION |
| **Kiểm tra giao dịch**: sản phẩm và bằng chứng mua hàng của cửa hàng (mã giao dịch hoặc mã đơn hàng, thời điểm, mã mua hàng và chữ ký của cửa hàng) | Xác nhận, khôi phục, hoàn tiền và chống gian lận | Máy chủ của chúng tôi, chạy trên Cloudflare, và máy chủ này hỏi lại Apple hoặc Google | Chúng tôi giữ một bản ghi mua hàng: một mã đã xáo trộn, sản phẩm, trạng thái, ngày tháng, và mã giao dịch của cửa hàng ở dạng mã hóa để có thể hỏi lại cửa hàng. Không có tên, tài khoản hay giá tiền, và không giữ biên nhận. Lưu trong thời gian giao dịch còn hiệu lực, và 400 ngày sau khi hoàn tiền <!-- S6 --> |

Mục 5 (thêm):

- Chúng tôi giữ bản ghi mua hàng nêu ở trên để bạn khôi phục được món đã mua và để việc hoàn tiền hoạt động. Apple và Google giữ hồ sơ mua hàng riêng của họ.

Mục 6 ghi Unity, Cloudflare, Apple và Google.

## Deletion page

| Purchase record: scrambled code, product, status, dates, encrypted store reference | So purchases can be restored and refunds work | Kept while the purchase is valid, and 400 days after a refund. Write to us with questions |
| Purchase history at Apple or Google | Kept by the store | Ask the store |

What you bought stays yours: open **The Shop** and tap **Restore purchases**, signed in with the same store account.

| Bản ghi mua hàng: mã đã xáo trộn, sản phẩm, trạng thái, ngày tháng, mã giao dịch của cửa hàng đã mã hóa | Để khôi phục giao dịch và hoàn tiền | Lưu khi giao dịch còn hiệu lực, và 400 ngày sau khi hoàn tiền. Có thắc mắc thì viết cho chúng tôi |
| Lịch sử mua hàng tại Apple hoặc Google | Cửa hàng lưu giữ | Yêu cầu cửa hàng |

Món đã mua vẫn là của bạn: mở **Cửa hàng** và chạm **Khôi phục giao dịch**, đăng nhập đúng tài khoản cửa hàng đã mua.

## Game text `ui.settings.deleteAsk`

Add at the end: "Anything you bought can be restored in the shop." / "Các món đã mua có thể khôi phục trong cửa hàng."

## Support page

**What is sold?**
One case pack, The Lamplighter: three connected cases. You pay once. There is no subscription, and nothing in Chapter 1 needs a purchase.

**I bought the pack but it is locked.**
1. Check that you are online and signed in with the store account you used to pay.
2. Open **Office**, then **Shop**, and tap **Restore purchases**.
3. If the shop says the payment is being confirmed, the store has not finished yet. The pack appears after it does. Do not buy again.
4. Still locked? Write to us with the date of purchase and the order number from the store's email.

**Can I use my purchase on another phone?**
Yes, with the same store account: install the game and tap **Restore purchases**. A purchase made with Apple cannot be moved to Google, or the other way round.

**Refunds**
Apple and Google handle payments and refunds. For Apple use https://reportaproblem.apple.com. For Google use your order history in Google Play. After a refund the pack is locked again; your other progress stays.

**Phần nào phải mua?**
Một gói vụ án, Người Thắp Đèn: ba vụ án nối tiếp nhau. Trả tiền một lần. Không có thuê bao, và Chương 1 không đòi mua gì.

**Tôi đã mua nhưng gói vẫn khóa.**
1. Kiểm tra máy có mạng và đang đăng nhập tài khoản cửa hàng đã dùng để trả tiền.
2. Mở **Văn phòng**, rồi **Cửa hàng**, và chạm **Khôi phục giao dịch**.
3. Nếu cửa hàng báo thanh toán đang được xác nhận thì giao dịch chưa xong. Gói sẽ hiện ra sau đó. Đừng mua lại.
4. Vẫn khóa? Hãy viết cho chúng tôi, ghi ngày mua và mã đơn hàng trong email của cửa hàng.

**Tôi dùng món đã mua trên máy khác được không?**
Được, nếu cùng tài khoản cửa hàng: cài trò chơi và chạm **Khôi phục giao dịch**. Món mua qua Apple không chuyển sang Google được, và ngược lại.

**Hoàn tiền**
Apple và Google xử lý thanh toán và hoàn tiền. Với Apple, dùng https://reportaproblem.apple.com. Với Google, xem lịch sử đơn hàng trong Google Play. Sau khi hoàn tiền, gói sẽ khóa lại; tiến trình khác của bạn vẫn còn.
