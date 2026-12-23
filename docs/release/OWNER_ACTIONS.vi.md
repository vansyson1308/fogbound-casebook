# Việc chỉ anh Sơn làm được

Cập nhật 23/12/2026. Mọi việc khác đã được làm hoặc đã có sẵn lệnh.

**Đã quyết định (23/12/2026): ra mắt miễn phí trước.** Bản này không bán gì, không cần máy chủ, không cần hợp đồng thanh toán. Những việc chỉ dành cho lúc bán Gói 1 nằm ở mục F, chưa cần làm.

**Cách ghi bằng chứng:** điền vào `docs/release/release_manifest.json` (giá trị, liên kết hoặc tên tệp, ngày, người kiểm tra). Che email, mã giao dịch và số tiền trước khi chụp màn hình. Không gửi mật khẩu, tệp khóa hay mã xác nhận cho ai, kể cả trong khung chat.

**Làm song song được:** nhóm A, B và C không chờ nhau. Nhóm D cần A và B. Nhóm E cần D.

## A. Quyết định (không cần công cụ, làm được ngay)

| # | Việc | Đề xuất | Mở khóa |
|---|---|---|---|
| A1 | Các nước phát hành | New Zealand và Úc, rồi Canada, rồi Mỹ. Chưa chọn Việt Nam (câu hỏi giấy phép trò chơi), EU và Anh | Biểu mẫu cửa hàng |
| A2 | Tên và địa chỉ đứng ra phát hành, email hỗ trợ, tên miền | Có thể sẽ hiện công khai, nên dùng địa chỉ anh chấp nhận công khai | Các chỗ `REPLACE_WITH_*` trong `docs/store` |
| A3 | Độ tuổi tối thiểu, thời gian giữ email hỗ trợ | Nên hỏi luật sư | Chính sách quyền riêng tư |
| A4 | Nguồn gốc và quyền dùng 175 bức tranh, và cách khai việc dùng AI | Ghi vào `ART_MANIFEST.md`; chọn cách A hoặc B trong `docs/store/disclosure.md` | Khai báo với cửa hàng |

## B. Trên máy tính của anh (Unity 6000.3.25f1)

| # | Việc | Bằng chứng | Mở khóa |
|---|---|---|---|
| B1 | Mở dự án bằng Unity ở nhánh này, đợi biên dịch, chạy **Fogbound > Localization > Setup + Import Tables**, rồi **Fogbound > Content > Build Pack Groups**. Commit các tệp Unity vừa tạo (kể cả `.meta`) | Bảng Console không có lỗi | Mọi bước dưới |
| B2 | Chạy EditMode và PlayMode (lệnh ở dưới, đóng Unity trước) | Hai tệp trong `Results` | Biết màn hình mới có chạy đúng không |
| B3 | Gán biểu tượng: **Edit > Project Settings > Player > Icon** | Ảnh màn hình | Bản dựng |
| B4 | Tạo khóa tải lên Android, để **ngoài** thư mục dự án, sao lưu hai nơi | Chỉ ghi dấu vân tay SHA-256 | Bản Internal |
| B5 | Dựng bản Dev, cài lên một điện thoại Android, chơi hết vụ đầu bằng tiếng Việt và tiếng Anh | Số bản dựng, tên máy | Bản Internal |
| B6 | Dựng iOS: cần một máy Mac có Xcode 26 | Số bản dựng | TestFlight |

```powershell
$U = "C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe"
```

```powershell
& $U -batchmode -nographics -projectPath UnityProject -runTests -testPlatform EditMode -testResults Results\edit.xml -logFile Logs\edit.log
```

```powershell
& $U -batchmode -nographics -projectPath UnityProject -runTests -testPlatform PlayMode -testResults Results\play.xml -logFile Logs\play.log
```

Lệnh dựng từng bản nằm trong `BUILD_KIT.md`.

## C. Tài khoản và máy chủ (có thời gian chờ, nên bắt đầu sớm)

| # | Việc | Ở đâu | Chọn gì | Bằng chứng | Gấp |
|---|---|---|---|---|---|
| C0 | GitHub không chạy kiểm tra tự động: tài khoản có khoản thanh toán lỗi hoặc hết hạn mức | github.com > Settings > Billing and licensing | Sửa thẻ hoặc nâng hạn mức, rồi bấm "Re-run all jobs" | Dấu xanh trên pull request | - |
| C1 | Tài khoản Apple Developer | developer.apple.com > Account | 99 USD mỗi năm | Trạng thái "Active" | Chờ duyệt |
| C2 | Tài khoản Google Play | play.google.com/console | Kiểm tra loại tài khoản: tài khoản cá nhân mở sau 13/11/2023 phải có 12 người thử trong 14 ngày | Trang chủ Console | **Hai tuần** |
| C3 | Đăng trang chính sách, trang xóa dữ liệu, trang hỗ trợ | Tên miền của anh | Nội dung trong `docs/store` sau khi có A2, A3 | Ba địa chỉ https | - |
| C4 | Unity Dashboard | cloud.unity.com | Khai các sự kiện trong `docs/TELEMETRY.md`; tắt lưu trữ của bảng xếp hạng ngày; đăng lịch Nhật báo (tệp hiện có hết ngày 29/1/2027) | Ảnh màn hình | - |

## D. Trên hai cửa hàng (sau A và B)

| # | Việc | Ở đâu | Bằng chứng |
|---|---|---|---|
| D1 | Tạo ứng dụng, điền chữ từ `docs/store/listing.md` | App Store Connect > Apps; Play Console > Create app | Ảnh màn hình |
| D2 | Độ tuổi, quyền riêng tư, mã hóa. Mục "In-app purchases" trả lời **không** | Trả lời theo `age-rating.md` và `disclosure.md` | Ngày gửi |
| D3 | Tải bản Internal lên thử nội bộ và TestFlight | BUILD_KIT | Số bản dựng |
| D4 | Mời năm người chưa từng chơi, không gợi ý cho họ | `PLAYTEST_SCRIPT.md` | Phiếu ghi |

## E. Trước khi phát hành

| # | Việc | Ghi chú |
|---|---|---|
| E1 | Một người Việt đọc hết `content/strings/vi` | Máy chỉ kiểm được là đủ chữ, không biết câu có hay không |
| E2 | Tra tên "Fogbound Casebook" ở hai cửa hàng và sổ nhãn hiệu | - |
| E3 | Chụp lại ảnh cửa hàng từ bản cuối, cả iPad 13 inch | Ảnh cũ không còn đúng giao diện |
| E4 | Đồng ý bằng văn bản cho đúng số bản dựng rồi mới gửi duyệt | Mục `publish_approval` |

## F. Để dành cho lúc bán Gói 1 (chưa cần làm)

Các bước bật lại nằm trong `SELLING_PACK1.md`. Nên xem số liệu bản miễn phí trước: có bao nhiêu người chơi hết Chương 1.

| # | Việc | Ghi chú |
|---|---|---|
| F1 | Tranh Gói 1: 105 bức theo `docs/ART_BATCHES_B9-B13.md`, rồi chạy `tools/land_art.py` | Việc lâu nhất |
| F2 | Duyệt giá, đề xuất 3,99 USD | - |
| F3 | Hợp đồng bán hàng, thuế, ngân hàng ở hai cửa hàng, đăng ký mức phí 15% | Phải chờ duyệt |
| F4 | Máy chủ mua hàng trên Cloudflare, sao lưu `ENTITLEMENT_SECRET` | `COMMERCE_SERVER.md`, mục "Deploy" |
| F5 | Hỏi Unity cách tắt việc gói mua hàng tự gửi mã thiết bị | `DATA_MAP.md`, dòng D13 |
| F6 | Tạo sản phẩm `pack1_lamplighter`, loại mua một lần, không tiêu hao | In-App Purchases; Monetize > Products |
| F7 | Mua thử, khôi phục, hoàn tiền trên từng nền tảng | `COMMERCE_REPORT.md`, "The decisive test" |
