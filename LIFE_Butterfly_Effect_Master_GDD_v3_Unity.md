# LIFE — The Butterfly Effect | MASTER GDD V3.0

> Unity-native · Android-first · 2D Isometric · Offline-first · Multiplayer-ready
> Đặc tả sản phẩm, gameplay, kiến trúc, art bible, automation, QA và release.
> Bản V3 thay thế V1/V2, không phải source code hay APK đã chạy. Ngày đặc tả: 11/12/2026.

## 0. Hợp đồng triển khai

Dự án greenfield: chưa có source, Unity project, asset hoặc backend. Agent đọc toàn bộ file này và `AGENT_PROMPT_LIFE_V3.md` trước khi sửa. Giữ các trụ cột của V2 nhưng thay hoàn toàn Flutter/Dart bằng Unity/C#. Không nhúng Unity vào Flutter. Các công thức, ngưỡng, số lượng và quy mô là giả thuyết thiết kế để thử nghiệm; không tuyên bố đã kiểm chứng.

**Definition of done:** người chơi cài APK trên Android thật, tạo nhân vật, di chuyển trong khu phố, tương tác NPC, chọn hoạt động, tiến quý, nhận hệ quả, lưu/tiếp tục và hoàn thành một cuộc đời có tiểu sử. Không cần laptop, USB hay mạng khi chơi offline. UI và art đủ nhất quán để chơi thực tế. Bản 1.0 phải có chất lượng phát hành, không chỉ demo scene.

- Mặc định: tiếng Việt (i18n sẵn), màn hình ngang landscape, Android 8/API 26 là baseline đề xuất cần xác nhận qua thiết bị và plugin; target API theo chính sách store lúc release; ARM64. Đồ họa 2D, không làm MMO/3D từ đầu.
- Bối cảnh: thành phố Việt Nam hư cấu, kinh tế ảo; không định vị hay sử dụng dữ liệu cá nhân thật. Tiền ảo không đổi ra tiền thật, không quảng cáo/loot box/pay-to-win.
- Hai đồng hồ tách biệt: mô phỏng đời người theo quý; di chuyển/animation theo frame. Không có chuyện nhân vật già đi do đi bộ hoặc app chạy nền. Solo không chạy khi tắt game.
- Bản đầu là một khu phố nhỏ có nội thất; mở rộng bằng scene additive hoặc location instancing sau khi đo hiệu năng. Không xây thành phố vô hạn, không mua asset/AI API/cloud tự động.
- Chọn Unity 6 LTS patch ổn định, có Android support và tương thích GameCI; agent xác minh chính xác trước khi pin `ProjectVersion.txt`, `manifest.json`, `packages-lock.json`. Không tự đổi major version sau khi tạo project.
- Mỗi milestone phải compile, chạy test và có evidence thực; chỉ đánh dấu hoàn thành sau khi đạt gate. Không tự phát hành public, không dùng credential thật trong source. Thời gian không phải cam kết.

**Thứ tự đọc:** 1–7 gameplay; 8–12 Unity world/UI/asset; 13–17 kiến trúc, dữ liệu, engine, automation, CI; 18–23 QA/roadmap/AI/player/release; 24–28 online; 29 agent; 30 nguồn kỹ thuật.

## 1. Tầm nhìn sản phẩm

### 1.1. Elevator pitch

LIFE là game mô phỏng một đời người trong một xã hội giả lập đang vận động. Nhân vật có xuất phát điểm ngẫu nhiên, gia đình, năng khiếu, giới hạn và những cơ hội khác nhau. Người chơi lựa chọn cách sống, học tập, làm việc, phát triển các mối quan hệ và theo đuổi mục tiêu. Những lựa chọn nhỏ có thể tạo ra hệ quả trong nhiều năm sau. Thế giới và NPC không đứng yên chờ người chơi.

Điểm khác biệt không nằm ở số lượng câu hỏi lựa chọn, mà nằm ở sự liên kết giữa các hệ thống. Một người bạn từng được giúp đỡ có thể trở thành đồng nghiệp sau mười năm. Một kỹ năng từng học có thể trở nên quan trọng khi thị trường thay đổi. Một thất bại không đồng nghĩa game over, mà có thể mở ra con đường mới.

### 1.2. Đối tượng và trải nghiệm

- Người chơi thích mô phỏng, quản lý tài nguyên, cốt truyện phân nhánh và khám phá tương lai khác nhau.
- Phiên chơi linh hoạt 3–15 phút; có thể chơi lâu hơn hoặc thoát ngay mà không mất tiến trình.
- Không cần kỹ năng phản xạ, không cần mạng, không yêu cầu thiết bị cấu hình cao.
- Nội dung phù hợp nhiều lứa tuổi: tập trung vào gia đình, học tập, bạn bè, sáng tạo, sự nghiệp, cộng đồng; tránh nội dung nguy hiểm, phản cảm, định kiến hoặc khai thác người chơi.
- Không ép xem quảng cáo, không năng lượng giới hạn theo thời gian thật, không thưởng vì đăng nhập liên tục, không cơ chế nạp tiền ngẫu nhiên.

### 1.3. Trụ cột thiết kế

| Trụ cột | Ý nghĩa | Tiêu chí thành công |
|---|---|---|
| Butterfly Effect | Lựa chọn có ảnh hưởng gián tiếp, dài hạn | Có thể truy vết một hệ quả đến sự kiện trước đó |
| Living NPC | NPC tự có mục tiêu, quan hệ, hành động | NPC thay đổi khi người chơi không tương tác |
| Living World | Kinh tế, nghề nghiệp, công nghệ cùng biến đổi | Cùng một nghề nhưng cơ hội khác nhau qua từng thời kỳ |
| Freedom of Life | Không có một lối sống đúng duy nhất | Nhiều kiểu cuộc đời có ý nghĩa, không chỉ giàu có |
| Replayability | Mỗi lượt chơi có biến thể hợp lý | Seed, nhân vật, sự kiện, thế giới tạo trải nghiệm khác |
| Offline First | Không phụ thuộc mạng hoặc dịch vụ AI | Toàn bộ vòng chơi chính hoạt động ở chế độ máy bay |

### 1.4. Phạm vi và giới hạn

**MVP (M2 / v0.3):** tạo nhân vật, gia đình, thời gian theo quý, hành động cơ bản, 50–80 sự kiện có điều kiện, giáo dục, việc làm đơn giản, tài chính, quan hệ, lưu/đọc, kết thúc cuộc đời theo mốc tuổi giả lập, tiểu sử cơ bản.

**Bản 1.0:** 250+ template sự kiện được kiểm duyệt; NPC tự vận động; kinh tế; mục tiêu cá nhân; thành tựu; tiểu sử; timeline phân nhánh; nhiều save; giao diện hoàn thiện; APK release có chữ ký; hướng dẫn và cơ chế hỗ trợ người chơi. Số lượng template là mục tiêu chất lượng, không phải điều kiện duy nhất để phát hành.

**Sau 1.0:** chế độ thế hệ, doanh nghiệp phức tạp, nhiều vùng văn hóa, AI kể chuyện có kiểm soát, cloud sync, bản iOS. Không đưa multiplayer, thế giới 3D, chat AI tự do, giao dịch tiền thật vào phạm vi MVP. Multiplayer được đặc tả riêng tại chương 24–28; mode online không làm mất khả năng chơi offline.

---


## 2. Vòng lặp gameplay

### 2.1. Core loop

```mermaid
flowchart TD
    A[Tiếp tục cuộc đời] --> B[Đọc trạng thái và mục tiêu]
    B --> C[Chọn hành động trong quý]
    C --> D[Chi phí thời gian và tài nguyên]
    D --> E[Tiến thời gian]
    E --> F[Mô phỏng thế giới và NPC]
    F --> G[Xử lý hệ quả đã hẹn]
    G --> H[Chọn sự kiện phù hợp]
    H --> I{Cần quyết định?}
    I -->|Có| J[Người chơi chọn phương án]
    I -->|Không| K[Nhật ký và cập nhật chỉ số]
    J --> K
    K --> L[Lưu giao dịch nguyên tử]
    L --> M{Đến mốc kết thúc?}
    M -->|Không| B
    M -->|Có| N[Tiểu sử và lưu kỷ niệm]
```

Mỗi lượt tương đương **một quý (3 tháng)**, một năm có 4 lượt. Tối đa 3 điểm hành động (AP) mỗi quý; số điểm tùy độ tuổi và bối cảnh. Chọn quý để không phải thực hiện hàng nghìn lượt nhỏ cho cả cuộc đời. Tuổi nội bộ lưu theo quý, không dùng số thực để so sánh ngưỡng tuổi.

- Hành động nhẹ (đọc sách, thăm bạn, tham gia câu lạc bộ): 1 AP.
- Hành động lớn (khóa học chuyên sâu, dự án cá nhân): 2 AP hoặc kéo dài nhiều quý.
- Sự kiện cốt truyện bắt buộc không tốn AP mặc định, trừ khi được ghi rõ.
- Không cho tiến thời gian khi còn sự kiện bắt buộc chưa xử lý; có lựa chọn trì hoãn an toàn nếu nội dung cho phép.
- Có nút tiến 1 quý; bản nâng cao cho tiến nhanh tối đa 1 năm, tự dừng khi có lựa chọn quan trọng.
- Khi game đóng, thời gian giả lập không chạy. Không phạt người chơi vì nghỉ chơi ngoài đời.

### 2.2. Các giai đoạn cuộc đời

| Tuổi | Giai đoạn | Nội dung trọng tâm |
|---|---|---|
| 0–5 | Tuổi thơ sớm | Tạo bối cảnh, tóm tắt gia đình, các ký ức đơn giản |
| 6–11 | Tiểu học | Sở thích, bạn bè, kỹ năng nền tảng |
| 12–17 | Thiếu niên | Học tập, câu lạc bộ, định hướng, quan hệ bạn bè |
| 18–25 | Khám phá | Học nghề/đại học/việc làm, kỹ năng, sống tự lập |
| 26–40 | Trưởng thành | Sự nghiệp, gia đình, dự án, tài chính |
| 41–60 | Phát triển | Chuyển hướng, cố vấn, cộng đồng, cân bằng |
| 61–80+ | Về sau | Nghỉ hưu, sở thích, đóng góp, hồi tưởng |

MVP tóm tắt tuổi 0–5 và bắt đầu điều khiển ở tuổi 6. Các lượt theo quý luôn có thể giải quyết bằng menu hoạt động; bản đồ cung cấp cách tương tác trực quan tương đương. Tùy chọn bắt đầu nhanh ở tuổi 18 có thể bổ sung sau. Mốc tổng kết mặc định 80 tuổi; không mô phỏng chi tiết cái chết hoặc các sự kiện gây tổn thương. Cho phép kéo dài hoặc kết thúc sớm bằng lựa chọn tổng kết cuộc đời phù hợp bối cảnh ở các bản sau.

### 2.3. Tạo nhân vật

Người chơi chọn tên, đại từ (tùy chọn), avatar minh họa, bối cảnh thành phố/nông thôn giả lập và chế độ xuất phát (ngẫu nhiên hoặc cân bằng). Nhân vật có seed, xuất thân, gia đình, sở thích và tiềm năng. Cho phép xem lại mô tả trước khi xác nhận; không có chấm điểm ngoại hình hoặc gán năng lực theo giới tính/dân tộc.

Các chế độ dự kiến: **Khám phá** (hệ quả nhẹ, giải thích nhiều), **Tiêu chuẩn** (cân bằng), **Thế giới biến động** (mở sau, kinh tế thay đổi mạnh hơn). Khó hơn không đồng nghĩa trừng phạt người chơi liên tục.

---


## 3. Mô hình nhân vật và hệ thống chỉ số

### 3.1. Chỉ số hiển thị

| Nhóm | Chỉ số | Miền giá trị / đơn vị | Vai trò |
|---|---|---|---|
| Trạng thái | Sức khỏe, tinh thần, năng lượng | 0–100 | Ảnh hưởng lựa chọn và nhịp sinh hoạt trong game |
| Kiến thức | Học thuật, kỹ năng nghề, sáng tạo | 0–100 | Điều kiện học tập/công việc và dự án |
| Xã hội | Giao tiếp, danh tiếng, sự gắn kết | 0–100 | Quan hệ và cơ hội cộng tác |
| Tính cách | Tò mò, kiên trì, cởi mở, thận trọng | 0–100 | Trọng số hành vi, không khóa cứng tương lai |
| Tài chính | Tiền mặt, thu nhập, chi phí, tài sản | VND nguyên, 64-bit | Khả năng lựa chọn và lập kế hoạch giả lập |
| Thời gian | Tuổi, quý, AP | Số nguyên | Nhịp tiến triển |

Không gộp tất cả thành điểm giá trị con người. Cuối game người chơi xem các cột mốc và mục tiêu theo đuổi, thay vì xếp hạng cuộc đời dựa trên tiền hoặc danh tiếng.

### 3.2. Quy tắc thay đổi chỉ số

Các hệ số sau là tham số thiết kế ban đầu, lưu trong config để cân bằng, không phải dữ liệu thực nghiệm hay lời khuyên sức khỏe.

```text
statNext = clamp(statCurrent + actionDelta + eventDelta + contextDelta, 0, 100)
skillGain = round(baseGain × (1 - 0.6 × currentSkill/100) × contextMultiplier)
contextMultiplier ∈ [0.5, 1.5]
```

Kỹ năng càng cao càng tiến chậm, tránh spam một hành động. Các hành động có chi phí AP, tiền và điều kiện phù hợp tuổi. Hành động không khả dụng phải hiển thị lý do. Các trạng thái thể chất/tinh thần là chỉ số trừu tượng; không đưa vào cơ chế đếm calo, cân nặng, tiêu chuẩn ngoại hình hoặc hành vi gây hại.

### 3.3. Ví dụ hành động

| Hành động | AP | Chi phí mẫu | Hệ quả minh họa | Điều kiện |
|---|---:|---:|---|---|
| Đọc sách | 1 | 0–100.000 | Kiến thức +3 | Tuổi phù hợp |
| Tham gia câu lạc bộ | 1 | Theo bối cảnh | Giao tiếp +2, có thể gặp NPC | Đang học hoặc có cộng đồng |
| Dự án cá nhân | 2 | Theo dự án | Kỹ năng +5, tạo hồ sơ thành tích | Kỹ năng tối thiểu |
| Thăm bạn bè | 1 | Theo bối cảnh | Thân thiết +4, tạo ký ức | Có NPC phù hợp |
| Nghỉ ngơi | 1 | 0 | Năng lượng +10 | Luôn có |
| Hoạt động cộng đồng | 1 | 0 | Gắn kết +3, cơ hội mới | Tuổi/bối cảnh phù hợp |

---


## 4. Các phân hệ gameplay

### 4.1. Gia đình và quan hệ

- Sinh gia đình gồm người chăm sóc, anh/chị/em tùy seed; lưu hoàn cảnh kinh tế, môi trường sống, mức hỗ trợ, sở thích và nghề nghiệp của người trưởng thành.
- Quan hệ có hướng: A cảm thấy với B có thể khác B cảm thấy với A. Lưu `closeness`, `trust`, `lastInteractionTick`, `relationshipType`, ký ức và trạng thái liên hệ.
- Tương tác: trò chuyện, học cùng, giúp đỡ, giữ liên lạc, giải quyết bất đồng, làm dự án chung. NPC có quyền từ chối và có lịch trình riêng.
- Quan hệ thay đổi bởi thời gian, khoảng cách và tương tác; không tự động biến mọi mối quan hệ tốt thành cơ hội kinh tế.
- Giai đoạn trưởng thành có thể có các sự kiện gia đình/đồng hành ở mức mô tả phù hợp. Không thiết kế hội thoại tình cảm nhập vai trực tiếp hoặc nội dung người lớn.

### 4.2. Giáo dục

Các trạng thái: học phổ thông, đào tạo nghề, đại học, tự học, hoàn thành chương trình, tạm dừng, quay lại học. Giáo dục mở khóa cơ hội nhưng không đảm bảo thành công. Mỗi kỳ có lựa chọn học tập, hoạt động ngoại khóa và dự án. Học bổng được xét trên điều kiện, kết quả học và bối cảnh; không chỉ rút thăm.

MVP: 4 hướng sau phổ thông (đại học, học nghề, việc làm phù hợp, khám phá bằng học tập tự chủ). Bản 1.0 có 8 nhóm lĩnh vực và các chương trình chuyển hướng. Cần đường quay lại nếu chọn nhầm ngành.

### 4.3. Nghề nghiệp và dự án

Các nhóm nghề ban đầu: công nghệ, giáo dục, sáng tạo, dịch vụ, kỹ thuật, nghiên cứu, chăm sóc cộng đồng và kinh doanh. Mỗi nghề có yêu cầu kỹ năng, cấp bậc, dải lương giả lập, nhu cầu thị trường, khả năng phát triển và điều kiện chuyển nghề.

```text
fit = 0.40 × skillMatch + 0.25 × experienceMatch
    + 0.20 × portfolioMatch + 0.15 × interviewPreparation
pOffer = clamp(0.10 + 0.75 × fit/100 + marketModifier, 0.05, 0.95)
```

Các đầu vào chuẩn hóa 0–100, `marketModifier` nằm trong [-0.15, 0.15]. Điều kiện bắt buộc (độ tuổi, bằng cấp nếu có) phải kiểm tra trước. Nếu không đạt, gợi ý học thêm hoặc một cơ hội khác. Không sử dụng thuộc tính nhạy cảm để tính năng lực.

Việc làm có sự kiện nhận việc, học từ đồng nghiệp, chuyển nhóm, thăng chức, dự án mới, thay đổi thị trường. Dự án cá nhân có giai đoạn chuẩn bị → thực hiện → đánh giá → thành quả/kinh nghiệm. MVP không cần mô phỏng bảng lương từng ngày.

### 4.4. Tài chính giả lập

Dùng số nguyên VND. Ghi sổ mọi thay đổi tài chính với nguồn và tick; không chỉnh tiền trực tiếp từ UI.

```text
cashNext = cash + income + support - essentialExpenses - selectedExpenses
netWorth = cash + assetValue - liabilities
```

MVP có tiền mặt, thu nhập, hỗ trợ gia đình, chi phí học tập/sinh hoạt, mua vật dụng phù hợp và quỹ tiết kiệm. Nếu không đủ tiền, hiện phương án điều chỉnh kế hoạch, hỗ trợ hoặc việc làm phù hợp; không ép số dư âm nếu không có cơ chế công nợ rõ ràng. Bản sau có tài sản và chi phí vận hành dự án/doanh nghiệp. Không có cơ chế cá cược, vật phẩm trả tiền ngẫu nhiên, giao dịch tài sản thật hoặc hướng dẫn đầu tư ngoài đời.

### 4.5. Sở thích, sức khỏe và cộng đồng

Sở thích mở ra sự kiện, bạn bè và mục tiêu khác nhau. Có hoạt động âm nhạc, vẽ, lập trình, đọc sách, làm vườn, thể thao nhẹ ở mức mô phỏng trừu tượng và tình nguyện. Nghỉ ngơi luôn khả dụng. Không tạo vòng lặp phạt vì người chơi không online, không biến chỉ số sức khỏe thành tư vấn y tế.

### 4.6. Thế giới sống

`WorldState` lưu năm/quý, khu vực, chỉ số nhu cầu theo ngành, mức giá, cơ hội đào tạo, xu hướng công nghệ, danh sách tổ chức và sự kiện đang diễn ra. Cập nhật xu hướng mỗi quý, sự kiện vĩ mô theo năm.

```text
marketNext = clamp(market + meanReversion + seasonalDelta + seededShock, 60, 140)
meanReversion = 0.08 × (100 - market)
```

Nhu cầu nghề tác động đến xác suất tìm việc và cơ hội dự án; mức giá tác động chi phí giả lập. Không đồng bộ dữ liệu kinh tế thật trong MVP. Sự kiện có thời lượng, cooldown và hậu quả khác nhau giữa khu vực. Ví dụ mở trung tâm đào tạo, xu hướng công nghệ mới, thiếu việc làm tạm thời, lễ hội địa phương.

### 4.7. Kết thúc, thành tựu và khả năng chơi lại

Kết thúc hiển thị dòng thời gian, mục tiêu đạt được, các mối quan hệ đáng nhớ, kỹ năng, sự kiện định hình và những điều nhân vật đã đóng góp. Mẫu tiểu sử offline ghép dữ liệu thực từ nhật ký; AI không bắt buộc. Thành tựu ghi nhận sáng tạo, học hỏi, cộng đồng, sự bền bỉ, kết nối, khám phá, sự nghiệp; không chỉ dựa vào tài sản.

**Alternate Timeline:** chọn checkpoint trước một quyết định để tạo nhánh mới (save riêng), giữ nguyên dòng thời gian gốc. Các quyết định sau điểm rẽ được tính lại; UI hiển thị điểm phân kỳ và các kết quả khác biệt.

**Legacy Mode (sau 1.0):** tiếp tục với nhân vật thuộc thế hệ sau hoặc người được cố vấn. Chỉ kế thừa các dữ liệu hợp lý như kỷ niệm, quan hệ, cơ hội và một phần tài sản giả lập; không kế thừa nguyên xi chỉ số hoặc nghề nghiệp.

---


## 5. Butterfly Effect — thiết kế engine nhân quả

### 5.1. Không xây cây hội thoại khổng lồ

Nếu mỗi sự kiện có 3 lựa chọn và nối cứng 10 bước thì có tới 3^10 = 59.049 nhánh. Thay vì viết tay mọi nhánh, sử dụng trạng thái thế giới, tag sự kiện, điều kiện, hàng đợi hậu quả và bộ chọn sự kiện theo trọng số.

Mỗi quyết định có thể tạo bốn dạng tác động:

1. **Immediate effect:** chỉ số, tiền hoặc quan hệ thay đổi ngay.
2. **Memory / flag:** lưu ý nghĩa của việc đã làm, ví dụ `helped_friend_study`.
3. **Delayed effect:** tạo hậu quả chờ đến một tick tương lai, có điều kiện kiểm tra lại.
4. **Opportunity modifier:** tăng/giảm khả năng xuất hiện một nhóm sự kiện sau này, không đảm bảo kết quả.

### 5.2. Ví dụ chuỗi nhân quả

Ở tuổi 15, nhân vật giúp Nam ôn tập. Quan hệ tăng 5, tạo ký ức tích cực. Ở tuổi 21, Nam có thể theo một lĩnh vực tương tự hoặc khác hẳn. Ở tuổi 27, nếu Nam có dự án phù hợp, hai người còn liên hệ và kỹ năng người chơi đáp ứng, có thể xuất hiện lời mời cộng tác. Nếu Nam chuyển nghề hoặc mất liên lạc thì sự kiện biến đổi hoặc không xuất hiện. Không ấn định rằng giúp bạn sẽ luôn đem lại lợi ích.

```mermaid
flowchart LR
    A[15 tuổi: giúp bạn] --> B[Ký ức và niềm tin]
    B --> C[Những lần liên hệ sau]
    D[Mục tiêu và nghề nghiệp NPC] --> E[Điều kiện cơ hội]
    C --> E
    F[Kỹ năng và thị trường] --> E
    E --> G[Cơ hội xuất hiện hoặc không]
```

### 5.3. Causal graph

Mỗi event occurrence có `id`, `saveId`, `tick`, `templateId`, `choiceId`, `actorIds`, `causeIds`, `effects`, `descriptionSnapshot`. Cause edge trỏ tới occurrence đã xảy ra, không trỏ tới tương lai. UI có nút “Vì sao sự kiện này xuất hiện?” khi đã có đủ dữ liệu; không tiết lộ trước mọi hậu quả ẩn.

`scheduled_effects` lưu `dueTick`, `condition`, `payload`, `sourceOccurrenceId`, `expiresTick`, `status`. Trạng thái gồm pending/applied/skipped/expired. Xử lý theo `dueTick` rồi ID ổn định; tác động chỉ áp dụng một lần.

Ví dụ một lời hẹn tham gia dự án có thể tới hạn sau 2 quý. Nếu NPC không còn tham gia dự án thì chuyển thành sự kiện thay đổi kế hoạch hoặc đánh dấu skipped có lý do, không tự động áp dụng phần thưởng cũ.

---


## 6. Event Engine — hệ thống sự kiện dữ liệu hóa

### 6.1. Cấu trúc template

Mỗi template có ID ổn định, phiên bản, nhóm, độ tuổi, điều kiện, trọng số cơ sở, cooldown, tần suất tối đa, slot nhân vật, tiêu đề, nội dung, lựa chọn, hiệu ứng, tag, mức ưu tiên và kiểm tra an toàn nội dung. Template không chứa mã C# chạy tùy ý hoặc lệnh từ AI.

Ví dụ JSON minh họa (schema định dạng v1; agent triển khai parser và validator tương ứng):

```json
{
  "id": "education.help_friend.v1",
  "schemaVersion": 1,
  "category": "education",
  "minAge": 12,
  "maxAge": 17,
  "baseWeight": 12,
  "cooldownTicks": 8,
  "maxOccurrences": 2,
  "actors": [{"slot": "friend", "relationship": "friend"}],
  "conditions": {"all": [
    {"type": "statAtLeast", "stat": "knowledge", "value": 35},
    {"type": "hasActor", "slot": "friend"}
  ]},
  "title": "Một người bạn cần giúp đỡ",
  "description": "{{friend.name}} muốn ôn lại bài trước kỳ kiểm tra.",
  "choices": [
    {"id": "help", "label": "Dành thời gian học cùng bạn", "effects": [
      {"type": "statDelta", "stat": "knowledge", "delta": 2},
      {"type": "relationshipDelta", "target": "friend", "field": "trust", "delta": 5},
      {"type": "addMemory", "target": "friend", "tag": "helped_friend_study"},
      {"type": "scheduleEffect", "delayTicks": 2, "effect": {
        "type": "addFlag", "key": "study_partner_followup"
      }}
    ]},
    {"id": "later", "label": "Hẹn một dịp khác", "effects": [
      {"type": "addMemory", "target": "friend", "tag": "study_help_postponed"}
    ]}
  ],
  "tags": ["friendship", "study"],
  "priority": "normal"
}
```

Validator bắt buộc phát hiện ID trùng, type không hỗ trợ, stat không tồn tại, placeholder thiếu actor, độ tuổi sai, cooldown âm, sự kiện không có lựa chọn khả dụng, effect trỏ actor không có, giá trị ngoài giới hạn và liên kết tham chiếu không hợp lệ. Schema có thể bổ sung `requires`, `onUnavailable`, `expiresTick`, `weightModifiers` nhưng phải khai báo trong validator trước khi dùng.

### 6.2. Thuật toán chọn sự kiện

1. Lọc theo tuổi, trạng thái, điều kiện, cooldown, occurrence cap, lịch trình và actor có thật.
2. Lấy nhóm ưu tiên: hậu quả đến hạn hoặc sự kiện quan trọng trước; normal sau.
3. Tính trọng số không âm cho từng template đủ điều kiện.
4. Chọn theo weighted random có seed, chỉ từ danh sách sắp xếp ID ổn định.
5. Giới hạn tối đa 1 sự kiện lựa chọn chính mỗi quý trong MVP; các thông báo phụ đưa vào nhật ký.
6. Nếu không có ứng viên hợp lệ, cho một quý yên bình hoặc template fallback có sẵn.

```text
weight_i = max(0, baseWeight_i × context_i × memory_i × novelty_i × world_i)
p_i = weight_i / sum(weight_j)
```

Mỗi hệ số có giới hạn cấu hình, ví dụ [0.25, 3.0]. Nếu tổng bằng 0, dùng fallback. Dùng cooldown theo template và nhóm để tránh lặp, đồng thời giảm trọng số khi nhóm đó vừa xuất hiện. Không roll lại sự kiện mỗi lần mở UI hoặc thoát ứng dụng.

### 6.3. Effect registry

| Effect type | Trách nhiệm |
|---|---|
| statDelta | Thay đổi chỉ số có clamp |
| moneyDelta | Ghi ledger và cập nhật tiền trong cùng transaction |
| relationshipDelta | Cập nhật cạnh quan hệ hợp lệ |
| addMemory / addFlag | Lưu dấu vết và điều kiện tương lai |
| scheduleEffect | Tạo hậu quả chờ xử lý |
| unlockOpportunity | Mở cơ hội có thời hạn |
| educationTransition | Chuyển trạng thái học tập hợp lệ |
| careerTransition | Chuyển nghề/cấp bậc qua rule engine |
| journalEntry | Tạo nội dung nhật ký và causal link |
| grantAchievement | Ghi thành tựu, idempotent |

UI chỉ gửi `chooseEvent(occurrenceId, choiceId)`, domain engine tự xác minh. Không cho JSON hoặc AI gọi trực tiếp SQL, ghi chỉ số tùy ý hay thực thi code.

### 6.4. Danh mục nội dung và chỉ tiêu

| Nhóm template | MVP | 1.0 |
|---|---:|---:|
| Tuổi thơ và trường học | 15 | 45 |
| Giáo dục và kỹ năng | 10 | 40 |
| Nghề nghiệp, dự án | 12 | 45 |
| Quan hệ và gia đình | 12 | 45 |
| Tài chính, sinh hoạt | 8 | 25 |
| Sở thích, cộng đồng | 8 | 30 |
| Thế giới, chuyển giai đoạn, kết thúc | 5 | 25 |
| **Tổng mục tiêu** | **70** | **255** |

Ví dụ nội dung: gặp người hướng dẫn, tham gia cuộc thi sáng tạo, đổi ngành học, hỗ trợ bạn bè, dự án thất bại nhưng học được kinh nghiệm, cơ hội làm việc ở thành phố khác, bạn cũ quay lại, doanh nghiệp đổi chiến lược, học kỹ năng mới, tổ chức sự kiện cộng đồng, bàn giao dự án cho thế hệ sau.

Mỗi template cần 2–4 phương án có đánh đổi hợp lý; một phương án không hành động hoặc trì hoãn khi phù hợp. Không nhân bản sự kiện chỉ đổi vài từ để đạt chỉ tiêu. Mỗi batch nội dung có người/agent rà soát tính nhất quán và độ tuổi.

---


## 7. Living NPC — mô phỏng các tác nhân

### 7.1. Mô hình NPC

NPC có ID, tên, tuổi, khu vực, vai trò, tính cách, kỹ năng, học vấn, nghề nghiệp, mục tiêu hiện tại, quan hệ, ký ức quan trọng, lịch trình trừu tượng và trạng thái hoạt động. NPC không cần LLM để quyết định. Chỉ lưu thông tin có tác dụng gameplay; không tạo hồ sơ chi tiết vô ích cho hàng nghìn người.

MVP có 10–25 NPC chính. 1.0 có tối đa 40 NPC hoạt động sâu và khoảng 150 NPC nền theo mỗi save, điều chỉnh qua benchmark. NPC ở xa hoặc ít liên hệ dùng mô phỏng rút gọn theo năm, tái kích hoạt với trạng thái nhất quán khi quay lại.

### 7.2. Utility AI

Mỗi NPC có một tập hành động như học, làm việc, theo đuổi dự án, nghỉ ngơi, liên lạc, chuyển nơi ở hoặc giúp đỡ cộng đồng. Lọc action không hợp lệ trước khi chấm điểm.

```text
utility(action) = 0.35 × goalFit + 0.25 × needFit
                + 0.20 × personalityFit + 0.20 × opportunityFit
                - costPenalty + seededNoise
```

Các thành phần fit chuẩn hóa [0,1], penalty [0,0.5], noise [-0.05,0.05]. Chọn hành động hợp lệ có utility cao nhất; có fallback nghỉ/nghỉ một quý. Mỗi quý NPC chính thực hiện 1 hành động đáng kể. Không mô phỏng NPC theo từng giây. Nếu người chơi có liên hệ nhân quả với hành động đó, có thể tạo một thông báo hoặc opportunity.

### 7.3. Ký ức và quan hệ

Ký ức gồm `actorId`, `otherActorId`, `tick`, `tag`, `valence`, `importance`, `sourceOccurrenceId`. Giá trị valence [-1,1], importance [0,1]. Ký ức ít quan trọng có thể được tổng hợp; giữ lại mốc được causal graph hoặc achievement tham chiếu. Quan hệ cập nhật nhẹ theo thời gian, không xóa sạch mối quan hệ lâu năm chỉ vì ít gặp.

```text
closenessNext = clamp(closeness + interactionDelta - distanceDecay, 0, 100)
```

`distanceDecay` áp dụng theo bối cảnh; gia đình/bạn lâu năm có hệ số riêng. Không giảm chỉ số người chơi vì app đóng ngoài đời.

### 7.4. Kiểm soát độ phức tạp

- Tick chính sắp xếp NPC theo ID để tránh kết quả phụ thuộc thứ tự truy vấn DB.
- Tác động nhiều NPC: tính intent trên snapshot đầu phase, sau đó giải quyết xung đột theo thứ tự xác định.
- Giới hạn số action/tick và số cạnh quan hệ; tạo NPC mới khi có lý do.
- Event nội bộ NPC không liên quan trực tiếp có thể gộp trong bản tin năm.
- Thay đổi engine hoặc catalog phải có version để tái hiện save tương thích.

---


## 8. Thế giới Unity 2D: vertical slice và bản đồ

### 8.1. Thiết kế trải nghiệm

Không làm một dashboard có nút Next Year. Người chơi điều khiển avatar, khám phá một khu phố nhỏ với cảnh vật thay đổi theo giai đoạn cuộc đời, NPC di chuyển và tương tác. Khi chạm NPC/địa điểm, thẻ hoạt động hoặc câu chuyện hiện ra. Phần mô phỏng sâu vẫn hoạt động độc lập, ngay cả khi không tải scene. Người chơi có thể dùng menu địa điểm thay thế nếu không muốn di chuyển; hai đường gọi cùng command và chi phí AP.

| Scene | Nội dung | Điều kiện nghiệm thu |
|---|---|---|
| Bootstrap | Khởi tạo service, load settings, migration, lỗi phục hồi | Chỉ một composition root, không nhân đôi service khi đổi scene |
| MainMenu | New life, Continue, Save slots, Settings, Credits | Nút hoạt động với dữ liệu thật; báo save lỗi rõ |
| CharacterCreator | Tên hư cấu, avatar ghép lớp, seed, xuất thân | Preview và khởi tạo seed; không chấm điểm ngoại hình |
| Neighborhood | Camera isometric, Tilemap, NPC, điểm tương tác | Đi bộ/chạm đích, va chạm, 6 địa điểm, quay về nhà |
| Home | Nội thất, đọc sách, nghỉ, nhật ký, trang trí tối thiểu | Entry/exit giữ trạng thái; hoạt động trừ đúng AP |
| School | Học, CLB, NPC bạn bè/giáo viên | Điều kiện độ tuổi; có hành động thay thế cho người trưởng thành |
| Library | Tự học, gặp người hướng dẫn | Mở khóa kỹ năng qua command thật |
| Park | Sở thích và hoạt động cộng đồng | NPC hành vi theo lịch; không áp lực thời gian thực |
| Workplace | Công việc, dự án, đồng nghiệp | Chỉ khi đủ điều kiện; có giải thích lý do khóa |
| Shop | Cửa hàng ảo và vật dụng trang trí | Kiểm tra tiền, ghi ledger, không mua bán tiền thật |
| LifeSummary | Tiểu sử, timeline, tạo nhánh hoặc cuộc đời mới | Nội dung dựng từ nhật ký thật, không mất save gốc |

M0–M1 chỉ cần Bootstrap, MainMenu, CharacterCreator, Neighborhood, Home; các nội thất khác thêm sau. Dùng một scene nội thất tái sử dụng được theo location definition nếu phù hợp, không bắt buộc 11 scene riêng. Mỗi scene có stable ID, spawn point và version. Không hardcode đường dẫn scene trong UI.

### 8.2. Bố cục bản đồ pilot

```text
                 [Công viên] ---- [Thư viện]
                      |                |
 [Nhà ở] -------- [Quảng trường] ---- [Trường học]
                      |                |
                 [Cửa hàng] ----- [Nơi làm việc]
```

- Khu phố khoảng 40×40 ô logic (thử nghiệm 24–64). Tilemap isometric 2:1; ô mặt đất 64×32 px; grid origin và cell size thống nhất. Tọa độ logic integer (x,y), presentation đổi sang world coordinate qua Grid/Tilemap; không tính đường trên pixel.
- Layer: Ground, GroundDecoration, Roads, Collision/Obstacle, Buildings, Props, Foreground, InteractionMarkers. Tách collision khỏi sprite. Dùng Sorting Group cho nhân vật và vật nhiều sprite; sắp xếp theo chân nhân vật, kiểm thử tại góc tường, cầu thang giả lập và đường chéo.
- Đường giữa các location luôn thông; BFS connectivity validation sau procedural generation; fallback bản đồ tĩnh nếu seed thất bại sau giới hạn thử. Không sinh địa điểm chồng nhau. Spawn trên ô hợp lệ; kiểm tra portal hai chiều, đường quay về nhà.
- Player movement: Input System, joystick trái + nút tương tác phải, tap-to-move tùy chọn, keyboard WASD cho editor. Vector normalized, speed theo deltaTime, Rigidbody2D/Collider2D hoặc grid motor nhất quán (chọn grid motor cho slice). Không di chuyển xuyên obstacle; A* đường đi 4 hướng; nếu tap ô khóa, báo hoặc chọn ô gần hợp lệ. Cancel path khi input mới.
- Camera orthographic follow với damping, zoom giới hạn, clamp theo bounds; camera/UI safe area khi xoay màn hình. Không camera giật, không motion blur mặc định.
- NPC visible: tối đa 8–12 sprite hoạt động trong slice; state Idle/Walk/Interact; AI logic quý độc lập khỏi FSM di chuyển. NPC đi theo lịch hiển thị xác định theo phase của quý; không tự tiêu AP khi animation chạy. Chỉ render NPC tại location tương ứng.
- Interaction: overlap/raycast hoặc nearest grid candidate, priority stable (distance, ID). Indicator khi trong phạm vi, action panel lấy eligibility từ domain. Chặn bấm đôi; không thay đổi tiền/thời gian chỉ vì chạm collider. UI đang mở chặn input di chuyển; back đóng modal rồi mới quay scene.

### 8.3. Hai đồng hồ

`lifeTick` là quý nguyên. `visualTime` chỉ dùng animation/ambient; chuyển sáng/chiều mang tính trình bày. Chỉ `AdvanceQuarter` làm tăng tuổi và tiến kinh tế. Bấm nhanh tối đa 4 quý, dừng tại pending choice. Trong quý, 3 AP (tùy tuổi) dùng cho hoạt động. Không cho phép thời gian tự chạy ngầm, không sử dụng wall-clock để phạt. Save vị trí khi đổi scene/thoát; nếu save vị trí bị lỗi, spawn tại entry hợp lệ mà không mất tiến trình đời người.

## 9. UI/UX — Unity-native

Chốt **uGUI + TextMeshPro** cho toàn bộ HUD/menu để phù hợp scene và workflow Editor Generator; không trộn UI Toolkit ở runtime trừ khi có ADR. UI responsive theo anchor, LayoutGroup, CanvasScaler (reference 1920×1080, scale with screen size), SafeArea fitter. Dùng font tiếng Việt có giấy phép; test dấu, xuống dòng, text scaling, 16:9/20:9/tablet, cỡ chạm thực ≥48dp. UI không chỉnh `GameState` trực tiếp.

```text
┌──────────────────────────────────────────────────────────┐
│ Avatar | An • 18 tuổi • Q2/2038   AP ●●○   Tiền ảo   ≡   │
│                                                          │
│                THẾ GIỚI 2D ISOMETRIC                      │
│       NPC, nhà cửa, cây, đường, icon tương tác             │
│                                                          │
│  Joystick                              [Tương tác]        │
│ [Nhật ký] [Nhân vật] [Quan hệ] [Nghề] [Bản đồ] [Tiến quý]  │
└──────────────────────────────────────────────────────────┘
```

| Màn hình / panel | Yêu cầu |
|---|---|
| Splash/Menu | Load progress thực, continue đúng slot, new life, cài đặt, credits |
| Tạo nhân vật | Preview ghép lớp, seed tùy chọn, xuất thân, giới thiệu AP; back không ghi save rác |
| HUD | Tuổi/quý, tiền, AP, mục tiêu, mở panel, interact, tiến quý; không che nhân vật |
| Narrative card | Ảnh hoặc icon theo nhóm, tên NPC, nội dung, 2–4 lựa chọn; chi phí và lý do khóa; focus mặc định không tự chọn |
| Hồ sơ | Chỉ số, kỹ năng, sở thích, mục tiêu; không xếp hạng giá trị con người |
| Quan hệ | Danh sách NPC, tìm theo tên, trust/closeness, lịch sử, hành động hợp lệ |
| Giáo dục/nghề | Điều kiện, tiến độ, ngành, cơ hội, dự án và lịch sử; không hiển thị nút giả |
| Tài chính | Số dư tiền ảo, thu/chi theo quý, ledger, tài sản, giải thích biến động |
| Bản đồ | Điểm đến, hoạt động, đường đi, teleport menu nếu đã mở khóa; không GPS |
| Nhật ký | Lọc theo năm/nhóm, causal links, trang chi tiết sự kiện, checkpoint |
| Settings | Ngôn ngữ, âm nhạc/SFX, rung tùy chọn, giảm chuyển động, điều khiển, save export/import |
| Summary | Tiểu sử từ dữ liệu thật, mục tiêu, kỷ niệm, đóng góp; branch save nếu hỗ trợ |

Component prefab: `LifeHud`, `LifeButton`, `LifePanel`, `SafeAreaFitter`, `StoryCardView`, `ChoiceRow`, `PortraitView`, `StatBar`, `NpcCardView`, `LocationMarker`, `TimelineEntry`, `LedgerRow`, `BusyOverlay`, `ErrorDialog`, `ConnectionBanner` (online sau). Presenter nhận snapshot readonly và command result; disable interaction khi command pending; sau lỗi lấy snapshot mới. UI async cancellation khi scene unload. Empty/error/loading state thực, không mock data production.

Onboarding: tạo life → di chuyển/chạm đích → gặp NPC → chọn một hoạt động → xem AP thay đổi → tiến quý → xem kết quả → lưu. Có skip/replay tutorial; không bắt buộc đọc dài. Tùy chọn giảm animation, âm lượng, chữ lớn; thẻ lựa chọn dùng text/icon chứ không chỉ màu. Kiểm tra TalkBack/hỗ trợ accessibility thực tế trước khi tuyên bố tương thích.

## 10. Art Bible — Modern Cozy Isometric

### 10.1. Hướng mỹ thuật

Màu ấm, không gian thân thiện, thành phố Việt Nam hư cấu, silhouette rõ khi xem trên màn hình nhỏ. Không sao chép IP hoặc asset độc quyền từ game khác. Hình ảnh ưu tiên kể chuyện và dễ nhận biết; avatar đa dạng không đánh giá ngoại hình. Palette gợi ý: nền kem #F7F2E8, chữ #253344, primary xanh #4D756D, secondary vàng #D4A75D, nhấn xanh lam #507FA7, lỗi #A64C43, đường #CDC7BB; kiểm tra contrast trước khi dùng chữ trên nền. Dark UI tùy chọn sau khi ổn định.

Typography: font hỗ trợ tiếng Việt, ví dụ Be Vietnam Pro/Noto Sans với license kiểm tra thực; đóng gói font asset TMP có ký tự tiếng Việt, thử fallback. Spacing 4/8/12/16/24/32. UI panel bo góc vừa, đường viền mềm; animation 120–240ms phản hồi, 250–350ms chuyển panel. Không dùng hiệu ứng dài khóa game.

### 10.2. Danh sách tài nguyên

| Nhóm | Slice | 1.0 mục tiêu | Quy cách |
|---|---:|---:|---|
| Ground/road/grass tiles | 12 | 40 | 64×32, tile 2:1, PNG alpha |
| Building/location | 6 | 20 | 128–512 px, pivot chân, sprite atlas |
| Interior props | 12 | 60 | bàn, ghế, kệ, cây; cùng scale |
| Character base | 3 | 6 | 4 hướng, mỗi pose căn chung canvas 64×96 |
| Hair/clothes/accessories | 6/6/3 | 16/18/8 | layer cùng anchor; test từng hướng |
| Idle/walk | 4 hướng | 4 hướng + 3 emote | idle 1–2 frame, walk 4–6 frame mỗi hướng |
| Portrait | 6 | 30 biến thể | 256×256, nền tách được |
| Story illustrations | 8 | 50 | 512×320 hoặc 768×480, không chứa chữ |
| UI icons | 18 | 80 | 64×64 PNG hoặc vector được import hợp lệ |
| Music/SFX | 1/5 | 3–5/12–15 | OGG/WAV, normalize và license |

Đây là target, không phải asset đã tạo. Có thể giảm số lượng khi playtest chứng minh đủ; không đánh đổi chất lượng nhận diện. **Code tạo scene không thay thế asset nghệ thuật**. Generator tạo tile/sprite nguyên bản tối giản để chơi; sprite tạm chỉ tính hoàn thành M1, không tính art-final. Art final có review screenshot/atlas, attribution và importer.

### 10.3. Pipeline sản xuất

1. Tạo style sheet/reference nội bộ: palette, tỉ lệ, góc isometric, ánh sáng từ trên trái, độ dày outline, pivot chân. Dùng asset gốc/được phép, không dùng ảnh search làm asset mặc định.
2. Nếu agent có image tool được cấp quyền: sinh asset theo batch nhỏ, kiểm tra consistency. Nếu không: dùng script SVG/PNG gốc, hình khối có chủ đích, hoặc bộ asset CC0/giấy phép tương thích đã xác minh. Không giả vờ đã gen ảnh hoặc tự mua.
3. Chuẩn hóa canvas, alpha thật, crop/padding, pivot, scale, tên ID; kiểm tra đường viền, hướng, sprite sheet không lẫn chữ. Không thay asset thủ công không liên quan khi chạy generator.
4. Import `TextureImporter` với Sprite type, pixels per unit thống nhất 64, compression theo target thiết bị, no mipmap nếu phù hợp, filter chọn Bilinear cho modern illustration (Point chỉ khi pixel art thống nhất). SpriteAtlas packing, kiểm tra padding tránh bleeding; không load toàn bộ atlas ở mọi scene nếu đo thấy nặng.
5. Build manifest `Assets/_Life/Art/asset-manifest.json`: id, path, category, author/source, license, attribution, createdBy, status `prototype/reviewed/final`, sha256, version, review notes. License file giữ trong repo; ghi rõ terms đối với AI-generated content. Không commit file nguồn trả phí không có quyền phân phối.
6. Tạo screenshot 3 cảnh + 3 màn hình thật ở từng milestone art; so với style guide. Không dùng screenshot mockup để báo APK chạy.

### 10.4. Prompt sinh asset (chỉ dùng khi có công cụ ảnh phù hợp)

Style prefix chung: `Original cozy modern 2D isometric life simulation, fictional Vietnamese neighborhood, warm muted colors, clean silhouettes, soft flat shading, light from upper left, consistent 2:1 isometric view, game-ready readable at small scale, no text, no watermark, no brand marks.`

| Batch | Prompt bổ sung |
|---|---|
| Tiles | `seamless individual grass, pavement, road corner tiles, exact diamond 2:1, consistent boundaries, transparent surroundings` |
| Buildings | `small fictional bookstore, school, home, office, grocery, park entrance; isolated single building, visible front and side, ground footprint consistent` |
| Character | `original age-appropriate stylized person, neutral outfit, four directional views, same proportions, same canvas and ground anchor, transparent background` |
| Portrait | `friendly illustrated character portrait, head and shoulders, neutral expression, soft flat shading, diverse fictional characters` |
| Events | `story illustration of classmates studying, community garden, job interview, creative project; single coherent scene, no text, wide composition` |

Không coi sprite sheet do AI sinh là animation đã hoạt động; cần cắt frame, căn pivot, loại frame lỗi và preview. Có thể chọn asset vector tự vẽ bằng code để tiết kiệm thời gian. Audio dùng nguồn có giấy phép hoặc giai điệu nguyên bản; không sao chép nhạc game.

## 11. Unity runtime và scene workflow

- Root `Bootstrapper` tạo services qua constructor/composition; `DontDestroyOnLoad` chỉ cho root cần sống qua scene. Không để mỗi scene tự tạo DB hoặc engine. Không dùng singleton tùy tiện cho domain.
- `SceneRouter` load async, cancellation, overlay, restore player location, release reference scene cũ. Mỗi portal có `LocationId/SpawnId`; điều hướng qua registry đã validate. Không load scene trên mỗi tick.
- `CharacterView` nhận `AppearanceDto` và pose; `Animator` blend 4 hướng/idle/walk; không ghi domain. `NpcPresenter` chọn view/pool theo location. `WorldView` đổi props, signage, trạng thái địa điểm dựa snapshot; không roll world RNG trong Update.
- `GameLoop` gửi action/choice/advance; lock một command trong thời gian commit, result có revision; event log update sau commit. UI redraw theo diff/snapshot, không polling DB mỗi frame.
- `AudioService` dùng mixer Music/SFX, giữ volume settings, fade ngắn, pause phù hợp khi background. `Application.persistentDataPath` cho save; StreamingAssets đọc qua UnityWebRequest khi Android đóng gói trong APK; catalog immutable sau import.
- Tách boot startup, simulation tick, frame update và asset load. Không dùng `Time.timeScale` làm nguồn tuổi hoặc tiền. Animation phải kết thúc được ngay khi app pause/scene unload.

## 12. Công nghệ — lựa chọn và phụ thuộc

| Lớp | Stack | Điều kiện |
|---|---|---|
| Client | Unity 6 LTS + C# | Pin patch và package versions; Android-first |
| Rendering | URP 2D, SpriteRenderer, Tilemap | Xác minh renderer asset/2D lighting; tắt effect tốn GPU mặc định |
| Input/UI | Input System, uGUI/TMP | Package compatible, action map versioned |
| Domain | Pure C# library, API tương thích Unity và server (.NET Standard 2.1 nếu phù hợp) | Không UnityEngine, MonoBehaviour, IO, network, Random.Shared |
| Data | JSON catalog + ScriptableObject cho presentation | JSON là source gameplay; SO tham chiếu sprite/audio, không nhân bản rules |
| Storage | SQLite local | Chọn plugin có license, Android ARM64/IL2CPP + desktop test; ADR và smoke test trước khi phụ thuộc |
| Pathfinding | A* tự viết trên grid | Test route hợp lệ, no path, obstacle; cache phù hợp |
| Testing | Unity Test Framework, .NET test nếu domain shared project phù hợp | EditMode, PlayMode, deterministic simulation |
| CI | GitHub Actions + GameCI | License hợp lệ, workflow pin version/SHA, secret scope tối thiểu |
| Server sau | ASP.NET Core + PostgreSQL + SignalR/REST | Pure C# reuse; không build server trước offline gate |
| Real-time sau | Netcode for GameObjects + Unity Transport, dedicated Unity server | Chỉ khi movement realtime thật sự cần; server tick/interest management |
| AI sau | Provider adapter qua server | Optional, không nhúng key APK; fallback offline |

Không bắt buộc Addressables, ECS/DOTS, Redis, Kubernetes, microservice. Chỉ thêm khi có benchmark hoặc yêu cầu thực tế. Chọn license Unity phù hợp điều kiện sử dụng ở thời điểm thực hiện. Không cố vượt qua activation hoặc chính sách license.

## 13. Kiến trúc và cấu trúc repository

Một repository duy nhất giai đoạn offline, Unity project ở root để GameCI dễ nhận diện. Tách assembly theo dependency, không làm framework quá phức tạp.

```text
LIFE/
├── LIFE_Butterfly_Effect_Master_GDD_v3_Unity.md
├── AGENT_PROMPT_LIFE_V3.md
├── README.md
├── AGENTS.md                       # Quy tắc thực thi rút gọn
├── Assets/
│   └── _Life/
│       ├── Runtime/
│       │   ├── Domain/             # Pure C#, Life.Domain.asmdef
│       │   │   ├── Model/         # Player, NPC, World, Ledger, Event
│       │   │   ├── Simulation/    # Tick, deterministic RNG, world, NPC
│       │   │   ├── Events/        # Eligibility, conditions, effects
│       │   │   ├── Economy/       # Ledger, career, education
│       │   │   └── Commands/       # Intents, results, invariants
│       │   ├── Application/       # use cases, ports, transaction boundary
│       │   ├── Infrastructure/    # SQLite, catalog, serialization
│       │   ├── UnityClient/       # bootstrap, scene, input, UI, views
│       │   └── OnlineClient/      # contracts/adapters only after M7
│       ├── Editor/                # deterministic generators, build methods
│       ├── Scenes/
│       ├── Prefabs/
│       ├── Art/                   # sprites, atlases, materials, fonts
│       ├── Audio/
│       ├── Settings/              # URP, input, build config, theme
│       └── Tests/{EditMode,PlayMode}/
├── Assets/StreamingAssets/LifeCatalog/ # JSON gameplay + schema + catalog manifest
├── Packages/{manifest.json,packages-lock.json}
├── ProjectSettings/               # commit complete Unity settings
├── scripts/                       # Windows PowerShell preflight, test, build, adb
├── docs/                          # ADRs, asset licenses, release, test evidence
├── .github/workflows/             # tests, android-build, release
└── server/                        # create only after online milestone starts
```

Use `.asmdef` explicit references; domain set `noEngineReferences` if supported. Tests can reference domain/application, editor references UnityEditor and runtime as required. Ensure no editor-only APIs enter Android builds. Shared domain sources are canonical: future server `.csproj` compiles or references the same source set rather than copying files. Cross-platform compatibility validated by running golden tests against Unity/standalone .NET; avoid API unavailable in IL2CPP and server. If choosing alternative layout, document an ADR, ensure all CI paths match.

```mermaid
flowchart TD
    UI[Unity Scenes / HUD / NPC Views] --> GW[IGameGateway]
    GW --> LOCAL[LocalGameGateway]
    LOCAL --> APP[Application Command Handler]
    APP --> CORE[Pure C# Domain / Simulation]
    APP --> PORTS[Repository and Catalog Interfaces]
    PORTS --> DB[SQLite Adapter]
    PORTS --> JSON[JSON Catalog]
    GW -. online later .-> NET[RemoteGameGateway]
    NET -. REST or SignalR .-> SERVER[ASP.NET Core Server]
    SERVER --> SHARED[Shared Domain Rules]
    SERVER --> PG[(PostgreSQL)]
```

Public contracts (illustrative, agent must implement and test; not pre-existing code):

```csharp
public interface IGameGateway {
    Task<GameSnapshot> GetSnapshotAsync(CancellationToken ct);
    Task<CommandResult> ExecuteAsync(GameCommand command, CancellationToken ct);
}
public interface ILifeSimulation {
    DomainResult Apply(GameState state, GameCommand command, IRng rng);
}
public interface ISaveStore {
    Task<SaveEnvelope> LoadAsync(string saveId, CancellationToken ct);
    Task CommitAsync(SaveEnvelope next, long expectedRevision,
                     CancellationToken ct);
}
```

Command envelope: `commandId`, `saveId`, `expectedRevision`, `type`, `payload`, `rulesetVersion`. Domain commands: `CreateLife`, `PerformActivity`, `AdvanceQuarter`, `ResolveEvent`, `PurchaseItem`, `SetGoal`, `ApplyForJob`, `CreateBranch`. Movement stays presentation-local, save position separately as non-economic state. Return typed error codes, snapshot/delta and journal effects. Reject unknown payload fields where needed; no client-provided deltas, arbitrary script execution or direct mutation by UI. Use cancellation carefully: do not cancel after irreversible commit; reload command receipt when result unknown. Local and online modes use separate IDs/repositories, UI obtains active gateway through explicit mode selection; never silently fall back to local state while online command is pending.

## 14. Local storage, migration and crash safety

### 14.1. Save design

Pilot supports 3 slots, manual named slots and autosave after every committed economic/simulation command. SQLite stores immutable snapshots plus append-only ledger/journal in a single transaction; do not implement full event sourcing as requirement. Normalized columns for ID, tick, revision, money and references; JSON for versioned nested data where justified. No secrets, no account needed. SQLite plugin selection gate: test clean install on Windows editor and Android IL2CPP ARM64; test read/write after restart; if no compatible dependency available, implement versioned JSON atomic save adapter temporarily and report SQLite as deferred, not done. Do not ship untested native plugin.

| Table | Essential fields / invariants |
|---|---|
| save_slots | save_id PK, created_at, display_name, mode=solo, schema_version, ruleset_version, catalog_version, rng_version, parent_save_id nullable |
| save_state | save_id PK/FK, revision, life_tick, world_tick, rng_state, state_json, updated_at |
| characters | save_id, character_id, role, age_at_birth reference, appearance_json, profile_json |
| relationships | save_id, source_id, target_id, trust, closeness, last_tick; unique directed edge |
| memories | save_id, memory_id, actor_id, other_id, tag, importance, source_occurrence_id |
| event_occurrences | save_id, occurrence_id, template_id, template_version, tick, choice_id, actor_snapshot, result_json |
| causal_edges | save_id, child_occurrence_id, parent_occurrence_id; parent strictly earlier in ordering |
| pending_effects | save_id, effect_id, source_occurrence_id, due_tick, expiry_tick, status, payload_json |
| money_ledger | save_id, entry_id, command_id, tick, amount_int64, reason, actor, balance_after |
| command_receipts | save_id, command_id unique, request_hash, revision_after, result_json |
| checkpoints | save_id, checkpoint_id, revision, tick, snapshot, catalog/rng version |
| achievements | save_id, achievement_id unique, unlocked_tick, source_occurrence_id |
| presentation_state | save_id, location_id, spawn_id or grid_x/y, appearance options, version |

The physical schema can consolidate character tables into `state_json` for M1 if it keeps one authoritative source and documented invariants; no divergent duplicated balances. Foreign keys enabled, schema migration sequential, bounded lengths, indexes for save/tick and due effects. Use signed 64-bit integer VND, checked arithmetic, nonnegative cash unless explicit debt system. Store date/time as integer ticks for game; UTC for metadata. No floating point for money.

### 14.2. Commit protocol

1. Load snapshot/version and receipt; duplicate same command ID + same payload returns prior result; reject changed payload.
2. Validate eligibility and all referenced entities. Compute a candidate immutable/copy-on-write next state with seeded RNG; do not alter live state yet.
3. Begin SQLite transaction; check revision and receipt again; persist state, ledger, occurrences, causal edges, pending effects, RNG state and receipt; revision +1.
4. Commit; publish UI snapshot only after success. Rollback on failure; original state remains playable. On crash after commit before UI response, reload receipt/save instead of applying again.
5. Presentation position save independent from authoritative revision, can recover to Home spawn. Save on pause best effort but do not rely on shutdown lifecycle to protect progress.

Use SQLite WAL if plugin/support and test evidence allow; consistent backup via SQLite backup API or closed/checkpointed DB, not copy live main file while WAL active. Export a versioned zip containing only save and manifest with checksums, not executable content. Import into new slot, validate size, schema, IDs, path traversal, checksum and bounds, then atomic publish; never overwrite existing save by default. Keep a previous known-good backup; restore UI must explain revision loss. Test kill process after commit, corrupt save, migration rollback, disk full, import incompatible version. Version catalog and RNG; preserve pending occurrence text and resolved choices after catalog updates. Migration backups and old-save compatibility fixtures are release gates.

## 15. Simulation execution and determinism

The simulation returns events; rendering does not drive rules. Use a tested, explicitly specified PRNG algorithm with persisted state and version (e.g. PCG32 with fixed integer operations and documented golden vectors). Do not rely on `System.Random` implementation across versions/platforms, UnityEngine.Random, system clock or unordered collection iteration. Separate streams for world, NPC, events and cosmetic generation using stable derivation (no string.GetHashCode); store all stream states. Use fixed-point or documented rounding where exact cross-platform reproduction matters. Stable sort actor IDs/effect due order. Tests compare canonical state hash, excluding wall-clock metadata/visuals.

```text
AdvanceQuarter(command):
  require pending mandatory event == none
  verify revision and prerequisites
  tick += 1
  reset AP using stage rules
  update age/stage transitions
  apply due scheduled effects in (dueTick, effectId) order
  update macro world trends (seasonal/yearly)
  collect NPC intents from stable snapshot
  resolve intents deterministically
  apply salary/support and essential expenses through ledger
  update skill/progress/relationships
  compute eligible opportunities and event candidates
  choose one main occurrence (or quiet quarter)
  update goals, achievements, summary status
  commit all records and RNG state together
```

`ResolveEvent` consumes exactly one pending choice; store applied choice and effect IDs. If choice eligibility changes, display new valid choices or deterministic fallback; don't silently auto-pick major story decisions. Action can generate pending event; if queue busy, enqueue by priority. Limit recursive effect depth and max effect count; validator rejects cyclic dependencies and invalid conditions. Fast-forward calls normal command handler per quarter, stops when pending choice/summary/error; never bypass rules. New Life uses generated seed and deterministic IDs (domain actor IDs stable within save), optional user seed. IDs must not collide across save scope; branch uses new save ID and remaps storage references consistently. Branch from a checkpoint before chosen occurrence, preserve original and RNG, record parent+divergence; only future choices differ. History in each branch remains immutable.

Benchmark and test criteria: 1000 seeded lives with randomized valid policies, each up to 320 quarters; no negative money, invalid references, unhandled choices, infinite loops or out-of-bounds stats. This is a simulation test, not real human gameplay. Verify same seed + same command sequence → same hash; differing valid choices → meaningful divergent state, not simply different display text. Include golden fixture for study friend → future opportunity, market change → career options, save/restore mid pending event. Run deterministic test in Unity EditMode and standalone server when introduced.

## 16. Antigravity — Editor Automation & build pipeline

### 16.1. Prerequisites (Windows)

User creates an empty project folder (e.g. `D:\LIFE`), copies this MD and agent prompt there, opens folder in Antigravity. Install Unity Hub from official site, choose supported Unity 6 LTS patch and include Android Build Support + Android SDK & NDK Tools + OpenJDK. Login/license activation is done through official Unity workflow and user approval. Git, GitHub repository (private initially), optional Android device with USB debugging for local development; user confirms permissions on device. No need Flutter/Android Studio separately if Unity modules work. Agent may check installed tools and explain blockers; must not bypass activation, OS policy, device permission or account security. Verify SDK paths via Unity preferences; don't hardcode a machine's user home.

`Preflight.ps1` checks `git --version`, Unity Editor path (optional `UNITY_EXE`), `ProjectSettings/ProjectVersion.txt`, installed Android module, available disk space, supported .NET tooling if needed, adb path and connected devices when authorized. Save results to `docs/evidence/`; do not dump environment secrets. If editor/license absent, report exact missing prerequisite and continue only safe work (docs, domain tests supported by available runtime); don't call a successful Unity build.

### 16.2. Generator contract

Use `UnityEditor` APIs to create actual project assets, not hand-edit complex Unity YAML. Generate scenes/prefabs/tiles through C# with deterministic paths and GUID preservation. Store authored assets separately from generated output. All generator tools idempotent, explicit scope under `Assets/_Life/Generated` or defined scene paths, write only owned assets. Manual art/user changes preserved. Use `AssetDatabase` + `PrefabUtility.SaveAsPrefabAsset` + `EditorSceneManager.SaveScene` and `EditorBuildSettings`/build profiles compatible with selected version. Mark generated objects with version/ID; validate references after import. Re-run produces no unnecessary changes. Before destructive regeneration require explicit approval and backup; no deleting unrelated files or rewriting .meta IDs. Code generation pass may need editor reload; use separate invocations rather than assuming newly written scripts instantly compile.

| Editor entry point (proposed namespace `Life.Editor`) | Output / gate |
|---|---|
| `ProjectSetup.Run` | Folders, package/settings validation, input actions, URP renderer, layers, build scenes |
| `AssetPipeline.ImportAll` | TextureImporter settings, SpriteAtlas, manifest validation, TMP glyph asset |
| `MapGenerator.GeneratePilot` | 40×40 grid, tile assets, obstacle map, portals, connectivity test |
| `PrefabGenerator.Run` | Player/NPC, interactables, tilemap objects, pooled UI prefabs |
| `SceneGenerator.Run` | Bootstrap/Menu/Creator/Neighborhood/Home wired to services and prefabs |
| `UIBuilder.Run` | Canvas, anchors, SafeArea, fonts, event panels, real bindings |
| `CatalogValidator.Run` | Schema, IDs, choices, conditions/effects, actor bindings; nonzero exit on errors |
| `ProjectValidator.Run` | Missing script/ref, enabled scenes, manifests, editor-only deps, test asset exclusions |
| `BuildAutomation.BuildAndroid` | Signed/unsigned mode explicit, BuildPipeline.BuildPlayer, output path and result checked |
| `ScreenshotHarness.Run` | Optional capture using PlayMode/render-capable environment; store actual screenshots only |

Scripts must throw or exit nonzero when compile/build/validation fails. Log action summary and paths. Build reports check `BuildResult.Succeeded` and artifact exists nonempty. `ProjectSetup` creates minimal placeholder assets only for M1 and marks prototype. UI wiring uses serialized references and validation, not `FindObjectOfType` every frame. Avoid asset generation in production app startup.

### 16.3. Commands (templates; agent implements named scripts before execution)

```powershell
# Run from project root; use actual Unity path/version from preflight
$Unity = $env:UNITY_EXE
$Project = (Get-Location).Path
& $Unity -batchmode -quit -projectPath $Project -executeMethod Life.Editor.ProjectSetup.Run -logFile "$Project\Logs\setup.log"
if ($LASTEXITCODE -ne 0) { throw 'Unity setup failed' }
& $Unity -batchmode -quit -projectPath $Project -executeMethod Life.Editor.SceneGenerator.Run -logFile "$Project\Logs\scenes.log"
if ($LASTEXITCODE -ne 0) { throw 'Scene generation failed' }
# Tests: do not pass -quit prematurely; verify XML and exit status
& $Unity -batchmode -projectPath $Project -runTests -testPlatform EditMode -testResults "$Project\Logs\editmode.xml" -logFile "$Project\Logs\editmode.log"
if ($LASTEXITCODE -ne 0) { throw 'EditMode tests failed' }
& $Unity -batchmode -projectPath $Project -runTests -testPlatform PlayMode -testResults "$Project\Logs\playmode.xml" -logFile "$Project\Logs\playmode.log"
if ($LASTEXITCODE -ne 0) { throw 'PlayMode tests failed' }
& $Unity -batchmode -quit -projectPath $Project -buildTarget Android -executeMethod Life.Editor.BuildAutomation.BuildAndroid -logFile "$Project\Logs\android.log"
if ($LASTEXITCODE -ne 0) { throw 'APK build failed' }
```

Create `Logs` and output directories first. Editor must not be open concurrently on same project (close with user approval, or use separate checkout). Use `-nographics` only where rendering not needed; capture screenshots with suitable renderer/device. Exact CLI flags and test runner syntax verify for installed version; scripts above are a contract, not executed results. No use of absolute paths committed into repo. Agent should provide `scripts/Setup.ps1`, `Test.ps1`, `Build-Android.ps1`, `Install-Android.ps1` using resolved paths, strict error handling and actual artifacts. Install only approved package on an authorized device.

## 17. GitHub Actions, GameCI and release automation

Git tracks Assets + .meta, Packages, ProjectSettings, scripts, docs and workflows. Ignore Library/, Temp/, Obj/, Logs/, UserSettings/, Builds/, credentials, local SQLite saves, APK/AAB by default. Git LFS for large binaries only when needed and approved (quota/size checked). Do not ignore .meta. Branches: main protected, feature branches, PR validation, tags `v0.1.0`, `v1.0.0`. Commit meaningful changes after checks; no force push or public visibility changes without approval. CI logs must redact secrets.

### 17.1. Workflow design

| Workflow | Trigger | Work | Output |
|---|---|---|---|
| validate.yml | pull_request + push main | catalog/schema checks, Unity EditMode/PlayMode when licensed | test XML, logs |
| android-build.yml | manual, push main if opt-in | validate/test success → GameCI Android build | APK artifact, checksum, version, build log |
| release.yml | manual approved tag | verify version/tests, signed release APK/AAB, checksum | draft GitHub Release (publish only with approval) |

Use concurrency groups to cancel superseded PR runs, not approved release builds. GitHub-hosted runner cannot magically access user's installed Unity or license; configure GameCI activation via official docs and chosen Unity license. Never pass secrets to untrusted PR/fork jobs; do not use pull_request_target to run untrusted code. Gate secrets to protected environment. If hosted CI license cannot be activated, local build is acceptable for M1; CI stays BLOCKED with instructions. Self-hosted runner only isolated/trusted private repo with user authorization; never attach to public untrusted PR.

### 17.2. Illustrative GameCI workflow

Agent verifies action inputs and exact trusted versions/commit SHAs before adding real YAML. This example is for a trusted private branch/manual build and Unity Personal activation using documented secrets; adjust to actual entitlement and policy. Runner resources and test artifacts depend on chosen versions. Do not copy license/email/password to repo. Test workflow may use separate jobs/cache; install only required packages. GameCI test-runner version and artifact output verified at implementation time.

```yaml
name: Android preview
on:
  workflow_dispatch:
permissions:
  contents: read
concurrency:
  group: android-preview-${{ github.ref }}
  cancel-in-progress: true
jobs:
  build:
    if: github.ref == 'refs/heads/main'
    runs-on: ubuntu-latest
    timeout-minutes: 60
    steps:
      - uses: actions/checkout@v4
        with:
          fetch-depth: 0
      - name: Unity tests
        uses: game-ci/unity-test-runner@v4
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
          UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}
          UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}
        with:
          projectPath: .
          testMode: all
      - name: Build Android APK
        uses: game-ci/unity-builder@v4
        env:
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
          UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}
          UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}
        with:
          projectPath: .
          targetPlatform: Android
          androidExportType: androidPackage
      - name: Verify and checksum APK
        shell: bash
        run: |
          set -euo pipefail
          find build -type f -name '*.apk' -size +0c -print0 | xargs -0 -r sha256sum > apk-checksums.txt
          test -s apk-checksums.txt
      - uses: actions/upload-artifact@v4
        with:
          name: LIFE-Android-preview
          path: |
            build/**/*.apk
            apk-checksums.txt
          if-no-files-found: error
```

Do not treat example as proven workflow. If generator output is not committed, ensure CI runs deterministic generator before Unity tests/build or commit generated scenes/prefabs with meta. Prefer commit validated generated assets so clean checkout builds. Pin actions to reviewed immutable SHA, update documented dependencies deliberately, protect release environment. Add `if: always()` test/log upload for diagnosis when paths known. CI checks build output and test failures; not only job green. Preview artifact APK may use debug/default signing; verify install and update behavior. Release signing keys owned by user, never generated and exposed by agent; store securely and backup outside repo. Do not reuse/debug key for release. AAB for store; APK for direct testing. Verify Android identifier and versionCode monotonic; don't change application ID accidentally. Play target API/requirements verify at release.

### 17.3. Device testing and distribution

Local `adb devices` with consent; choose explicit serial if more than one. `adb -s <serial> install -r <actual-apk-path>` for authorized test device with compatible signing/version; no uninstall or wipe without explicit permission. Use `adb logcat` filtered to app for crash evidence, avoid collecting unrelated private logs. Test offline after installation by disconnecting USB and network; launch, play, save, force stop/reopen, verify persistence. Verify package ID/version, screenshot and device OS/model in report. CI artifact can be downloaded and installed manually from trusted repo; GitHub Actions cannot install on arbitrary phone without a connected authorized runner/device integration. No requirement to disable platform protections. Public store publish requires user eligibility/account and explicit approval; no automatic publishing, charging or credential access. For collaborators, private/internal distribution only with consent and license compliance.

## 18. QA, hiệu năng và kiểm tra nội dung

| Nhóm | Test bắt buộc | Tiêu chí |
|---|---|---|
| Domain | Stat clamp, AP, age eligibility, money checked, relationship bounds | Không vi phạm invariant |
| Events | Filter, weight, cooldown, no candidates, missing actors, invalid choice | Có fallback hợp lệ, không crash |
| Butterfly | Hẹn effect, đến hạn, hết hạn, actor đổi bối cảnh, replay | Exactly-once về mặt state/receipt; causal link đúng |
| NPC | Goal changes, utility ties, stable order, out-of-scene simulation | Thay đổi không cần render |
| Determinism | Same seed/commands, save-resume, branch, golden vectors | Canonical hash khớp |
| Persistence | Commit rollback, process kill, disk error, migration, import, duplicate ID | Không nhân đôi tiền hoặc mất save gốc |
| Unity | Scene load, portal, sorting, collider, input, camera, back, safe area | Không missing reference, không kẹt điều khiển |
| UI | New life, continue, all panels, choices, typography, disabled state | Không nút chết; dữ liệu thật |
| Android | Install, launch offline, touch, background/resume, process kill, update | Thiết bị thật; logs và phiên bản ghi lại |
| Content | 70/255 template, age gates, vi-VN, duplicate/invalid effects | Không nội dung gây hại, không text placeholder |
| Online (sau) | Authz, duplicate, conflict, reconnect, privacy, block/report | Không cross-user access hoặc double reward |

Test pyramid: domain EditMode nhiều nhất; PlayMode cho wiring, scene/UI; device smoke test mọi bản phát hành; human playtest để đánh giá vui, dễ hiểu, nhịp độ. Không xóa test đang fail chỉ để xanh. Test fixture độc lập với production. Lưu `docs/evidence/Mx/` với commit, Unity version, lệnh, log/XML, screenshot thật, APK hash, kết quả device; status PASS/FAIL/BLOCKED/NOT RUN, không đánh đồng compile với test pass.

**Ngân sách hiệu năng mục tiêu, chưa phải benchmark:** 30 fps ổn định trên thiết bị Android tầm trung (frame budget 33.3 ms), 60 fps nếu máy đủ khỏe; 8–12 NPC visible; load menu/slice <5 s sau warm launch; tick cơ bản <150 ms p95 trên thiết bị đo; save <500 ms p95; APK preview mục tiêu dưới 150 MB, peak memory mục tiêu dưới 400 MB (điều chỉnh dựa trên profile thực). Profile CPU, GPU, GC, texture, scene transition, 100 quý liên tục. Không gọi tất cả NPC Update với AI logic nặng; pooling chỉ khi chứng minh có lợi. Cân nhắc chia tick khỏi main thread nếu thuần C# và thread-safe; Unity API chỉ ở main thread. Không hứa hiệu năng nếu chưa đo.

Playtest tối thiểu: 5–10 phút first-time onboarding, 30 phút một phiên, 3 seed khác nhau, ít nhất một full-life với fast-forward; hỏi người chơi hiểu AP không, có biết hệ quả nào do lựa chọn của mình không, bản đồ có giá trị hay chỉ tốn thời gian. Điều chỉnh trọng số, độ dài text, số AP và tần suất event qua config, không sửa hardcode. Tôn trọng quyền riêng tư: feedback tự nguyện, không analytics cá nhân mặc định.

## 19. Roadmap và milestone gates

| Milestone | Deliverable chính | Gate nghiệm thu bắt buộc |
|---|---|---|
| M0 Foundation | Unity project, dependency pins, git, asmdefs, preflight, catalog schema, tests | Editor mở không lỗi, compile sạch, test nhỏ chạy; có kế hoạch và blocker rõ |
| M1 First Playable / v0.1 | Menu, tạo life, map + home, input/camera, 3 NPC, 8–12 events, 3 AP, 4 quý, save | Cài APK thật, thực hiện một tương tác → event → save → reopen; nếu chưa có thiết bị ghi BLOCKED |
| M2 Life Simulator / v0.3 | 70 events, giáo dục, nghề, quan hệ, tài chính, các giai đoạn tuổi, summary | Hoàn thành một cuộc đời từ 6 đến 80, fast-forward, không deadlock; ledger và save test |
| M3 Butterfly & Living NPC / v0.4 | Scheduled effects, causal graph, utility AI, NPC memories, world market | Một chuỗi nhân quả dài hạn tái lập; NPC đổi trạng thái không cần scene; 1000 lives test |
| M4 City & Economy / v0.6 | 6 địa điểm, nội thất, map generation, dự án, cửa hàng, asset consistency | Mọi location có tác dụng, đi lại không kẹt; AP menu/world dùng chung command; artwork review |
| M5 Content & Polish / v0.9 | 255 template, goals, achievements, branch, biography, audio, accessibility | Content validator + editorial review; branch không phá save; 3 full playthrough seeds |
| M6 Offline 1.0 | Migration, backup, release APK/AAB, docs, icon, onboarding, device QA | Clean install/update offline, crash-free smoke, release sign được kiểm chứng, no P0/P1 bug |
| M7 Online Foundation | ASP.NET Core, shared C# rules, PostgreSQL, accounts, API, local Docker Compose | 2 client test, authz/idempotency/migrations pass; solo unaffected |
| M8 Friends Circle / v1.5 | 2–8 người, nhóm riêng, dự án cộng đồng, canned emotes | Hai thiết bị hoàn thành dự án, không double reward, block/report, reconnect |
| M9 Shared City / v2.0 | Server world season, shards pilot, NPC, community economy | Load test 20–50 simulated players/shard, staging restore drill, moderation ready |
| M10 Living Society / v3+ | Nhiều khu, realtime movement nếu cần, doanh nghiệp, thế hệ | Scale dựa benchmark, moderation và chi phí; không tự mở public |

M0–M1 ưu tiên vertical slice, không dồn 255 event hoặc backend vào trước khi có gameplay thực. Gợi ý effort tương đối: M0 1–3 buổi; M1 1–2 tuần; M2–M3 2–5 tuần; M4–M6 3–8 tuần; online là dự án mở rộng nhiều tuần/tháng. Đây là kế hoạch tham khảo cho cá nhân có agent hỗ trợ, không cam kết thời gian, không phải thời gian chạy nền của agent. Nếu scope quá lớn, giảm số location/asset trước, giữ invariant và save; điều chỉnh roadmap có ADR và không tuyên bố 1.0 khi thiếu gate. Mỗi milestone tạo release candidate riêng, changelog và demo path. Sau mỗi milestone, user chơi thử/duyệt thay đổi quan trọng; agent có thể tiếp tục việc độc lập được cho phép, không bỏ qua quyết định nhạy cảm.

## 20. AI storytelling và nội dung mở rộng (sau offline ổn định)

NPC phải thông minh bằng utility AI/FSM trước, không cần LLM. Nếu bổ sung generative AI, chỉ dùng cho văn bản tóm tắt, mô tả sự kiện theo schema và tiểu sử từ sự kiện thật. Không cho model tự sửa chỉ số, cấp tiền, chạy SQL/code, mở chat không kiểm duyệt hay tự động đưa dữ liệu cá nhân ra ngoài. Tạo server adapter optional, feature flag tắt mặc định; giới hạn chi phí, timeout, rate limit, cache, fallback local template. Người chơi biết khi sử dụng AI, không cần AI để tiếp tục. Inputs tối thiểu, fictional NPC only, không gửi contact/PII; kiểm duyệt schema, độ tuổi, điều kiện, length và text an toàn; reject invalid output. Không tạo hội thoại tình cảm nhập vai trực tiếp, nội dung gây hại hoặc hướng dẫn nguy hiểm. Nếu không đủ kiểm duyệt, chỉ dùng AI ở build-time tạo batch catalog rồi review thủ công. Content packs có manifest/schema/version/checksum, compatibility gate, migration; không tải script thực thi. Legacy mode: kế thừa cơ hội/ký ức có giới hạn, không bắt buộc người chơi tạo gia đình; có lựa chọn nhân vật được cố vấn hoặc cuộc đời mới độc lập.

## 21. Hướng dẫn chơi (tài liệu user cuối, mục tiêu 1.0)

1. Cài APK từ bản phát hành tin cậy; không cần account hay mạng cho Solo Life. Mở game, chọn New Life hoặc Continue.
2. Chọn tên hư cấu, avatar, xuất phát điểm và seed (tùy chọn). Bắt đầu ở tuổi 6 hoặc chế độ nhanh khi đã mở khóa. Tutorial dẫn đến nhà, trường và thư viện.
3. Joystick hoặc tap-to-move; nút tương tác mở hoạt động theo địa điểm. Menu location thay thế đường di chuyển. AP biểu thị số hoạt động trong quý, không phải năng lượng ngoài đời.
4. Đọc điều kiện trước khi chọn. Nút Tiến quý cập nhật tuổi, NPC, công việc, thu/chi, event và hậu quả. Khi có lựa chọn quan trọng, game dừng chờ bạn. Không có một cuộc đời hoàn hảo bắt buộc.
5. Mở nhật ký để xem vì sao một cơ hội xuất hiện, quan hệ để theo dõi bạn bè, tài chính để xem ledger. Mỗi save là một thế giới riêng.
6. Tự lưu sau command, Continue để trở lại. Export/import từ Settings nếu hỗ trợ; không xóa app trước khi sao lưu nếu muốn giữ dữ liệu. Branch tạo dòng thời gian khác, không ghi đè gốc.
7. Khi tới mốc tổng kết, xem tiểu sử và các cột mốc, chọn cuộc đời mới. Online là mode độc lập sau này, không mang tiền/kỹ năng offline sang online.

FAQ: Không cần laptop sau khi cài. Không mất AP vì thoát app. Lỗi save hiển thị recovery, không tự xóa. Khi cập nhật, cần cùng application ID và signing certificate. Report lỗi gồm version, bước tái hiện, thông báo lỗi, không gửi dữ liệu cá nhân. Credits và licenses xem trong Settings.

## 22. Phát hành, tài liệu và vận hành sản phẩm

Release candidate gồm APK signed preview/release theo loại, AAB nếu store, checksum, version/buildCode, changelog, migration notes, hướng dẫn cài, danh sách thiết bị đã test, limitations, credits/license. App icon/splash/art thật, privacy notice đúng dữ liệu app xử lý, hỗ trợ và chính sách phù hợp. Không public hoặc đăng ký tài khoản developer nếu chưa có quyền và điều kiện tuổi/giấy phép; người dùng hoặc người giám hộ phù hợp quyết định khi cần. Store policy/target SDK/fee xác minh đúng thời điểm. Không đưa dev debug menu vào release (hoặc compile-gated); không log secret. Nếu phát hiện lỗi P0 (mất save, crash boot, bảo mật) chặn release; P1 (core loop không hoàn thành) chặn release; P2 ghi known issues nếu không ảnh hưởng trải nghiệm cốt lõi. Rollback bằng bản tương thích schema, backup trước migration.

README: project purpose, exact Unity version, Android prerequisites, run in editor, automation, test, build, local save path, troubleshooting, license, roadmap. `docs/PROGRESS.md` dùng milestone/checklist/evidence; `docs/DECISIONS.md` hoặc ADR per decision; `docs/BLOCKERS.md` ghi blocker, owner, steps, workaround. `docs/PLAYER_GUIDE.md` cập nhật theo app thật. Không dùng tài liệu thiết kế để giả định tính năng đã ship.

## 23. Rủi ro và scope control

| Rủi ro | Hướng giải quyết |
|---|---|
| Agent tạo UI đẹp nhưng không có logic | Gate command/domain/receipt + device demo |
| Scope như MMO ngay từ đầu | Một khu phố, 1 người, offline trước, online feature flag |
| Asset thiếu/thay đổi style | Prototype generated, manifest, art review, không trộn asset vô tội vạ |
| SQLite IL2CPP lỗi | Early smoke, adapter abstraction, atomic JSON fallback có ghi blocker |
| Unity CI license/runner lỗi | Official activation, local build; không workaround trái phép |
| Build lâu/đắt | Manual build, cache, pin versions, quota; không tự bật dịch vụ trả phí |
| NPC/kinh tế thiếu chiều sâu | Simulated lives, human playtest, data-driven balancing |
| Save hỏng khi nâng version | Migration fixtures, atomic commit, backup, recovery |
| Multiplayer clock xung đột | lifeTick/projectRound/worldSeason tách biệt, solo save độc lập |
| Agent hết quota hoặc session | Checkpoint docs, clean git status, ghi next exact task; resume không làm lại |
| Người dùng phải thao tác nhiều | Editor automation, PowerShell, CI; chỉ yêu cầu user cho license/device/signing/review |

## 24. LIFE Online — tầm nhìn thế giới sống nhiều người chơi

### 24.1. Game sẽ trở thành gì?

LIFE Online là một xã hội giả lập có cả NPC lẫn nhân vật do người chơi điều khiển. Mỗi người có một cuộc đời riêng, nhưng có thể sinh sống trong cùng một khu phố, tham gia dự án, đóng góp cho cộng đồng, cùng xây dựng doanh nghiệp giả lập và tạo ra những thay đổi ảnh hưởng tới người khác. Đây là **shared-world life simulation**, không phải game đối kháng và cũng không phải mạng xã hội thu nhỏ dùng dữ liệu đời thực.

Ví dụ: An phát triển kỹ năng lập trình, Bình phụ trách thiết kế, Chi tổ chức dự án. Cả ba tham gia nhóm xây một thư viện số trong game. Kết quả dự án phụ thuộc vào nguồn lực, kỹ năng và các lượt đóng góp của cả ba. Nếu hoàn thành, khu phố nhận thêm cơ hội học tập, các NPC có thể sử dụng thư viện, người tham gia có nhật ký và thành tựu chung. Nếu không hoàn thành, game đưa ra hướng sửa kế hoạch hoặc kết thúc dự án công bằng; không ép ai phải đăng nhập, không làm mất tiến trình cá nhân vì người khác bận.

### 24.2. Các hình thức chơi

| Mode | Quy mô mục tiêu ban đầu | Time model | Dữ liệu |
|---|---|---|---|
| Solo Life | 1 người, nhiều NPC | Tự bấm tiến quý | Local authoritative, offline |
| Friends Circle | 2–8 người trong nhóm được phép | Cá nhân tự tiến; dự án nhóm dùng lượt riêng | Server-authoritative cho phần nhóm; hồ sơ chia sẻ giới hạn |
| Shared City | Pilot 20–50 nhân vật người chơi / shard | Lịch thế giới chung theo season; hoạt động riêng theo lượt | Server-authoritative, save online riêng |
| Living Society | Mở rộng từng shard theo benchmark | Lịch chung, dự án, kinh tế, sự kiện khu vực | Nhiều shard, có moderation và vận hành |

Các quy mô là mục tiêu kiểm thử, không phải cam kết số người online đồng thời. Friends Circle là bước nối từ offline đến multiplayer; Shared City mới là trải nghiệm cùng sống trong một thế giới. Không xây MMO realtime ở MVP.

### 24.3. Vòng lặp gameplay online

```mermaid
flowchart TD
    A[Vào thế giới được phép] --> B[Đọc snapshot nhân vật và khu phố]
    B --> C[Chọn hoạt động cá nhân hoặc dự án cộng đồng]
    C --> D[Gửi command có revision]
    D --> E[Server kiểm tra quyền và luật]
    E --> F[Transaction + domain events]
    F --> G[Cập nhật nhật ký, dự án, snapshot]
    G --> H[Thông báo trong game hoặc đồng bộ lần sau]
    H --> B
```

Người chơi có thể chơi bất đồng bộ: tham gia dự án hôm nay, người khác đóng góp ở lượt khác, kết quả cập nhật khi mở lại game. Khi có mặt cùng lúc, thay đổi trạng thái dự án có thể cập nhật qua WebSocket. Không bắt buộc mọi người online cùng giờ. Không cần voice, DM hoặc chat tự do để gameplay hợp tác hoạt động.

### 24.4. Các hệ thống xã hội và hoạt động chung

| Hệ thống | Bản đầu | Mở rộng có điều kiện |
|---|---|---|
| Hồ sơ | Alias, avatar hư cấu, nghề trong game, thành tựu được chọn | Profile customization và quyền chia sẻ chi tiết |
| Bạn chơi | Nhóm riêng được duyệt, lời mời hai chiều, chặn/thoát | Tìm nhóm theo sở thích game trong danh mục được kiểm duyệt |
| Khu phố | Bản đồ địa điểm, các dự án đang mở, NPC và người chơi có quyền hiển thị | Nhiều quận, khu vực, sự kiện thành phố |
| Hợp tác | Nhiệm vụ nhóm, mục tiêu, phân vai, contribution ledger | Doanh nghiệp hợp tác, nghiên cứu, xây công trình |
| Giao tiếp | Emote tích cực, tín hiệu và câu mẫu được duyệt | Chỉ cân nhắc văn bản tự do sau đánh giá an toàn và nguồn lực moderation; không mặc định mở |
| Kinh tế | Tiền ảo, phần thưởng do server tính, cửa hàng NPC | Chợ giao dịch hàng giả lập giới hạn; không đổi thành tiền thật |
| Cộng đồng | Sự kiện chung, bỏ phiếu cho dự án bằng cơ chế công bằng | Ngân sách cộng đồng, quy hoạch, tác động kinh tế theo mùa |
| Nhật ký | Thành tựu nhóm, sự kiện của khu phố | Tiểu sử cộng tác, causal graph có actor IDs và quyền xem |

Không tạo bảng xếp hạng theo ngoại hình, sự nổi tiếng hoặc độ giàu có bắt buộc. Thành tựu nhóm nên ghi nhận nhiều loại đóng góp. Không có cơ chế công kích, theo dõi người khác, phá hủy tài sản người chơi khác, bêu tên hoặc ép giao dịch. Người chơi có thể rời nhóm mà không mất save cá nhân; luật xử lý phần tài nguyên đã đóng góp phải được hiển thị trước.

### 24.5. Một vertical slice multiplayer cụ thể

**Dự án Vườn cộng đồng**: 2–4 người cùng đạt 12 điểm đóng góp ảo, tối đa 3 điểm mỗi người trong một vòng. Hành động có thể là thiết kế, chuẩn bị vật liệu giả lập, tổ chức hoặc chăm sóc. Server xác thực role, khả năng, ngân sách và hạn mức; hai người gửi cùng lúc vẫn chỉ ghi mỗi command một lần. Khi đạt mục tiêu, tạo một `CommunityProjectCompleted` event, cấp phần thưởng theo policy đã công bố, cập nhật `location.community_garden`, ghi nhật ký và điều kiện mở sự kiện sau. Nếu hết vòng chưa đạt, trả kết quả partial hoặc cho gia hạn bằng luật công khai, không phạt tài khoản vắng mặt. Chỉ triển khai mở rộng khi hai thiết bị thật đã cùng hoàn thành luồng này.

### 24.6. Giải quyết mâu thuẫn thời gian (quyết định thiết kế quan trọng)

Offline có `lifeTick` theo quý và người chơi bấm +1 quý tùy ý. Một thế giới dùng chung không thể để một người tua 10 năm khiến tất cả người khác cùng già đi. Vì vậy:

- **Solo Life:** `lifeTick` và `worldTick` tiến cùng nhau như chương 15; timeline branch/rewind được phép.
- **Friends Circle:** giữ đồng hồ cá nhân của từng save. Dự án nhóm chỉ biết `projectRound`, không đồng bộ tuổi hay tài sản cá nhân với người khác. Nhân vật nhóm dùng hồ sơ online riêng hoặc cosmetic được chọn. Không tự nhập tuổi, tiền, kỹ năng offline vào nhóm.
- **Shared City:** `worldSeason` do server quản lý; mỗi season là một khoảng lịch vận hành chung (ví dụ pilot 1 tuần thật, cấu hình server). Trong season có số lượt hoạt động hữu hạn theo luật game; không ép người chơi phải sử dụng hết. Tuổi và lịch nhân vật online được cập nhật theo season hoặc cột mốc chung của game, không dựa vào đồng hồ thiết bị. Chỉ số thời gian cuối cùng được quyết định qua playtest vì một đời người có thể quá dài nếu ánh xạ trực tiếp 1 season = 1 quý.
- Chế độ online không cung cấp fast-forward/rewind làm thay đổi lịch sử chung. Người chơi muốn thử tương lai khác có thể mở chế độ solo độc lập.
- Hoạt động không dùng hết không trở thành khoản nợ hay hình phạt khi người chơi nghỉ; thiết kế catch-up có giới hạn và công bằng. Không để người chơi thua do không đăng nhập mỗi ngày. Không có notification thúc ép hoặc cơ chế thời gian thật gây áp lực.
- Server dùng UTC cho scheduling, metadata và deadline; hiển thị múi giờ địa phương tùy thiết bị, nhưng luật chỉ dùng clock server. `worldSeason`, `projectRound`, `lifeTick` là ba khái niệm riêng có ID/version.

Mô hình này ưu tiên trải nghiệm casual, bảo vệ tính nhất quán. Chỉ xem xét thế giới realtime liên tục sau khi chứng minh vòng chơi bất đồng bộ đủ thú vị và có nguồn lực vận hành.

---


## 25. Kiến trúc online Unity + ASP.NET Core

**Chốt không làm online ở M0–M6.** Giữ Pure C# domain không phụ thuộc UnityEngine, repository/gateway interface và command envelope dùng chung. Khi M7, `server/Life.Server.sln`: `Life.Api` (ASP.NET Core REST/OpenAPI/SignalR), `Life.Application`, shared `Life.Domain`, `Life.Persistence` (PostgreSQL + EF Core hoặc SQL adapter có migration), `Life.Worker`, tests integration. Pin .NET LTS phù hợp lúc triển khai; shared source compile đúng profile Unity. Docker Compose chỉ cho dev/staging theo quyền người dùng. Không cần Redis/Kubernetes nếu chưa có số liệu.

```mermaid
flowchart LR
  Client[Unity Client] -->|HTTPS commands/snapshot| API[ASP.NET Core API]
  API --> Domain[Shared C# rules + auth]
  Domain --> DB[(PostgreSQL)]
  Worker[World scheduler] --> DB
  DB --> Outbox[Outbox consumer]
  Outbox --> Hub[SignalR notification]
  Hub --> Client
  Client -. movement realtime later .-> Dedicated[Unity dedicated server / NGO]
  Dedicated -. trusted service commands .-> API
```

Server quyết định AP, skill, tiền, world season, reward; client chỉ gửi intent. Save offline tuyệt đối không import tiền, skill, tuổi, inventory vào online. Có thể cho cosmetic ID đã được xác minh hoặc bắt đầu avatar online riêng; server xác thực. Online snapshots cache chỉ để đọc khi mất mạng, không commit kinh tế offline rồi tự sync. UI hiển thị reconnect/pending command, resend cùng ID, không fallback sang local gateway. REST + SignalR phù hợp dự án theo lượt; SignalR .NET Unity client phải smoke-test IL2CPP, nếu không tương thích dùng WebSocket adapter có schema rõ. Khi thật sự cần realtime, dùng Unity Netcode for GameObjects + Unity Transport trong dedicated server Unity riêng cho presence/movement, không nhầm ASP.NET Core là NGO server. Server movement kiểm tra tốc độ, bounds, collision/authorization; snapshot interpolation, interest by zone; visual movement không cấp reward trực tiếp. Kết nối dedicated server và API qua service credential riêng, TLS, request idempotency. Không cài NGO vào offline build chỉ vì roadmap.

Pilot sử dụng một ASP.NET instance, Postgres, worker; chia shard và thêm Redis/backplane chỉ khi benchmark cho thấy cần. Online rollout private trước, opt-in rõ ràng, tắt tính năng xã hội khi chưa có năng lực bảo vệ cộng đồng. Không ghép vị trí thật, không chat/voice/DM tự do mặc định. Thời gian thế giới tách rời game solo, không phạt người vắng mặt.

## 26. Online data model, API, concurrency và world engine

### 26.1. Bảng dữ liệu server

| Bảng | Cột trọng tâm | Ràng buộc / vai trò |
|---|---|---|
| accounts | account_id, status, created_at, safety_profile | ID giả danh, trạng thái tài khoản, quyền theo policy |
| sessions | session_id, account_id, expiry, revoked_at | Token được quản lý an toàn, thu hồi khi logout |
| worlds | world_id, season_index, ruleset_version, status, capacity | Shard và lịch thế giới |
| world_memberships | world_id, account_id, role, status | Unique theo world/account; quyền truy cập |
| online_characters | character_id, owner_id, world_id, alias, appearance, revision | Server quản lý chỉ số; không import từ local |
| locations | location_id, world_id, template_id, state, revision | Địa điểm giả lập, không GPS |
| world_npcs | npc_id, world_id, attributes, intent, revision | NPC và mô phỏng nền |
| relationship_edges | source_id, target_id, type, visibility | Actor IDs, quyền xem, không suy ra quan hệ đời thật |
| friend_requests | request_id, sender_id, recipient_id, status | Invite có kiểm tra consent, rate limit, block |
| blocks | blocker_id, blocked_id, created_at | Áp dụng trước query, message và matchmaking |
| projects | project_id, world_id, location_id, round, status, revision, target | State machine dự án |
| project_members | project_id, character_id, role, status | Thành viên có quyền, unique |
| contributions | contribution_id, project_id, actor_id, command_id, amount | Ledger append-only, unique command theo actor |
| wallets | wallet_id, character_id, currency, balance, revision | Tiền ảo, integer, giới hạn số dư hợp lệ |
| ledger_entries | entry_id, transaction_id, wallet_id, amount, reason | Append-only, ghi lý do, có đối soát |
| command_receipts | actor_id, command_id, request_hash, result | Unique actor/command; retry không double apply |
| world_events | event_id, world_id, sequence, type, payload, occurred_at | Sequence tăng theo world; lọc theo quyền |
| outbox | outbox_id, event_id, status, attempts | Ghi cùng transaction, publish sau commit |
| reports | report_id, reporter_id, category, status, evidence_ref | Quyền truy cập hạn chế, retention |
| moderation_actions | action_id, target_id, policy_reason, actor_role, created_at | Audit, khiếu nại, không public bêu tên |

Các bảng là thiết kế logic, cần DDL và FK/index cụ thể trong Flyway ở M8. Tách private fields khỏi public projection. Unique key cho season job `(world_id, season_index, job_type)` để không tiến mùa hai lần. Tiền ảo không quy đổi ra tiền thật và không có token đầu tư. Với pilot không mở chợ P2P; nếu sau này có, dùng server-mediated escrow/transaction có hạn mức và audit, không để client tự chuyển số dư.

### 26.2. REST API đề xuất

| Method | Endpoint | Ý nghĩa |
|---|---|---|
| GET | `/api/v1/me` | Hồ sơ người dùng hiện tại, capabilities |
| GET | `/api/v1/worlds` | Danh sách thế giới được phép vào |
| POST | `/api/v1/worlds/{worldId}/join` | Yêu cầu vào thế giới, tạo membership nếu hợp lệ |
| GET | `/api/v1/worlds/{worldId}/snapshot` | Snapshot đã lọc quyền, revision + sequence |
| GET | `/api/v1/worlds/{worldId}/updates?after=...` | Delta hoặc yêu cầu full resync |
| POST | `/api/v1/characters` | Tạo nhân vật online theo ruleset |
| GET | `/api/v1/worlds/{worldId}/projects` | Dự án có quyền xem |
| POST | `/api/v1/worlds/{worldId}/commands` | Gửi ý định tham gia, đóng góp, rời dự án, hoạt động |
| GET | `/api/v1/commands/{commandId}` | Kết quả command của chính actor |
| POST | `/api/v1/social/invites` | Lời mời theo policy |
| POST | `/api/v1/social/blocks` | Chặn tài khoản |
| POST | `/api/v1/reports` | Báo cáo nội dung/hành vi |
| DELETE | `/api/v1/me` | Quy trình xóa tài khoản theo xác nhận và chính sách dữ liệu |

Authentication: dùng dịch vụ hoặc cơ chế xác thực đã kiểm chứng, token ngắn hạn, refresh/rotation và revoke; không tự phát minh mã hóa/password protocol. Chốt provider sau khi đánh giá quyền tài khoản, chi phí, độ tuổi và chính sách. Token lưu trong secure storage của nền tảng, không lưu trong log. Không yêu cầu số điện thoại, địa chỉ, GPS hoặc thông tin thật cho hồ sơ công khai. HTTPS bắt buộc khi public; dev LAN chỉ trong môi trường thử nghiệm có kiểm soát.

```json
{
  "commandId": "example-uuid-client-generated",
  "type": "CONTRIBUTE_PROJECT",
  "expectedRevision": 12,
  "rulesetVersion": "online-pilot-1",
  "payload": {
    "projectId": "project-001",
    "actionId": "plan_layout"
  }
}
```

Ví dụ request: client không gửi `actorId` để tự nhận quyền, không gửi số tiền thưởng/điểm đóng góp mà nó muốn nhận. Server lấy actor từ session và tính kết quả theo policy.

```json
{
  "commandId": "example-uuid-client-generated",
  "status": "COMMITTED",
  "projectRevision": 13,
  "worldSequence": 481,
  "result": {
    "contributionPoints": 2,
    "journalEventId": "event-482"
  }
}
```

Lỗi có schema `code`, `messageKey`, `retryable`, `currentRevision` nếu phù hợp. Ví dụ `STALE_REVISION`, `PROJECT_FULL`, `ROUND_CLOSED`, `FORBIDDEN`, `ACCOUNT_RESTRICTED`, `RATE_LIMITED`, `RULESET_MISMATCH`, `WORLD_UNAVAILABLE`. Dùng HTTP status phù hợp; client không tự retry vô hạn. Không gửi stack trace/PII cho client. OpenAPI/schema là hợp đồng bắt buộc trước khi code network feature.

### 26.3. Transaction xử lý command

```text
1. Authenticate session; validate payload size/schema and rate limits.
2. Derive actor and verify world membership, block/visibility policies.
3. Begin DB transaction.
4. Insert/reserve command receipt with unique (actor, commandId).
   If duplicate: compare request hash, return committed receipt or retry state.
   If same ID but different request: reject.
5. Lock affected aggregate rows in a documented stable order.
6. Verify expected revision, season, permission, resources and domain invariants.
7. Calculate effects on server; write state, ledger, journal and revision.
8. Insert domain event + transactional outbox and committed receipt.
9. Commit; notify subscribers after commit only.
10. On failure: rollback state and do not issue rewards.
```

Dùng DB constraints cho balance/range/unique; xử lý lock contention, deadlock, timeout với retry giới hạn và cùng commandId. Nhiều thiết bị cùng tài khoản không được nhân đôi phần thưởng. Cross-player reward phải ghi tất cả thay đổi liên quan trong cùng transaction hoặc dùng state machine/reconciliation được kiểm thử khi vượt một transaction. Không dùng Redis lock thay DB transaction ở pilot. Không cho client chọn RNG seed để thao túng kết quả server.

### 26.4. WebSocket và reconnect

WebSocket là kênh notification, REST snapshot/updates là kênh phục hồi. Kết nối có auth, kiểm tra quyền subscription theo world/project, giới hạn tần suất, heartbeat, timeout. Payload nhỏ: `eventId`, `worldId`, `sequence`, `type`, projection đã lọc. Không broadcast thông tin riêng của một người cho toàn shard. Khi reconnect, client dùng `lastSeenSequence`; sequence mất hoặc không liên tục thì tải snapshot có cursor mới. Delta có thể giao lặp, client dedup theo event ID. At-least-once delivery là giả định; không hứa exactly-once delivery qua mạng.

### 26.5. World engine online

- Scheduler chọn season đến hạn bằng clock server; worker giành quyền xử lý qua DB transaction/lease và job receipt. Chạy lại sau crash không cộng thu nhập hay phần thưởng hai lần.
- NPC được tick theo shard/batch; dùng RNG version hóa và seed server. NPC của thế giới online do server quản lý, không phụ thuộc client nào đang mở app.
- Dự án và sự kiện cộng đồng chuyển trạng thái `OPEN → ACTIVE → COMPLETED / EXPIRED / CANCELLED`. Ghi rõ lý do, giải quyết phần đóng góp và hoàn trả nếu policy quy định.
- World state có version, macro trends, location state, season và catalog version. Không trộn lịch sử hai shard. Người chơi chỉ thấy dữ liệu có quyền đọc.
- Job dài chia batch nhỏ, theo dõi checkpoint; không khóa toàn world khi xử lý nhiều NPC. Tách job theo shard nếu benchmark yêu cầu.
- Outbox consumer retry có giới hạn, dead-letter/runbook, idempotent event processing; checkpoint backup và đối soát ledger.

---


## 27. An toàn cộng đồng, chống gian lận và vận hành online

### 27.1. Safety by design

LIFE hướng tới người chơi nhiều độ tuổi, vì vậy bản multiplayer đầu tiên chỉ hỗ trợ nhóm được phép, alias hư cấu, giao tiếp qua câu mẫu/emote được duyệt và dự án hợp tác. Không mặc định cho người lạ gửi tin nhắn riêng, chat tự do, ảnh, audio, link, thông tin liên hệ hay định vị. Không dùng tuổi nhân vật giả lập để quyết định độ tuổi người thật. Nếu có phân nhóm theo độ tuổi, triển khai theo chính sách và cơ chế age assurance phù hợp đã được kiểm tra, không suy đoán từ avatar hoặc hoạt động.

- Mặc định hồ sơ riêng tư, tối thiểu dữ liệu chia sẻ; chỉ hiển thị online status khi thực sự cần và được phép.
- Lời mời cần chấp nhận; block, mute (nếu có giao tiếp), report, rời nhóm luôn dễ tìm; block phải có hiệu lực ở cả server, search, invite, project matching, notifications.
- Không tạo tính năng ghép đôi người lạ, tình cảm giữa tài khoản, tương tác thân mật hoặc xác định người chơi ngoài đời. Nội dung quan hệ trong mode solo chỉ ở mức mô phỏng phù hợp lứa tuổi.
- Filter alias/text do người dùng nhập; quản lý abuse/spam, báo cáo, review bởi người có trách nhiệm. Tránh tự động xử phạt nặng chỉ dựa trên một tín hiệu AI; có giải thích và quy trình xem xét phù hợp.
- Không mở chat/UGC tự do nếu chưa đủ năng lực moderation, bảo vệ trẻ em, quyền riêng tư và xử lý sự cố. Có thể giữ câu mẫu vĩnh viễn nếu game vẫn vui.
- Không quảng cáo cá nhân hóa, giao dịch tiền thật, loot box, pay-to-win hoặc thiết kế ép đăng nhập. Không công khai số liệu chơi theo cách gây áp lực.
- Kiểm tra yêu cầu pháp lý, chính sách store, quyền tài khoản phát hành và dữ liệu trẻ em ở thời điểm phát hành online; tài liệu này không phải tư vấn pháp lý hay xác nhận đã đáp ứng quy định.

### 27.2. Threat model và biện pháp

| Nguy cơ | Biện pháp |
|---|---|
| Client sửa tiền/kỹ năng | Server authoritative, không chấp nhận state do client khai |
| Double tap / replay / gửi lặp | Idempotency receipt, request hash, revision, constraint |
| Truy cập hồ sơ trái phép | Authorization từng resource và projection, không tin ID từ client |
| Mạo danh / chiếm tài khoản | Xác thực đã kiểm chứng, revoke, token storage, rate limit |
| Spam lời mời | Hạn mức, invite consent, cooldown, block/report |
| WebSocket rò rỉ dữ liệu | Auth subscription, lọc projection, revoke và disconnect |
| Log chứa thông tin riêng | Log có redaction, không log token/secret hoặc toàn bộ report payload |
| Job chạy hai lần | DB job receipt, lease/transaction, reconciliation |
| Mất dữ liệu khi nâng cấp | Migration, backup/restore drill, rollout từng bước |
| Catalog/client lệch version | Compatibility gate, server ruleset authoritative, thông báo update rõ |

Chống gian lận bằng invariants và server validation, không cần kernel anti-cheat, quyền thiết bị quá mức hay thu thập danh bạ/vị trí. Admin có role riêng, quyền tối thiểu, MFA nếu hỗ trợ, audit. Không nhúng admin secret hoặc API key vào APK. Báo cáo bảo mật và hỗ trợ người chơi qua kênh phù hợp, không yêu cầu mật khẩu.

### 27.3. Vận hành, triển khai và chi phí

M7 local dev: Docker Compose chứa PostgreSQL + backend; test hai emulator/điện thoại. M8 private staging: một server nhỏ có TLS, PostgreSQL với backup, môi trường tách biệt, giới hạn nhóm thử. M9 pilot: shard nhỏ, canary/rollback, health checks, logging, metrics, quy trình sự cố và hỗ trợ. Không dùng tunnel/dev credentials làm production mặc định. Không cần Redis/Kubernetes ở quy mô nhỏ nếu số liệu chưa chứng minh.

Theo dõi: command latency P50/P95/P99, conflict/duplicate rate, DB connections, outbox backlog, job duration, WebSocket sessions, snapshot size, crash rate, moderation backlog. Mục tiêu pilot tham khảo: P95 command server < 500 ms ở tải kiểm thử, reconnect không double apply, 20–50 simulated users/shard và 10–20 kết nối đồng thời ban đầu; đo theo kịch bản và điều chỉnh. Không tuyên bố hỗ trợ hàng nghìn người khi chưa load test.

Chi phí online phụ thuộc hosting, lưu trữ, egress, backup, logging, moderation, AI nếu có. Chưa chốt giá hoặc nhà cung cấp; đo traffic và dung lượng với pilot, đặt giới hạn tài nguyên/chi phí, tránh đăng ký dịch vụ trả phí tự động khi chưa được phép. Bản offline vẫn miễn phụ thuộc server. Nếu cần AI narration online, dữ liệu đầu vào tối thiểu, không đưa nội dung báo cáo/DM/PII cho model; chỉ tạo nội dung theo schema đã duyệt.

Backup: mã hóa phù hợp, phân quyền, kiểm tra phục hồi định kỳ trong môi trường tách biệt. Mục tiêu pilot đề xuất RPO 24 giờ/RTO 4 giờ, cần điều chỉnh theo giá trị dữ liệu và nguồn lực; ghi rõ người chịu trách nhiệm. Có maintenance mode, status trong app, rollback app/backend tương thích schema; không rollback migration phá dữ liệu. Quy định retention/delete/export và hỗ trợ xóa tài khoản trước khi public; dữ liệu moderation chỉ giữ theo nhu cầu an toàn và quy định phù hợp.

---


## 28. Online roadmap chi tiết và acceptance

M7: API contract trước; identity provider hợp lệ; create online character; GET snapshot; revision/idempotency command; PostgreSQL migration/transaction; two-client auth integration; no public hosting. M8: invite consent, canned emotes, community project 12 points, ledger, reward exactly-once logical, reconnect/resync, block/report, moderation queue; hai thiết bị thật. M9: server scheduler/season, NPC batch, shard membership, economy caps, market/event snapshots; simulate duplicates/reordering, load, failover, backup restore; private staging. M10: optional realtime Unity dedicated server proof-of-concept; location interest management, movement smoothing, disconnect handling; expand shard size only from actual benchmark. Maintain separate account deletion/retention procedures and support. User approves any external hosting, spend, public visibility and release. Solo remains offline, no regression.

## 29. Hợp đồng dành cho coding agent

- Đọc file đặc tả và prompt, inspect workspace, ghi kế hoạch thực thi theo M0→M6. Không hỏi lại lựa chọn đã chốt. Nếu môi trường thiếu, ghi blocker chính xác và làm phần độc lập có thể test; không fake Unity install, license, CI, device hay test output.
- Viết code nhỏ, compile/test thường xuyên, dùng editor scripts sinh scene/prefab; không tạo ồ ạt assets rỗng, nút giả, TODO để báo completed. Không chỉ xuất kế hoạch/chat: phải tạo source thực trong workspace khi có quyền.
- Scope quyền: chỉ thư mục repo; review lệnh ngoài workspace, cài software, tải package/asset, truy cập credential, xóa file, push remote, release, device install, cloud spend. Không tắt sandbox/bảo mật, không bypass license. Không đọc secret không liên quan; secrets do user nhập ở kênh chính thức.
- Chạy validator, test, build và lưu evidence. Kiểm tra logs, test count, version, output size/hash. Không đánh dấu PASS khi skipped. Nếu thiếu device ghi NOT RUN/BLOCKED. Khi generator lỗi, sửa script rồi chạy lại, bảo toàn assets user.
- Duy trì `AGENTS.md` tóm tắt quy tắc, `docs/PROGRESS.md`, `docs/BLOCKERS.md`, `docs/DECISIONS.md`, changelog. Mỗi session kết thúc ghi last successful step, failed step, exact next command, paths, commit, remaining requirements. Resume đọc trước, không restart từ đầu hoặc ghi đè thay đổi user.
- Hoàn thành M1 trước; đề xuất người dùng test APK và duyệt art. Có thể tự tiếp tục các phần được cho phép trong phiên hiện tại; không hứa chạy nền hay tự deploy. Chỉ yêu cầu xác nhận cho thao tác cần quyền, chi phí hoặc thay đổi lớn. Online chưa triển khai cho tới khi M6 đạt gate và user quyết định bước tiếp theo.

## 30. Tài liệu kỹ thuật chính thức (đối chiếu tại thời điểm triển khai)

Các nguồn dưới đây dùng để xác minh CLI, version, license, action inputs và quyền; không phải xác nhận các lệnh mẫu đã được chạy.

- Unity CLI builds: https://docs.unity.com/en-us/engine/6000.3/manual/building-and-publishing/build-command-line
- Unity command line reference: https://docs.unity.cn/6000.3/Documentation/Manual/EditorCommandLineArguments.html
- Unity Hub/download: https://unity.com/download
- GameCI getting started: https://game.ci/docs/github/getting-started/
- GameCI activation: https://game.ci/docs/github/activation/
- GameCI builder Android options: https://game.ci/docs/github/builder/
- GameCI Android deployment: https://game.ci/docs/github/deployment/android/
- Antigravity agent settings: https://antigravity.google/docs/agent-settings/
- Antigravity permissions and guardrails: https://antigravity.google/docs/learn/verification-and-guardrails/
- Unity Netcode package overview: https://docs.unity.com/multiplayer/netcode/netcode
- Unity multiplayer dedicated server example: https://docs.unity.com/multiplayer/quickstarts/competitive-quickstart

**Kết luận:** LIFE phải là một game có thể chơi, nơi người chơi bước vào thành phố, gặp những con người có ký ức và khám phá các hệ quả của lựa chọn qua nhiều năm. Kiến trúc Unity-native, domain C# thuần và local-first là nền tảng cho trải nghiệm đó. Mở rộng online là mục tiêu dài hạn, không phải điều kiện để chơi bản đầu.
