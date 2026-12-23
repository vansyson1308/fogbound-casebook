# Store listing - first release

Status: draft. Nothing here has been submitted. `python tools/check_listing.py` reads the marked fields and checks lengths, forbidden claims, counts and button names.
Order of work: fill the values in `disclosure.md` section 6, replace the screenshots, run the checker with `--strict`, then copy each field into the console.

**Two ways to launch, owner's choice**

- **Route A (all texts below):** submit when Pack 1 has its final art. The version and the product go to review together.
- **Route B:** launch free first. Remove the paragraph between `[PACK]` and `[/PACK]` from the full descriptions, use the "free only" review notes in section 7 and leave the product unsubmitted. The pack then arrives with a later version, and that first product still has to be submitted together with a version.

The markers `[PACK]` and `[/PACK]` are removed by hand before pasting. No price appears in any text; the store shows it.

## 1. Names

<!-- field: apple.name.en -->
```
Fogbound Casebook
```
<!-- field: apple.name.vi -->
```
Fogbound Casebook
```
<!-- field: apple.subtitle.en -->
```
Cozy Victorian murder mystery
```
<!-- field: apple.subtitle.vi -->
```
Phá án ở London mù sương
```
<!-- field: play.title.en -->
```
Fogbound Casebook: Mystery
```
<!-- field: play.title.vi -->
```
Fogbound Casebook: Phá án
```

## 2. Short texts

<!-- field: play.short.en -->
```
Search the scene, question suspects and prove who did it in foggy old London.
```
<!-- field: play.short.vi -->
```
Khám xét hiện trường, hỏi nghi phạm và chứng minh ai là thủ phạm ở London xưa.
```
<!-- field: apple.promo.en -->
```
Three complete cases and a small daily mystery, free to play. Every case can be solved with the clues and questions in the game.
```
<!-- field: apple.promo.vi -->
```
Ba vụ án trọn vẹn và một bí ẩn nhỏ mỗi ngày, chơi miễn phí. Vụ nào cũng giải được bằng manh mối và câu hỏi có sẵn trong trò chơi.
```

## 3. Keywords (Apple; 100 bytes, commas without spaces)

<!-- field: apple.keywords.en -->
```
detective,clue,whodunit,deduction,crime,suspect,logic,puzzle,story,london,sleuth,noir,case,evidence
```
<!-- field: apple.keywords.vi -->
```
trinh thám,suy luận,manh mối,thám tử,vụ án,câu đố,nghi phạm,bí ẩn
```

## 4. Full description (both stores)

<!-- field: description.en -->
```
London, in the age of gaslight. The fog is thick, someone is dead, and the police have a tidy answer that does not fit.

You are the detective. Search the scene, collect clue cards, question the suspects and find the two facts that cannot both be true. Then name who did it, why and how, and prove it.

HOW A CASE WORKS
- Examine the scene for clues.
- Choose questions, show a clue card and watch a story change.
- Join two cards on the board to expose a contradiction.
- Make your accusation and back it with evidence.

FREE TO PLAY
- Chapter 1: three complete cases, The Clockmaker's Last Hour, The Drowned Violinist and The Midnight Telegram.
- Each case has three versions with a different culprit, so you can open it again.
- The Morning Edition: a short mystery for each day, with a daily ranking.

[PACK]
THE LAMPLIGHTER (SOLD SEPARATELY)
Three connected cases follow a trail of crossed matches: The Lamplighter's Round, The Gasworks Ghost and The Last Light. It is one purchase inside the app, with no subscription.
[/PACK]

GOOD TO KNOW
- Suggested questions are enough to solve every case.
- You can also type a question. The game matches it to the topics written for that suspect.
- Text size, reduced motion and an easy-read font are in Settings.
- English and Vietnamese.
- No ads.

The stories deal with murder and mention poison, alcohol and tobacco.
```
<!-- field: description.vi -->
```
London, thời đèn khí. Sương mù dày đặc, một người đã chết, và cảnh sát có sẵn một lời giải gọn gàng nhưng không khớp.

Bạn là thám tử. Hãy khám xét hiện trường, thu thập thẻ manh mối, hỏi nghi phạm và tìm ra hai sự thật không thể cùng đúng. Sau đó chỉ ra ai là thủ phạm, vì sao, bằng cách nào, và chứng minh điều đó.

MỘT VỤ ÁN DIỄN RA THẾ NÀO
- Khám xét hiện trường để tìm manh mối.
- Chọn câu hỏi, đưa thẻ manh mối ra và xem lời khai thay đổi.
- Ghép hai thẻ trên bảng để vạch ra mâu thuẫn.
- Đưa ra lời buộc tội kèm chứng cứ.

CHƠI MIỄN PHÍ
- Chương 1: ba vụ án trọn vẹn, Giờ Cuối Của Người Thợ Đồng Hồ, Nghệ Sĩ Vĩ Cầm Chết Đuối và Bức Điện Tín Lúc Nửa Đêm.
- Mỗi vụ có ba phiên bản với thủ phạm khác nhau, nên bạn có thể mở lại.
- Báo Buổi Sáng: mỗi ngày một bí ẩn ngắn, kèm bảng xếp hạng trong ngày.

[PACK]
NGƯỜI THẮP ĐÈN (BÁN RIÊNG)
Ba vụ án nối tiếp theo dấu những que diêm bắt chéo: Vòng Đèn Của Người Thắp Đèn, Bóng Ma Nhà Máy Khí và Ngọn Đèn Cuối Cùng. Mua một lần ngay trong ứng dụng, không có thuê bao.
[/PACK]

NÊN BIẾT
- Chỉ cần câu hỏi gợi ý là đủ để giải mọi vụ án.
- Bạn cũng có thể gõ câu hỏi. Trò chơi so nó với các chủ đề viết sẵn cho nghi phạm đó.
- Cỡ chữ, giảm chuyển động và phông chữ dễ đọc nằm trong Cài đặt.
- Tiếng Anh và tiếng Việt.
- Không có quảng cáo.

Truyện kể về án mạng và có nhắc đến thuốc độc, rượu và thuốc lá.
```

## 5. In-app purchase

Product id `pack1_lamplighter`, non-consumable. Proposed US base price 3.99 USD, **not approved by the owner**.

<!-- field: iap.name.en -->
```
The Lamplighter
```
<!-- field: iap.name.vi -->
```
Người Thắp Đèn
```
<!-- field: iap.desc.en -->
```
Three connected cases. One-time purchase.
```
<!-- field: iap.desc.vi -->
```
Ba vụ án nối tiếp nhau. Chỉ mua một lần.
```
<!-- field: iap.review.en -->
```
Non-consumable. Unlocks three story cases that ship inside the app: The Lamplighter's Round, The Gasworks Ghost and The Last Light.
Path: on the title screen tap "Office", then "Shop". Tap the "Buy" button on The Lamplighter. Then go back to the title screen, tap "Cases" and scroll below Chapter 1.
"Restore purchases" is on the same shop screen.
```

## 6. Release notes

Apple does not offer "What's New" for a first version. Use this on Google Play now, and as a pattern later.

<!-- field: play.notes.en -->
```
First release: three complete cases in Chapter 1 and a daily Morning Edition. English and Vietnamese.
```
<!-- field: play.notes.vi -->
```
Bản phát hành đầu tiên: ba vụ án trọn vẹn trong Chương 1 và Báo Buổi Sáng mỗi ngày. Tiếng Anh và tiếng Việt.
```

## 7. Notes for the reviewer

Route A, shortest honest path. Every name in double quotes is a button or label in the game.

<!-- field: review.notes.en -->
```
No sign-in is needed. Contact: REPLACE_WITH_REVIEW_CONTACT. Build: REPLACE_WITH_BUILD.

WHAT IT IS
A single-player detective story. Three cases and a daily mystery are free. One non-consumable, pack1_lamplighter, unlocks three more cases that are already inside the app.

FIND AND BUY THE PACK
1. Title screen: tap "Office".
2. In "The Study" tap "Shop".
3. In "The Shop" find "The Lamplighter" and tap its "Buy" button. The store's payment sheet opens.
4. The app checks the purchase with our server, so please stay online. The shop then shows "Owned".
Other way in: title screen, "Cases", scroll below Chapter 1, tap a door marked "Locked" / "Available in the shop".

PLAY IT
Go back to the title screen, tap "Cases", scroll below Chapter 1 and open The Lamplighter's Round. Chapter 1 does not have to be finished first. Tap "Take the case" after the briefing. Inside a case use the tabs "Scene", "Suspects", "Casebook" and "Board", and "Accuse" to finish.

RESTORE
Delete and reinstall the app, or use a second device with the same sandbox account. Title screen, "Office", "Shop", "Restore purchases".

DELETE DATA
Title screen, "Settings", "Delete my data", "Delete everything". The app creates an anonymous player account automatically; this deletes it. A purchase can be restored afterwards.

NO LIVE AI
Suspects speak lines written in advance. A typed question is matched on the device to those lines. The words typed stay on the device. The app does not use the microphone.

CONTENT
The stories describe murder in text and mention poison, alcohol and tobacco. There is no gore, no gambling and no advertising. The Morning Edition shows a daily ranking with generated names.
```
<!-- field: review.notes.freeonly.en -->
```
No sign-in is needed. Contact: REPLACE_WITH_REVIEW_CONTACT. Build: REPLACE_WITH_BUILD.

A single-player detective story. Everything in this version is free; nothing is sold. From the title screen tap "Cases" and open the first case, or tap "Morning Edition" for the daily mystery. Inside a case use "Scene", "Suspects", "Casebook" and "Board", and "Accuse" to finish.

To delete the anonymous player account and its data: title screen, "Settings", "Delete my data", "Delete everything".

Suspects speak lines written in advance. A typed question is matched on the device to those lines, and the words typed stay on the device. The app does not use the microphone. The stories describe murder in text and mention poison, alcohol and tobacco. There is no gore, no gambling and no advertising.
```

Conditions that must be true before the notes are sent (they are promises to the reviewer):

- [ ] The pack is visible in the shop: `artPending` is off for c04-c06 and the product is ready in both consoles.
- [ ] The production Worker is deployed and accepts sandbox purchases (`ALLOW_SANDBOX=true`), because reviewers buy in the sandbox.
- [ ] Buy, restore and delete were each done once on the submitted build, on a real device.
- [ ] No screen shows AI, a microphone or a sign-in sheet, and the traffic check shows no AI request and no typed words (implemented in code, not yet observed on a device).
- [ ] Settings shows the privacy policy, help and player code, and both links open the live pages.
- [ ] The final art was checked: "no gore" is so far confirmed for the text only.
- [ ] On route B, the shop does not show an empty or broken page.

## 8. Screenshots: six, in this order

Take them from the **release build** with real cases, in both languages, at 1290x2796 for iPhone, the 13-inch iPad size, and phone size for Google Play. The files now in `docs/store/assets/screenshots/` are from 15 October 2026 and show an older interface: do not submit them. Do not show a pack case unless its caption says that it is sold separately, and do not show the solution of a case.

| # | Screen | What must be visible |
|---|---|---|
| 1 | Scene, c01 | The workshop with one clue being examined |
| 2 | Suspect, c01 | The suggested questions and one answer |
| 3 | Suspect, c01 | A clue card being shown |
| 4 | Board, c01 | Two cards joined, without naming the culprit |
| 5 | Accusation, c02 | Step 1 of 4, nobody selected |
| 6 | Morning Edition | Today's headline and the start button |

<!-- field: caption.1.en -->
```
Search the scene
```
<!-- field: caption.2.en -->
```
Question the suspects
```
<!-- field: caption.3.en -->
```
Show them the evidence
```
<!-- field: caption.4.en -->
```
Find the contradiction
```
<!-- field: caption.5.en -->
```
Name the culprit and prove it
```
<!-- field: caption.6.en -->
```
A short mystery every day
```
<!-- field: caption.1.vi -->
```
Khám xét hiện trường
```
<!-- field: caption.2.vi -->
```
Hỏi từng nghi phạm
```
<!-- field: caption.3.vi -->
```
Đưa chứng cứ ra
```
<!-- field: caption.4.vi -->
```
Tìm ra mâu thuẫn
```
<!-- field: caption.5.vi -->
```
Chỉ ra thủ phạm và chứng minh
```
<!-- field: caption.6.vi -->
```
Mỗi ngày một bí ẩn ngắn
```

## 9. Preview video: 20 seconds

Screen recording of the release build only, portrait, up to 30 frames per second (Apple accepts 15-30 seconds). No device frame, no price, no other store's name, no filmed people. Sound: the game's own audio, once its licence is proven.

| Time | Shot | Text on screen (EN / VI) |
|---|---|---|
| 0-3 s | c01 scene; one tap on the clock and a clue card slides in | Someone stopped the clock. / Có người đã làm đồng hồ dừng lại. |
| 3-7 s | A suspect; tap a suggested question; the answer appears | Ask. / Hỏi. |
| 7-10 s | Show a clue card; the answer changes | Show the evidence. / Đưa chứng cứ. |
| 10-14 s | Board: join two cards; the deduction appears | Find what doesn't fit. / Tìm điều không khớp. |
| 14-17 s | Accusation, step 1 of 4; the finger stops above the choice | Who did it? / Ai là thủ phạm? |
| 17-20 s | Morning Edition headline, then the title screen | Three cases free. / Ba vụ án miễn phí. |

Do not show the moment that reveals the culprit. The first shot is also the poster frame: choose one with a visible clue.

## 10. Three short social hooks

<!-- field: hook.1.en -->
```
The clock stopped at the wrong time. Two clues cannot both be true. Which one is lying?
```
<!-- field: hook.2.en -->
```
Three suspects. Each has a story. Show the right card and watch one of them change.
```
<!-- field: hook.3.en -->
```
Same crime scene, three versions, three culprits. Did you accuse the right one in yours?
```
<!-- field: hook.1.vi -->
```
Đồng hồ dừng sai giờ. Hai manh mối không thể cùng đúng. Cái nào đang nói dối?
```
<!-- field: hook.2.vi -->
```
Ba nghi phạm, ba câu chuyện. Đưa đúng tấm thẻ và xem một câu chuyện thay đổi.
```
<!-- field: hook.3.vi -->
```
Cùng một hiện trường, ba phiên bản, ba thủ phạm. Bạn đã buộc tội đúng người chưa?
```

## 11. Categories and storefronts

- Apple: Games, with Adventure and Puzzle as subcategories. Google Play: Adventure. Owner confirms.
- Languages: English and Vietnamese texts are ready. A Vietnamese text does not mean the Vietnam storefront is selected.
- Proposed storefronts: `docs/release/LAUNCH_KIT.md` section 2. Vietnam, the EEA and the UK are not selected.
