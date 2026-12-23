# Việc chỉ anh Sơn làm được

Cập nhật 23/12/2026. Mọi việc khác đã được làm hoặc đã có sẵn lệnh.

**Cách ghi bằng chứng:** điền vào `docs/release/release_manifest.json` (giá trị, liên kết hoặc tên tệp, ngày, người kiểm tra). Che email, mã giao dịch và số tiền trước khi chụp màn hình. Không gửi mật khẩu, tệp khóa hay mã xác nhận cho ai, kể cả trong khung chat.

**Làm song song được:** nhóm A, B và C không chờ nhau. Nhóm D cần A và B. Nhóm E cần D.

## A. Quyết định (không cần công cụ, làm được ngay)

| # | Việc | Đề xuất | Mở khóa |
|---|---|---|---|
| A1 | Ra mắt miễn phí trước, hay đợi đủ Gói 1 | **Miễn phí trước**: c01-c03 và Nhật báo Buổi sáng đã đủ nội dung, còn Gói 1 thiếu 105 bức tranh. Phiên bản này không có doanh thu | Toàn bộ lịch |
| A2 | Giá Gói 1 | 3,99 USD | Tạo sản phẩm ở D |
| A3 | Các nước mở bán | New Zealand và Úc, rồi Canada, rồi Mỹ. Chưa chọn Việt Nam (câu hỏi giấy phép trò chơi), EU và Anh | Biểu mẫu cửa hàng |
| A4 | Tên và địa chỉ đứng ra phát hành, email hỗ trợ, tên miền | Có thể sẽ hiện công khai, nên dùng địa chỉ anh chấp nhận công khai | Các chỗ `REPLACE_WITH_*` trong `docs/store` |
| A5 | Độ tuổi tối thiểu, thời gian giữ dữ liệu mua hàng | Trong mã hiện giữ đến khi hoàn tiền, cộng 400 ngày. Nên hỏi luật sư | Chính sách quyền riêng tư |
| A6 | Nguồn gốc và quyền dùng 175 bức tranh, và cách khai việc dùng AI | Ghi vào `ART_MANIFEST.md`; chọn cách A hoặc B trong `docs/store/disclosure.md` | Khai báo với cửa hàng |
| A7 | Gói mua hàng của Unity tự gửi mã thiết bị và chi tiết mua cho Unity, không chờ người chơi đồng ý | Hỏi hỗ trợ Unity cách tắt cho dự án này. Chính sách và khai báo đã ghi đúng điều đó | Trả lời phần quyền riêng tư |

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
| C3 | Hợp đồng bán hàng, thuế, ngân hàng | App Store Connect > Business; Play Console > Payments profile | Đăng ký mức phí 15% ở cả hai nơi | Trạng thái, che số tài khoản | Chờ duyệt |
| C4 | Đăng trang chính sách, trang xóa dữ liệu, trang hỗ trợ | Tên miền của anh | Nội dung trong `docs/store` sau khi có A4, A5 | Ba địa chỉ https | - |
| C5 | Máy chủ mua hàng | Cloudflare | Các bước ở `COMMERCE_SERVER.md`, mục "Deploy". Bản thử trước, bản chính sau. Đặt máy chủ chính trên tên miền riêng và thêm một luật giới hạn truy cập (mục "Flood protection") | Trang `/healthz` | - |
| C6 | Sao lưu `ENTITLEMENT_SECRET` | Trình quản lý mật khẩu | Không bao giờ đổi | Chỉ ghi "đã sao lưu" | Cùng lúc C5 |
| C7 | Unity Dashboard | cloud.unity.com | Khai các sự kiện trong `docs/TELEMETRY.md`; tắt lưu trữ của bảng xếp hạng ngày; đăng lịch Nhật báo (tệp hiện có hết ngày 29/1/2027) | Ảnh màn hình | - |

## D. Trên hai cửa hàng (sau A và B; bản có Gói 1 cần thêm C5)

| # | Việc | Ở đâu | Bằng chứng |
|---|---|---|---|
| D1 | Tạo ứng dụng, điền chữ từ `docs/store/listing.md` | App Store Connect > Apps; Play Console > Create app | Ảnh màn hình |
| D2 | Độ tuổi, quyền riêng tư, mã hóa | Trả lời theo `age-rating.md` và `disclosure.md` | Ngày gửi |
| D3 | Tạo sản phẩm `pack1_lamplighter`, loại mua một lần, không tiêu hao | In-App Purchases; Monetize > Products | Trạng thái sản phẩm |
| D4 | Tải bản Internal lên thử nội bộ và TestFlight | BUILD_KIT | Số bản dựng |
| D5 | Mua thử, khôi phục, hoàn tiền trên từng nền tảng | Bảy bước ở `COMMERCE_REPORT.md`, "The decisive test" | Sáu mục `sandbox_*` |
| D6 | Mời năm người chưa từng chơi, không gợi ý cho họ | `PLAYTEST_SCRIPT.md` | Phiếu ghi |

Nếu ra mắt miễn phí trước thì bỏ D3 và D5, và dùng phần ghi chú "free only" trong `listing.md`.

## E. Trước khi phát hành

| # | Việc | Ghi chú |
|---|---|---|
| E1 | Một người Việt đọc hết `content/strings/vi` | Máy chỉ kiểm được là đủ chữ, không biết câu có hay không |
| E2 | Tra tên "Fogbound Casebook" ở hai cửa hàng và sổ nhãn hiệu | - |
| E3 | Tranh Gói 1: 105 bức theo `docs/ART_BATCHES_B9-B13.md`, rồi chạy `tools/land_art.py` | Chỉ cần khi bán Gói 1 |
| E4 | Chụp lại ảnh cửa hàng từ bản cuối, cả iPad 13 inch | Ảnh cũ không còn đúng giao diện |
| E5 | Đồng ý bằng văn bản cho đúng số bản dựng rồi mới gửi duyệt | Mục `publish_approval` |
