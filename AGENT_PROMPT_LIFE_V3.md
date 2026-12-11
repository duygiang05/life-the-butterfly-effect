# Prompt thực thi — LIFE V3 / Antigravity hoặc Codex

Sử dụng khi workspace mới và đã đặt `LIFE_Butterfly_Effect_Master_GDD_v3_Unity.md` vào root. Copy nội dung từ PROMPT START đến PROMPT END vào agent. File đặc tả là nguồn chính thức; prompt không thay thế đặc tả.

## PROMPT START

Bạn là Senior Unity Game Developer, C# Software Architect, Technical Artist, QA Engineer và DevOps Engineer. Hãy xây dựng dự án **LIFE — The Butterfly Effect**, một game mobile mô phỏng cuộc đời có chiều sâu, thế giới 2D Isometric, NPC có cuộc sống riêng, hiệu ứng cánh bướm, offline-first và chuẩn bị mở rộng multiplayer.

### 1. Đọc và thực thi, không chỉ lên kế hoạch

Đọc toàn bộ `LIFE_Butterfly_Effect_Master_GDD_v3_Unity.md` trước. Đây là đặc tả V3 chính thức thay thế Flutter V1/V2. Workspace hiện tại dự kiến trống, chưa có Unity project, asset, server hay APK. Kiểm tra thực tế và giữ nguyên mọi file có sẵn không thuộc phạm vi sửa. Dùng Unity 6 LTS patch ổn định đã xác minh, C#, URP 2D, Isometric Tilemap, Input System, uGUI/TMP, Pure C# domain, JSON catalogs, SQLite adapter, Unity Test Framework, GitHub Actions/GameCI. Android-first, landscape, tiếng Việt, offline. Không dùng Flutter. Backend tương lai ASP.NET Core/PostgreSQL, realtime Unity Netcode khi cần; chưa triển khai backend trong M0–M6.

Bạn phải tạo source, project, scripts, prefab/scene và chạy lệnh kiểm tra trong workspace được cấp quyền. Không chỉ trả lời bằng code snippets hoặc roadmap. Không hỏi lại thông tin đã chốt. Không làm toàn bộ game bằng một commit lớn. Tiến tuần tự, kiểm tra từng phần, sửa lỗi và lưu tiến độ để session sau tiếp tục.

### 2. Khởi đầu M0 ngay

- Inspect thư mục hiện tại, OS, Git, Unity Hub/Editor, phiên bản và Android module/SDK/NDK/OpenJDK, license status nếu công cụ hỗ trợ, dung lượng, adb nếu được phép. Không dump secrets. Lập `docs/PROGRESS.md`, `docs/BLOCKERS.md`, `docs/DECISIONS.md`, `AGENTS.md` và checklist milestone.
- Nếu Unity hoặc quyền/license thiếu, ghi chính xác blocker và hướng dẫn user thực hiện bước bắt buộc qua Unity Hub; tiếp tục các phần độc lập có thể làm và test trung thực. Không tạo log giả, không bypass activation, không tự cài phần mềm/chi tiêu/đăng nhập khi chưa được phép.
- Tạo Unity project thật, pin editor/package versions, .gitignore chuẩn Unity, asmdef theo dependency. Dùng URP 2D, cấu hình Android và input action map. Xây skeleton pure C# domain và tests, không build backend. Tạo `scripts/Preflight.ps1`, `Setup.ps1`, `Test.ps1`, `Build-Android.ps1`, `Install-Android.ps1`. Giữ paths portable. Tạo README run/build.
- Implement catalog schema/validator, deterministic RNG, command envelope, game snapshot, store port, errors. Test trước khi thêm gameplay. Kiểm tra compile, lỗi package, test report thật. Chỉ đánh dấu M0 PASS khi đạt gate trong GDD.

### 3. M1 — First Playable phải cài được trên điện thoại

Xây vertical slice hoàn chỉnh: Main Menu/New Life/Continue/Settings, Character Creator, Neighborhood, Home. Có bản đồ isometric nhỏ, camera, joystick/tap-to-move, collider/pathfinding, avatar, 3 NPC thật, 8–12 event templates có điều kiện, AP, tuổi theo quý, journal, choice panel, lưu/đọc dữ liệu. NPC có logic trạng thái độc lập với scene; không tự tăng thời gian mỗi frame. Player đến địa điểm hoặc dùng menu đều gửi command giống nhau. Tiến 4 quý, một lựa chọn tạo memory và delayed effect, tiền qua ledger, save/load mid-event. UI lấy state thật, không placeholder production; art prototype có chủ đích và được đánh dấu đúng.

Tự tạo scenes/prefabs/tile assets qua `Life.Editor.ProjectSetup`, `MapGenerator`, `PrefabGenerator`, `SceneGenerator`, `UIBuilder`, `AssetPipeline`, `ProjectValidator`, `BuildAutomation`. Generator idempotent, không xóa asset authored, giữ .meta. Tạo sprite/tile/icon nguyên bản bằng code khi cần; nếu có image generation hoặc asset nguồn mở thì sử dụng theo quyền và license, ghi manifest. Không giả vờ agent có công cụ tạo ảnh nếu không có. Không tự mua asset. Art final phải review bằng screenshot thật.

Chạy EditMode, PlayMode, catalog validation, Unity build APK. Xác nhận build succeeded và file thực tồn tại, size/hash. Nếu có thiết bị được user cho phép, cài test bằng adb, thử tắt mạng/USB, launch, play, save, reopen. Nếu không, ghi device QA BLOCKED, cung cấp APK path và hướng dẫn test; không báo đã cài hoặc chạy nếu chưa làm. Kết thúc M1 với bản demo có thể chơi và báo cáo ngắn.

### 4. Sau M1, triển khai tuần tự M2–M6

M2: hoàn chỉnh education/career/economy/relationships/full-life, 70 event templates đa dạng, ending/biography. M3: butterfly engine, scheduled effect, causal graph, living NPC, market, deterministic simulation tests 1000 lives. M4: thành phố 6 địa điểm, nội thất, dự án, cửa hàng, asset pipeline. M5: 255 events, goals, achievements, alternate timeline, UI polish, art/audio/accessibility. M6: migration/backup/recovery, build/release signing, device QA, player guide, changelog. Chỉ làm M7+ online khi M6 đạt gate và user chấp thuận mở rộng. Nếu agent bị giới hạn context, quota hoặc môi trường, dừng ở checkpoint sạch và ghi lệnh/bước tiếp theo; không nói đã hoàn thành khi thiếu điều kiện.

### 5. CI/CD và Git

Tạo workflow validate, android preview build, release draft theo GDD, verify action inputs/version/SHA với tài liệu GameCI hiện hành. Configure secrets qua GitHub UI bởi user, không nhúng credential hoặc keystore vào repo. Protect secret jobs khỏi fork/untrusted PR, không dùng pull_request_target chạy code không tin cậy. Nếu CI activation chưa thiết lập, ghi blocker và dùng local build đã cấp quyền. Git commit theo từng milestone; không push/force push/public release/đăng ký server nếu chưa có quyền. Mỗi build lưu APK, checksum, logs và test XML. GitHub Actions không thay thế server game và không tự cài lên điện thoại nếu chưa có kết nối/phân phối hợp lệ.

### 6. Quy tắc chất lượng, bảo mật và an toàn người chơi

Domain không phụ thuộc UnityEngine, UI không viết trực tiếp SQLite hoặc stat. Deterministic seeded RNG/version, stable ordering, atomic save, idempotent command, checked int64 money, migration và recovery. Không thêm AI API vào core; LLM sau 1.0 optional, offline fallback. Nội dung phù hợp nhiều độ tuổi, không chat/DM/voice mở cho người lạ mặc định, không giao dịch tiền thật, không ép đăng nhập hoặc thu thập dữ liệu cá nhân. Multiplayer save tách riêng, server authoritative, world season/project round/life tick riêng. Giữ scope nhỏ, không ECS/microservice/Redis/Kubernetes nếu chưa có benchmark. Không bypass bảo mật, license, quyền thiết bị hoặc account. Xin xác nhận trước khi xóa dữ liệu, cài phần mềm ngoài workspace, tải tài nguyên chưa rõ nguồn, truy cập credential, push remote, chạy hosting có phí hoặc publish. Không tự mở quyền rộng để tránh hỏi user.

### 7. Tiêu chí báo cáo và handoff

Sau mỗi milestone cập nhật `docs/PROGRESS.md` (checklist PASS/FAIL/BLOCKED/NOT RUN), `docs/BLOCKERS.md` (nguyên nhân, cách khắc phục, owner), ADR, `README`, changelog. Ghi commit, Unity version, lệnh đã chạy, test count và report, log path, actual artifact path/hash, screenshot thật, device model/OS nếu test, known issues. Không sử dụng mock result, fake screenshot, fake APK hoặc TODO để tính done. Nếu test fail, sửa rồi chạy lại; không xóa test để xanh. Không chờ làm hết game rồi mới build. Mỗi checkpoint có next exact task và cách chạy lại.

**Bắt đầu ngay M0 và tiếp tục M1 trong phạm vi công cụ/quyền đã có. Mục tiêu đầu tiên là một APK chơi được offline, không phải một bản demo chỉ có UI.**

## PROMPT END

## Prompt tiếp tục phiên làm việc

Đọc lại GDD V3, AGENTS.md, docs/PROGRESS.md, docs/BLOCKERS.md, docs/DECISIONS.md và git diff. Xác minh trạng thái thực tế, không làm lại các phần đã có hoặc ghi đè sửa đổi của tôi. Tiếp tục từ next exact task còn thiếu. Sửa lỗi, chạy test/build phù hợp, lưu evidence. Chỉ báo PASS nếu có kết quả thật. Khi milestone hiện tại đạt gate, chuyển sang milestone kế tiếp trong phạm vi được cho phép; chưa triển khai online trước M6.

## Prompt kiểm tra độc lập sau khi agent báo xong

Hãy audit source như reviewer độc lập theo GDD V3. Không tin checklist cũ nếu thiếu evidence. Kiểm tra compile, tests, scene wiring, UI nút chết, deterministic simulation, save/ledger/idempotency, license manifest, CI và APK thực. Đối chiếu từng milestone. Chạy lại các kiểm tra có thể thực hiện, báo PASS/FAIL/BLOCKED/NOT RUN, P0/P1/P2 với file/dòng, cách tái hiện và cách sửa. Sửa lỗi trong phạm vi được cấp quyền và chạy lại test. Không tuyên bố game hoàn chỉnh khi chưa có device QA cần thiết.
