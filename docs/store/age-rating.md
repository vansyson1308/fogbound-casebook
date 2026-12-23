# Age rating answers - first release

Basis: a word scan of all English strings plus reading of the case files on 2026-12-23. Scope: c01-c06 and minis m01-m20. The Christmas case is not in this release. **The pictures were not inspected here** (they are Git LFS pointers in this checkout): the owner must look for blood, bodies, weapons, bottles and smoking in the final art before answering.

## 1. What is in the content

Numbers are strings that contain a matching word, out of all strings in that file. They overcount harmless uses and are evidence of frequency, not a rating.

| Theme | Where | Strongest example |
|---|---|---|
| Murder and death | All six cases; told in text, never shown as an act | Bruises shaped like fingers on a drowned man (c02 variant B); "strangled with a violin string" as a wrong answer |
| Poison and medicine used to kill | Laudanum in c01 (11 of 223 strings with drug or poison words), chloral in c02 (11 of 256), foxglove in port in c03 (49 of 259), prussic acid in c06 (18 of 296) | A victim is poisoned through a drink. No instructions, no recreational use |
| Alcohol | c03: 39 of 259; m08 "port": 22 of 121; m05: 8 of 117; a few elsewhere | Port and brandy as evidence. Nobody is rewarded for drinking |
| Tobacco | c03: 10; m06: 9; c01: 7; m08: 5; a few elsewhere (the hits in m12 are candle smoke, not tobacco) | Cigars, snuff and pipes as clues |
| Fear | c05: 32 of 254 (a supposed ghost); m10: 22 of 138 | Eerie rumour with a natural explanation |
| Gambling | m08, m13, m06: wagers and card cheating in the story | No betting by the player |
| Language | "poor devil"; "Am I to hang" | No profanity found |
| Sex, nudity | None. An affair can be named as a motive in c02 | - |
| Weapons | A "music knife" (m04); a gun carriage in a name | Never used on screen, as far as the text shows |
| Contests | A new daily ranking every day | Skill score only, no prize |

## 2. Apple questionnaire (scale 4+, 9+, 13+, 16+, 18+)

| Question | Draft answer | Effect by Apple's table |
|---|---|---|
| Realistic violence | Infrequent: murders are described, not depicted | 13+ |
| Cartoon or fantasy violence | None | - |
| Horror or fear themes | Infrequent (Frequent also gives 13+) | 9+ |
| **Alcohol, tobacco, or drug use or references** | **Owner decision, see below** | Infrequent 13+; **Frequent 18+** |
| Contests | Frequent (one per day) | 13+ |
| **Mature or suggestive themes** (Apple's examples include "real-world crimes") | **Owner decision.** Draft: Infrequent, because the crimes are invented | Infrequent 9+; **Frequent 16+** |
| Medical or treatment information | None | - |
| Guns or other weapons (Apple counts references and objects that can cause harm) | Infrequent; check the art | 9+ |
| Profanity or crude humour, sexual content, nudity | None | - |
| Simulated gambling, gambling, loot boxes | None | - |
| Unrestricted web access, messaging, social media, user-generated content, advertising | None | - |
| Shared Location; Dating and Relationships (asked since 16 Nov 2026) | No; No | - |
| Parental controls, age assurance | None | - |

**Expected result: 13+. It becomes 16+ if mature themes are answered "Frequent", and 18+ if alcohol, tobacco and drugs are answered "Frequent".**

The honest difficulty: Apple counts *references*, not only use, and gives no number for "frequent". In c03, one of the three free cases, port, cigars and poison are the centre of the story, and m08 turns on a glass of port. In most other files such words are rare or absent. Two defensible routes:

- **Infrequent**, with these facts written in the review notes, accepting that Apple may correct it.
- **Reduce the references** in c03 and m08 before release. That is content work and needs the validator and the string check.

Do not answer "None", and do not choose "Infrequent" only because 18+ would sell less. A later change of rating counts as a significant change under the Texas rules Apple describes (matrix row A19), so settle it before launch.

## 3. Google Play (IARC questionnaire)

The question wording could not be opened here. Prepared facts:

| Topic | Answer |
|---|---|
| Category | Game |
| Violence | Yes: references to murder, no depiction, no blood in the text, nothing the player does is violent |
| Fear | Mild |
| Sexual content | No |
| Drugs, alcohol, tobacco | Yes: references, including drugs misused as poison |
| Gambling | No simulated gambling; story references to wagers |
| Language | Mild at most |
| Users interact or share content with each other | No chat. Generated names and scores are visible on a daily board |
| Shares location | No |
| Digital purchases | No (yes from the version that sells Pack 1) |

Copy the certificate and the regional ratings here when they are issued: `not issued yet`.

## 4. Vietnam and other countries

Apple applies regional rules for Vietnam, Australia, Brazil and Korea on top of the global rating. Vietnam also requires a licence and is not selected (matrix rows A17, G16).

## 5. Tóm tắt tiếng Việt

- Nội dung: án mạng kể bằng chữ, không có cảnh máu me; thuốc độc, rượu port, xì gà và thuốc hít là tang vật; không khí ma mị ở vụ 5; không chửi thề, không tình dục, không cờ bạc cho người chơi; có bảng xếp hạng mỗi ngày.
- Mức dự kiến của Apple là **13+**. Nếu trả lời "thường xuyên" cho chủ đề người lớn (gồm tội phạm) thì là **16+**; cho rượu, thuốc lá và chất gây nghiện thì là **18+**.
- Chủ sở hữu cần quyết định: trả lời "không thường xuyên" kèm giải thích trong ghi chú duyệt, hoặc giảm các chi tiết này trong vụ 3 và số báo m08 trước khi phát hành.
- Phải xem lại toàn bộ tranh trước khi trả lời, vì tài liệu này chỉ kiểm tra phần chữ.
