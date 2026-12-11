# Hướng Dẫn Người Chơi — LIFE: The Butterfly Effect (Offline 1.0)

Chào mừng bạn đến với **Phường Nắng Mới** trong **LIFE — The Butterfly Effect**!

---

## 1. Triết lý & Nhịp chơi cốt lõi
- **Mỗi lựa chọn đều có sức nặng**: Một việc nhỏ bạn làm ở tuổi học sinh (như giúp bạn ôn bài, trồng cây xanh ở công viên hay sẻ chia công sức với đồng đội) tạo ra **Ký ức (Memory)** và **Hiệu ứng Cánh Bướm (Scheduled Effect)** có thể nảy mầm nhiều quý hoặc nhiều thập kỷ sau.
- **Hai đồng hồ tách biệt**:
  - Bạn có thể tự do đi dạo, trò chuyện và khám phá khu phố 2D Isometric mà **không bị hối thúc bởi thời gian thực**.
  - Tuổi tác, thu nhập, NPC sống và sự kiện chỉ tiến lên khi bạn bấm **`+1 Quý`** (hoặc **`+1 Năm`** để tua nhanh tối đa 4 quý — hệ thống sẽ tự dừng ngay khi có sự kiện cần bạn chọn).
- **Không có điểm số "giá trị con người"**: Bạn tự do theo đuổi tri thức, sáng tạo, tình bạn, gia đình, sự nghiệp hay cuộc sống bình an cân bằng.

---

## 2. Điều khiển trên điện thoại Android & PC
- **Di chuyển**:
  - Kéo **Cần gạt ảo (Virtual Joystick)** ở góc dưới trái, **hoặc**
  - **Chạm trực tiếp xuống nền đất (Tap-to-Move)** để nhân vật tự tìm đường tránh chướng ngại vật (A*), **hoặc** dùng phím `W/A/S/D` / phím mũi tên trên PC.
- **Tương tác**: Khi đứng gần cửa nhà, tòa nhà hoặc cư dân NPC, nút **`Tương tác / Gặp [Tên]`** ở góc dưới phải sẽ sáng lên.
- **Tất cả hành động nhanh**: Thanh dưới màn hình cho phép mở ngay **Nhật ký**, **Hồ sơ & Sổ Tài chính**, **Quan hệ & NPC sống**, **Học & Nghề**, **Cửa hàng & Dự án**, **Bản đồ**, **Hoạt động**, **`+1 Quý`** và **`+1 Năm`**.

---

## 3. Các hệ thống chính trong Offline 1.0 (`v1.0.0`)
1. **255 sự kiện tiếng Việt** trải dài từ tuổi thơ (6 tuổi) tới tuổi xế chiều (80 tuổi), kèm nút **"Vì sao sự kiện này xuất hiện?"** truy vết nhân-quả.
2. **12 Living NPC** (gia đình, bạn bè, cố vấn, hàng xóm) tự học tập, đi làm, phát triển nghề nghiệp và di chuyển theo lịch sống độc lập mỗi quý.
3. **Giáo dục & 8 Nhóm Nghề nghiệp**: Tự học, Cao đẳng nghề, Đại học (có xét học bổng 75% khi Tri thức & Kiên trì cao), Sau đại học và 8 nhóm nghề từ Kỹ thuật, Sáng tạo, Giáo dục đến Cộng đồng.
4. **Cửa hàng Tiện ích (12 vật phẩm)** & **6 Dự án cá nhân nhiều quý**: Dùng tiền ảo (VND ảo trong game) và AP để xây dựng tài sản, sở thích và dự án cộng đồng mang dấu ấn riêng.
5. **16 Thành tựu & Mục tiêu cá nhân**: Ghi nhận những dấu mốc ý nghĩa trong cuộc đời.
6. **Nhánh thời gian song song (Alternate Timeline Branching)**: Bấm **`Thành tựu`** ở góc trên phải → **`Tạo nhánh thời gian mới`** để nhân bản cuộc đời tại bất kỳ tuổi nào và thử ngã rẽ khác mà **không mất bản gốc**.
7. **Sao lưu & Khôi phục Save an toàn**: Xuất tệp backup có mã kiểm tra toàn vẹn `SHA-256` và khôi phục thành một ô lưu mới ngay từ **Danh sách bản lưu** ở Menu chính.

---

## 4. Cài đặt & Trợ năng (Accessibility)
Trong mục **Cài đặt** ở Menu chính, bạn có thể tùy chỉnh:
- **Chạm để di chuyển (Tap-to-move)**: Bật / Tắt.
- **Giảm chuyển động (Reduced Motion)**: Tắt hiệu ứng nhịp thở, bước bụi và tuần tra liên tục.
- **Nhạc nền thư giãn & Âm thanh hiệu ứng**: Bật / Tắt độc lập.
- **Chữ lớn dễ đọc (Large Text)**: Tăng kích cỡ chữ trên toàn bộ giao diện.
- **Xem lại hướng dẫn người chơi mới**: Hiển thị lại thanh gợi ý khi vào khu phố.

---

## 5. Quyền riêng tư & An toàn dữ liệu
- **100% Offline-first**: Không yêu cầu internet, không tạo tài khoản, không thu thập dữ liệu cá nhân.
- Tiền tệ trong game là **tiền ảo hoàn toàn** phục vụ mô phỏng cuộc sống.
- Dữ liệu lưu có cơ chế ghi nguyên tử (atomic write) kèm bản dự phòng `.bak` tự động khôi phục nếu máy sập nguồn đột ngột.
