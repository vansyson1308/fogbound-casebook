# Store texts for Pack 1 - not used in the first release

Status: draft, waiting. Nothing here goes into a store before every step in `docs/release/SELLING_PACK1.md` is done. `python tools/check_listing.py` checks these fields too. No price appears in any text; the store shows it.

## 1. Paragraph for the full description

Goes into both descriptions in `listing.md`, after the "FREE TO PLAY" list.

<!-- field: description.pack.en -->
```
THE LAMPLIGHTER (SOLD SEPARATELY)
Three connected cases follow a trail of crossed matches: The Lamplighter's Round, The Gasworks Ghost and The Last Light. It is one purchase inside the app, with no subscription.
```
<!-- field: description.pack.vi -->
```
NGƯỜI THẮP ĐÈN (BÁN RIÊNG)
Ba vụ án nối tiếp theo dấu những que diêm bắt chéo: Vòng Đèn Của Người Thắp Đèn, Bóng Ma Nhà Máy Khí và Ngọn Đèn Cuối Cùng. Mua một lần ngay trong ứng dụng, không có thuê bao.
```

## 2. Product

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

## 3. Notes for the reviewer

They replace `review.notes` in `listing.md`.

<!-- field: review.notes.selling.en -->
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

Conditions that must be true before the notes are sent:

- [ ] The pack is visible in the shop: `artPending` is off for c04-c06 and the product is ready in both consoles.
- [ ] The production Worker is deployed and accepts sandbox purchases (`ALLOW_SANDBOX=true`), because reviewers buy in the sandbox.
- [ ] Buy, restore and delete were each done once on the submitted build, on a real device.
- [ ] A screenshot of a pack case has a caption that says it is sold separately.
