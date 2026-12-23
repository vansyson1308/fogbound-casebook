# Consent and permission copy - first release

These strings were a **proposal** to the engineering team. The behaviour in sections 1-3 is implemented in code, not yet observed on a device; the wording that ships is the one in `content/strings/<lang>/ui.json`, which is owned by others. Compare the two before submission.

## 1. Statistics: ask before the first event (new)

Show once, after the language is known and before any event is sent. No answer means no.

What Google asks of such a question (https://support.google.com/googleplay/android-developer/answer/10144311, read 2026-12-23), as a checklist for the screen:

- [ ] It appears in normal use, not only in Settings, and not only in the privacy policy.
- [ ] It says which data is sent, to whom and why, and is not mixed with other terms.
- [ ] A clear tap is needed for yes. Leaving, going back or closing is a no, and the question does not disappear by itself.
- [ ] Nothing is collected before the yes.
- [ ] House rule: both buttons have the same size and weight.

| Key (proposed) | English | Tiếng Việt |
|---|---|---|
| `ui.stats.title` | May we count footprints? | Cho phép chúng tôi đếm dấu chân nhé? |
| `ui.stats.body` | With your permission, the game sends play statistics to Unity: cases opened, clues found, scores, time played, shop visits, language and device type. They carry a random player id, never your name. We use them to find where players get stuck. The game works the same either way. You can change this in Settings. | Nếu ngài đồng ý, trò chơi gửi thống kê chơi tới Unity: vụ án đã mở, manh mối đã tìm, điểm, thời gian chơi, lượt vào cửa hàng, ngôn ngữ và loại máy. Thống kê đi kèm một mã người chơi ngẫu nhiên, không bao giờ có tên ngài. Chúng tôi dùng chúng để biết người chơi bị kẹt ở đâu. Chọn thế nào thì trò chơi vẫn như nhau. Ngài có thể đổi lại trong Cài đặt. |
| `ui.stats.yes` | Share statistics | Chia sẻ thống kê |
| `ui.stats.no` | Don't share | Không chia sẻ |
| `ui.stats.policy` | Privacy policy | Chính sách quyền riêng tư |

## 2. Settings texts that no longer match (replace)

| Key | Today | Proposed English | Đề xuất tiếng Việt |
|---|---|---|---|
| `ui.settings.analytics` | Share anonymous play statistics | Share play statistics | Chia sẻ thống kê chơi |
| `ui.settings.privacy` | Mentions our server and Deepgram | Your own questions are matched on this device and stay on it. They are not sent to us, to an AI company or to the cloud copy. | Câu hỏi của ngài được so khớp và lưu ngay trên máy này. Chúng không được gửi tới chúng tôi, tới công ty AI hay vào bản sao đám mây. |
| `ui.settings.deleteAsk` | Mentions "your questions kept on our server" | Delete your progress, its cloud copy and your player account? This cannot be undone. Anything you bought can be restored in the shop. | Xóa tiến trình, bản sao trên đám mây và tài khoản người chơi của ngài? Không thể hoàn tác. Các món đã mua có thể khôi phục trong cửa hàng. |
| `ui.settings.aiReplies` | Own questions (AI) | **Row absent**: no AI address in the build profile | **Không có dòng này**: hồ sơ bản dựng không có địa chỉ AI |
| `ui.consent.*` | AI consent sheet | **Not reachable** in this release | **Không hiện** trong bản này |
| `ui.settings.policy` (new) | - | Privacy policy | Chính sách quyền riêng tư |
| `ui.settings.playerCode` (new) | - | Player code: {0} | Mã người chơi: {0} |
| `ui.settings.deletePending` (new) | - | Deleted here. These parts are still waiting and will be deleted the next time you open the game online: {0}. Please keep the game until then. | Đã xóa trên máy này. Các phần sau còn chờ và sẽ được xóa khi ngài mở trò chơi có mạng lần tới: {0}. Xin giữ trò chơi cho đến lúc đó. |
| `ui.settings.deleteBoard` (new) | - | Daily board entries leave the board at the daily reset. To have one removed, write to us with your player code: {0} | Các dòng trên bảng xếp hạng ngày sẽ rời bảng khi bảng được làm mới. Muốn xóa một dòng, hãy viết cho chúng tôi kèm mã người chơi: {0} |
| `ui.settings.deleteDone` (new) | - | Your data has been deleted. | Dữ liệu của ngài đã được xóa. |

`ui.settings.privacy` is true only while D3 and D4 in the data map hold. Show `deleteBoard` in the deletion dialog: the player code disappears with the account.

## 3. Microphone and speech recognition

Not in the first release: no microphone button, no `RECORD_AUDIO`, no iOS usage texts, so there is nothing to ask. Usage texts come back only together with the feature, a new policy version and new store forms.

## 4. Reminders

The present copy (`ui.me.notifyAsk`, "Yes, please", "No, thank you") is optional, asked after the first daily case and shown before the system prompt. No change.

## 5. When live AI returns

The old AI consent sheet cannot simply be switched back on. It needs a new version of the policy and of both store forms, a new review by Apple (guidelines 2.5.19 and 5.1.2(i)) and a new age-rating check. Explicit permission is needed before the first question is sent.
