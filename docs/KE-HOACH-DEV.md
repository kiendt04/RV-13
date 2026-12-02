# KẾ HOẠCH CHO 2 DEV — MẪU VẬT SỐ 13 (RV-13)

Lập: 2026-12-02 — Dành cho Phát và Chương. Thiết kế sẽ bổ sung sau,
kế hoạch này xếp việc sao cho **không ai phải chờ thiết kế mới làm được việc**.

Repo: [kiendt04/RV-13](https://github.com/kiendt04/RV-13) (private, Godot C#)
Godot: **4.7.2** (bản .NET / C#) — cả đội dùng đúng một phiên bản này.
Ngôn ngữ: C# (.NET 8.0), tên assembly giữ `First2DProject` ở Giai đoạn 0.

## 0. Hiện trạng ngày 2026-12-02 (điểm bắt đầu)

- `main` đang ở commit `7bb6f4d`, vẫn là khung Godot trống, mọi file phẳng ở root.
- **PR #1 đang mở** (`chore/restructure-phase0` → `main`): dọn repo thành
  `scenes/`, `scripts/`, `assets/`, `docs/`; `node_2d.tscn` → `scenes/main/main.tscn`,
  `Main.cs` → `scripts/main/Main.cs`; README viết lại; tên hiển thị đổi thành RV-13.
  Chưa merge — việc đầu tiên của Phát là kiểm chứng rồi báo sếp merge.
- Nhánh cá nhân đã có: `phat/dev` (Phát, GitHub `ducphat-123`),
  `chuong/dev` (Chương, GitHub `iamxixi1012` / Hoàng Văn Chương).
  Cả hai đang có quyền Write; `main` chưa bật bảo vệ nhánh.
- Đã chốt phong cách A: side-view, sprite 32px, chân dung thoại riêng 96–128px,
  palette lạnh xanh xám (phòng bệnh / phán quyết / Trấn Thiên), ấm (phòng thí nghiệm).
- Kịch bản chi tiết Prologue “Tỉnh Dậy Trong Xiềng” đã xong (5 cảnh, 15–20 phút):
  thoại và phân cảnh có sẵn, code theo được ngay, không cần chờ thiết kế.
- Asset đã có để dùng làm **tạm (placeholder)**: sprite Long v2 PixelLab 32x48,
  background phòng bệnh 320x180, sprite Long v1 32x32/32x48.
- Chưa có (sếp bổ sung sau, dev không chờ): quyết định D1–D3 trong trang
  “Bộ Xử Lý Chuẩn Pixel Art”, cỡ sprite chuẩn 32x48 hay 32x32, cơ chế gameplay
  (4 chỉ số, vòng lặp ngày, chiến đấu), 2 hồ sơ nhân vật còn thiếu,
  checklist asset Prologue.

## 1. Nguyên tắc

1. **Không chờ thiết kế.** Việc nào làm được bằng asset tạm thì làm ngay.
   Asset thật về sau chỉ thay file, không viết lại code.
2. **Tách code khỏi art.** Mọi hệ thống (di chuyển, thoại, tương tác, lưu/tải)
   nhận asset qua đường dẫn/tham số, không hard-code kích thước hay tên file thật.
3. **Trước khi làm việc hay push: `git fetch origin`**, kiểm tra commit mới nhất.
4. **Không push thẳng `main`.** Mỗi việc làm trên nhánh riêng
   (`phat/<tên-việc>`, `chuong/<tên-việc>`), xong mở PR vào nhánh cá nhân
   của mình hoặc vào `main`, 1 người còn lại review rồi mới merge.
5. **Kẹt quá 1 ngày thì hỏi ngay** — hỏi sếp nếu kẹt thiết kế, hỏi nhau nếu kẹt kỹ thuật.
6. Họp ngắn 1 lần/tuần (15–30 phút): đã xong gì, đang kẹt gì, tuần tới làm gì.

## 2. Làn 1 — Dựng nền (tuần 1, làm ngay sau khi PR #1 merge)

| # | Việc | Người | Xong khi |
|---|---|---|---|
| 1.1 | Clone repo, cài Godot 4.7.2, mở được project, chạy được scene menu `scenes/main/main.tscn` (Play/Quit chạy) | Phát + Chương | Cả hai đều chạy được trên máy mình |
| 1.2 | Kiểm chứng PR #1 trên máy thật rồi báo sếp merge | Phát | Menu chạy đúng sau khi merge |
| 1.3 | Mỗi người checkout nhánh cá nhân của mình, push 1 commit trống để xác nhận quyền push (`phat/dev`, `chuong/dev`) | Phát, Chương | Nhánh cá nhân hoạt động |
| 1.4 | Chốt quy ước đặt tên file trong README (đã có trong PR #1): `nhanvat_ten_hanhdong.png`, `bg_ten-canh.png`, sprite sheet cắt đều khung | Phát | Cả hai dùng chung 1 quy ước |

## 3. Làn 2 — Hệ thống lõi (Phát chủ trì, Chương hỗ trợ code) — không cần thiết kế

Làm trên `phat/dev`, mỗi việc 1 nhánh + 1 PR. Dùng asset tạm (hình chữ nhật màu
hoặc sprite Long v2) — hệ thống phải chạy được trước khi có asset thật.

| # | Việc | Xong khi |
|---|---|---|
| 2.1 | **Di chuyển side-view:** Long đi trái/phải, tốc độ cố định, va chạm tường/nền (dùng tile tạm) | Nhân vật đi được, không xuyên tường |
| 2.2 | **Tương tác:** đứng gần vật thể → hiện gợi ý → bấm phím tương tác → chạy hành động | Tương tác được với 1 vật thể tạm |
| 2.3 | **Hộp thoại + lựa chọn:** hiện tên nhân vật, gõ chữ từng chữ, 2–3 lựa chọn thoại, chọn xong rẽ nhánh | Chạy được 1 đoạn thoại mẫu có lựa chọn |
| 2.4 | **Quản lý cảnh (Scene Manager):** chuyển cảnh có hiệu ứng trắng xóa/rung nhẹ, giữ trạng thái nhân vật | Chuyển được giữa 2 cảnh tạm |
| 2.5 | **Lưu/tải:** lưu vị trí, cảnh hiện tại, các lựa chọn thoại đã chọn; tải lại đúng trạng thái | Lưu rồi thoát game, mở lại đúng chỗ cũ |
| 2.6 | **Âm thanh:** Audio Manager phát nhạc nền + hiệu ứng (bước chân, tiếng còi, tiếng còng) theo sự kiện | Có tiếng ở mọi hành động chính, không cảnh nào câm |
| 2.7 | **Menu + HUD:** menu chính (Play/Quit đã có), HUD tạm hiện tên cảnh | Menu và HUD chạy ổn định |

## 4. Làn 3 — Art pipeline + asset tạm (Chương chủ trì) — chuẩn bị, chưa vẽ hàng loạt

Làm trên `chuong/dev`. **Tuyệt đối không vẽ hàng loạt trước khi sếp chốt cỡ chuẩn.**

| # | Việc | Xong khi |
|---|---|---|
| 3.1 | Chuẩn bị pipeline xuất art: thư mục `assets/` theo đúng cây PR #1, quy trình PixelLab → PNG 32x48 → kiểm tra số màu (8–16 màu/sprite) | Xuất được 1 sprite mẫu đúng quy trình |
| 3.2 | Vẽ **tileset tạm** cho 2 phòng (phòng bệnh, hành lang) bằng hình khối/palette lạnh — chỉ để code có nền mà test | Code dựng được cảnh phòng bệnh bằng tileset tạm |
| 3.3 | Vẽ **background tạm** cho 5 cảnh Prologue (phác bằng palette đã chốt, chưa cần chi tiết) | 5 cảnh đều có nền để test |
| 3.4 | Chuẩn bị **chân dung thoại tạm** (khung 96–128px, mặt Long/Ngân/Điều tra viên/Đại phác nhanh) | Hệ thống thoại hiện được mặt tạm |
| 3.5 | Hỗ trợ Phát code Làn 2 khi art tạm đã xong | Code Làn 2 không bị nghẽn vì thiếu art |

## 5. Làn 4 — Dựng 5 cảnh Prologue bằng asset tạm (cả hai, sau Làn 2 + 3)

Kịch bản đã có sẵn trong `KICH-BAN-MO-DAU.md` — dựng theo đúng phân cảnh và thoại
đó, thay asset thật sau. Phát dựng cảnh, Chương đưa asset tạm + kiểm tra hình.

| # | Cảnh | Việc chính | Xong khi |
|---|---|---|---|
| 4.1 | Cảnh 0 — Màn hình đen | Âm thanh theo thứ tự (máy sinh tồn, còi, giọng “Long... đừng—”, tiếng còng), chữ “HÀ NỘI — NĂM 2210” gõ từng chữ | Chạy đúng ~1 phút |
| 4.2 | Cảnh 1 — Phòng bệnh | Long trên giường, 4 điểm tương tác (còng tay, hologram, cửa sổ, bàn đầu giường), thoại điều tra viên + 3 lựa chọn | Chơi trọn Cảnh 1 (~5 phút) |
| 4.3 | Cảnh 2 — Hồi tưởng phòng thí nghiệm | Đi quanh phòng, tương tác lồng chuột / hồ sơ vật chủ / khay 13 mẫu, thoại Quân (chỉ qua vai) | Tutorial di chuyển + tương tác chạy được |
| 4.4 | Cảnh 3 — Phán quyết | Montage cắt cảnh + giọng thẩm phán + Ngân hét ở hành lang + cận cảnh nhẫn | Cắt cảnh chạy đúng nhịp |
| 4.5 | Cảnh 4 — Đến Trấn Thiên | Xe áp giải, cổng mở, quy trình tiếp nhận (nhẫn bị thu), hành lang, gặp Đại, chữ “CHƯƠNG 1 — BA THÁNG Ở ĐÁY VỰC” | Chơi trọn Cảnh 4, kết Prologue đúng |

## 6. Làn 5 — Thay asset thật khi thiết kế về (sau này, sếp bổ sung)

| # | Việc | Người | Cần sếp chốt trước |
|---|---|---|---|
| 5.1 | Thay toàn bộ asset tạm bằng sprite/background/chân dung thật | Chương (+ Phát hỗ trợ thay file) | D1–D3, cỡ sprite chuẩn |
| 5.2 | Áp dụng cài đặt pixel chuẩn vào `project.godot`: viewport 320x180, filter Nearest, stretch integer | Phát | D1–D3 (đừng làm trước, scene menu hiện đặt theo tọa độ màn hình lớn) |
| 5.3 | Cân chỉnh tỉ lệ nhân vật/bối cảnh theo số đo đã chốt | Phát + Chương | D1 |
| 5.4 | Vẽ sprite sheet Long đầy đủ (đi, chạy, leo, đánh, ngã/đứng dậy) + nhân vật phụ Prologue | Chương | Cỡ chuẩn, checklist asset |
| 5.5 | Lập trình cơ chế gameplay Chương 1 (4 chỉ số, vòng lặp ngày, 3 phe, nhiệm vụ) | Phát | Cơ chế gameplay (sếp viết) |

## 7. Các mốc kiểm tra

| Mốc | Nội dung | Điều kiện đạt |
|---|---|---|
| **M0 — Nền xong** | Làn 1 hoàn tất | PR #1 đã merge, cả hai chạy được project, nhánh cá nhân hoạt động |
| **M1 — Lõi chạy được** | Làn 2 + 3 hoàn tất | Đi/tương tác/thoại/chuyển cảnh/lưu-tải chạy được bằng asset tạm |
| **M2 — Prologue chơi được** | Làn 4 hoàn tất | Chơi được Prologue từ đầu đến cuối bằng asset tạm, không lỗi chặn |
| **M3 — Prologue bản thật** | Làn 5 hoàn tất | Asset thật đã thay hết, tỉ lệ + cài đặt pixel đúng chuẩn đã chốt |

## 8. Cần sếp chốt sau (dev không chờ các mục này)

- [ ] D1–D3 trong “Bộ Xử Lý Chuẩn Pixel Art” (tỉ lệ Long/giường, cách xử lý nền).
- [ ] Cỡ sprite chuẩn: 32x48 hay 32x32.
- [ ] Cơ chế gameplay: 4 chỉ số là gì, vòng lặp theo ngày, hệ thống chiến đấu.
- [ ] 2 hồ sơ nhân vật còn thiếu: nạn nhân trung tâm, nữ phi hành gia vật chủ đầu tiên.
- [ ] Checklist asset Prologue (danh sách cảnh + nhân vật + item cần vẽ).
- [ ] Bật bảo vệ nhánh `main` (Settings → Branches → Require PR + 1 approval).
- [ ] Đưa Story Bible + kịch bản Prologue + bản nháp phong cách pixel vào `docs/` trong repo.

## 9. Rủi ro cần đề phòng

- **Lệch phiên bản Godot:** chốt 4.7.2, không ai tự nâng cấp; sửa scene thì báo trước.
- **Vẽ hàng loạt trước khi chốt cỡ chuẩn:** chỉ vẽ tạm, vẽ thật sau bước 5.1.
- **Kịch bản đổi giữa chừng:** mọi thay đổi cốt truyện qua sếp và ghi vào Story Bible trước.
- **1 người kẹt, cả đội chờ:** Làn 2 và Làn 3 làm song song, không chờ nhau — code
  dùng asset tạm, art làm pipeline trước.
- **PR #1 chưa merge:** đừng code lên `main` cũ — chờ merge xong rồi mới bắt đầu Làn 1.

## Nguồn

- `KE-HOACH-CHI-TIET.md` — kế hoạch tổng (5 giai đoạn, từ dựng nền tới phát hành Phần 1).
- `TASKS.md` — danh sách việc theo bước thiết kế/vẽ/xuất file.
- `STORY-BIBLE.md`, `KICH-BAN-MO-DAU.md`, `PHONG-CACH-PIXEL-DRAFT.md`.
- `HUONG-DAN-PHAN-QUYEN-COLLAB.md` — phân quyền GitHub + nhánh cá nhân.
