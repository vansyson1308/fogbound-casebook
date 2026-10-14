# Hướng dẫn set up — Fogbound Casebook (Unity + GitHub + Claude Code + MCP)

Làm theo thứ tự. Mỗi bước có lệnh để copy. Toàn bộ chạy trên Windows (PowerShell), trừ ghi chú riêng.

---

## 0. Cài đặt một lần

| Thứ | Cách | Kiểm tra |
|---|---|---|
| Git + Git LFS | https://git-scm.com → cài, rồi `git lfs install` | `git --version`, `git lfs version` |
| GitHub CLI | `winget install GitHub.cli` → `gh auth login` (chọn GitHub.com → HTTPS → browser) | `gh auth status` |
| Python 3.12 | https://python.org (tick "Add to PATH") → `python -m pip install pillow jsonschema` | `python --version` |
| Node 20+ | https://nodejs.org (cho proxy Cloudflare) | `node --version` |
| .NET 8 SDK | https://dotnet.microsoft.com (cho `dotnet test` core ngoài Unity) | `dotnet --version` |
| uv (cho MCP for Unity) | `powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 \| iex"` | `uv --version` |
| Unity Hub | https://unity.com/download → đăng nhập → **Installs → Install Editor → Official releases → LTS → 6000.3.x (6.3 LTS)**. Tick modules: **Android Build Support (+ OpenJDK, SDK & NDK Tools)**, **iOS Build Support**, **Windows Build Support (IL2CPP)** | Hub hiện 6000.3.25f1 (hoặc patch 6000.3.x mới hơn) |
| Claude Code | Anh đã có. Repo này có `.mcp.json` + `.claude/commands/` sẵn | `claude --version` |

> Không dùng Unity 6.0 (hết hạn 16/10/2026) hay 6.6 (hỗ trợ ngắn). Chọn **6.3 LTS**.

---

## 1. Tạo repo GitHub từ folder harness

Folder harness đang nằm ở `C:\Users\MSI\Documents\my exercise\fogbound-unity`. Nên **chuyển ra ngoài** cho sạch (đường dẫn không dấu cách — MCP Unity thích vậy):

```powershell
Move-Item "C:\Users\MSI\Documents\my exercise\fogbound-unity" "C:\Dev\fogbound-unity"
Move-Item "C:\Users\MSI\Documents\my exercise\assets" "C:\Dev\fogbound-unity\art_source\assets"   # WebP gốc đi cùng repo (gitignore, không push)
cd C:\Dev\fogbound-unity
git init -b main
git lfs install
git add .
git commit -m "chore: harness — design bible v2, research, case 1 data, validator, proxy, prompts"
gh repo create fogbound-casebook --private --source=. --remote=origin --push
```

Kiểm tra trên GitHub: tab **Actions** phải chạy workflow `content` và xanh (validator + schema).

> Nếu giữ nguyên trong `my exercise`: chỉ cần `cd` vào `fogbound-unity` rồi chạy từ `git init` trở đi; `convert_assets.py` mặc định tìm `..\assets` nên vẫn chạy được.

---

## 2. Tạo Unity project

1. Unity Hub → **New project** → Editor **6000.3.x** → template **2D (URP)** (bắt buộc URP 2D).
2. Project name: `UnityProject` · Location: `C:\Dev\fogbound-unity` → sẽ thành `C:\Dev\fogbound-unity\UnityProject`.
3. **Tick "Connect to Unity Cloud"** (cần cho Unity MCP chính chủ + UGS). Create.
4. Khi Editor mở: **Edit → Project Settings → Editor**: Asset Serialization = **Force Text**, Version Control = **Visible Meta Files**. (Claude sẽ chỉnh phần còn lại ở M0.)
5. Đóng Editor, rồi:
```powershell
cd C:\Dev\fogbound-unity
python tools\convert_assets.py --src art_source\assets --skip-sm    # WebP → PNG vào UnityProject\Assets\_Fogbound\Art
python tools\sync_content.py                                        # case JSON → StreamingAssets
git add . ; git commit -m "chore: unity project + art + content" ; git push
```
(PNG đi qua Git LFS theo `.gitattributes` — lần push đầu hơi lâu, ~150 MB.)

---

## 3. Bật MCP

### 3a. Unity MCP chính chủ (free)
1. Mở `UnityProject` trong Editor → **Window → Package Manager → Unity Registry** → cài **AI Assistant** (`com.unity.ai.assistant`) nếu chưa có.
2. **Edit → Project Settings → AI → Unity MCP** → bật **Running** → mục **Integrations** → **Claude Code → Configure** (nó tự ghi config) — hoặc dùng `.mcp.json` sẵn trong repo (đường dẫn `C:\Users\MSI\.unity\relay\relay_win.exe`; nếu file nằm chỗ khác thì sửa).
3. Lần đầu Claude kết nối: vào lại màn hình này → **Pending Connections → Accept**.

### 3b. MCP for Unity (CoplayDev — có run_tests, prefab, UI, batch)
1. **Package Manager → + → Add package from git URL**:
   `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main`
2. **Window → MCP for Unity** → **Start Server** (HTTP, port 8080) → **Configure All Detected Clients** (tự thêm vào Claude Code). `.mcp.json` trong repo đã có entry `unity-mcp` trỏ `http://localhost:8080/mcp`.

### 3c. Kiểm tra
```powershell
cd C:\Dev\fogbound-unity
claude mcp list        # phải thấy unity-official và unity-mcp
```
Trong Claude Code gõ `/unity-health` — nó sẽ đọc console + hierarchy qua MCP và báo lại.

> Quy tắc: **Editor phải đang mở** khi Claude làm việc qua MCP. Mỗi lần Claude sửa C# là Unity reload — bình thường. Nếu MCP rớt, bấm Start Server lại.

---

## 4. Chạy Claude Code theo milestone

```powershell
cd C:\Dev\fogbound-unity
claude
```
Rồi paste nguyên văn từng file, **đúng thứ tự**, chờ xong mới sang file sau:

1. `docs/prompts/M0-bootstrap.md` — dựng khung project, Core, Services mock, Title screen. (~1 phiên)
2. `docs/prompts/M1-engine-case1.md` — toàn bộ vòng chơi Case 1 với AI giả lập, 3 variant. (nhiều phiên; cứ `claude --continue`)
3. `docs/prompts/M2-live-ai-voice-polish.md` — nối proxy Cloudflare + Claude Haiku 5.5, voice, consent, report.
4. `docs/prompts/M3-chapter1-daily.md` — Case 2–3, 14 mini daily, leaderboard, share, VI.

Câu lệnh tiện: `/validate` (kiểm tra data), `/done-check` (trước khi commit), `/new-case <mô tả>` (viết case mới), `/unity-health`.

Trước mỗi phiên mới nên nói: *"Đọc CLAUDE.md, xem git log 10 commit gần nhất và task còn dở, rồi tiếp tục M<n> từ bước X."*

---

## 5. Proxy Cloudflare (làm ở M2, Claude hướng dẫn chi tiết)
```powershell
cd C:\Dev\fogbound-unity\proxy
npm install
npx wrangler login
npx wrangler kv namespace create KV        # dán id vào wrangler.toml
npx wrangler secret put ANTHROPIC_API_KEY  # key từ console.anthropic.com (credit $200/tháng của anh)
npx wrangler secret put SESSION_SECRET     # chuỗi ngẫu nhiên dài
npx wrangler secret put DEV_TOKEN          # chuỗi ngẫu nhiên — dùng cho Editor
npx wrangler deploy
```

---

## 6. Những việc chỉ anh làm được (Claude sẽ dừng và hỏi)
- Tải 4 font OFL vào `UnityProject/Assets/_Fogbound/Fonts/`: IM Fell English SC, Libre Baskerville, Special Elite (Google Fonts), Atkinson Hyperlegible (Braille Institute).
- Tài khoản: Unity Cloud (UGS), Cloudflare, Anthropic API key, Google Play Console / App Store Connect (M4), Steamworks (M4).
- Duyệt tiếng Việt khi Claude dịch string (M3).
- Audio: nhạc 3 loop + ambience + SFX (M2 dùng placeholder).

---

## 7. Lưu ý về phiên bản RUN
Bản RUN Studio là target riêng; repo này là bản Unity cho iOS/Android/Steam. Nội dung chuẩn (`content/`) dùng chung cho cả hai: viết case ở đây, validator ở đây, rồi copy JSON sang Studio khi cần.
