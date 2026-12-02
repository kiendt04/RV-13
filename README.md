# Mẫu Vật Số 13 (RV-13)

Game 2D pixel-art, Godot 4.7 + C# (.NET 8).
Câu chuyện: nhà khoa học Đỗ Hoàng Long bị kết án oan chung thân, vượt ngục
giữa đại dịch virus zombie.

## Phiên bản đã chốt

- Godot **4.7.2** — cả đội dùng đúng một phiên bản này, không tự nâng cấp.
- .NET 8.0 (Godot.NET.Sdk/4.7.2).
- Tên assembly .NET vẫn là `First2DProject` ở Giai đoạn 0 (đổi tên sau,
  cùng lúc Phát mở Godot kiểm chứng).

## Chạy project

1. Clone repo và cài Godot 4.7.2 (bản .NET / C#).
2. Mở Godot, chọn `Import`, trỏ tới thư mục repo, mở file `project.godot`.
3. Chạy scene chính: `scenes/ui/main_menu.tscn` (menu chính của bản demo; scene khung mẫu của team nằm tại `scenes/main/main.tscn`).

## Cấu trúc thư mục

```
scenes/            Scene Godot (.tscn)
  main/            Scene chính (menu khung mẫu)
  ui/              Scene UI (main_menu, touch_controls)
  autoload/        Scene Autoload (dialogue_box, inspect_overlay, pause_menu, scene_transition)
  prologue/        5 cảnh Prologue (intro, hospital, lab, verdict, arrival)
  chapter1/..4/    Các cảnh Chương 1–4
scripts/           Code C# (.cs)
  main/            Script scene chính
  autoload/        GameState, SaveManager, AudioManager, DialogueBox, SceneTransition, InspectOverlay, PauseMenu
  systems/         Hệ thống game (DialogueData, Interactable...)
  ui/              Script UI
  prologue/, chapter1/..4/, player/
assets/
  sprites/         Sprite nhân vật, NPC, props, portraits, items
  backgrounds/     Background các cảnh
  audio/           Nhạc nền (bgm_*.wav) và hiệu ứng âm thanh (*.wav)
data/dialogues/    Dữ liệu hội thoại JSON
docs/              Tài liệu thiết kế
```

## Quy tắc làm việc

- Trước khi làm việc hay push: `git fetch origin`, kiểm tra commit mới nhất.
- Không push thẳng lên `main`. Làm trên nhánh riêng, mở Pull Request,
  1 người khác review rồi mới merge.
- Nhánh cá nhân: `phat/dev` (Phát), `chuong/dev` (Chương).
  Nhánh việc: `<tên>/<tên-việc>`, ví dụ `phat/cau-truc-repo`.
- Tài liệu thiết kế (Story Bible, kịch bản Prologue, bản nháp phong cách
  pixel) sẽ bổ sung vào `docs/` sau.

## Đội

- Sếp: tổng đạo diễn, cốt truyện, duyệt art + build.
- Phát: lập trình chính (Godot C#).
- Chương: vẽ pixel art + hỗ trợ code.

## Bản demo hiện có (Phần 1: Prologue & Chương 1–4)

- **Prologue (5 cảnh):** `intro`, `hospital`, `lab`, `verdict`, `arrival` với máy chiếu, manh mối, cắt cảnh và chuyển cảnh.
- **Chương 1 & Chương 2:** Chuỗi sự kiện tại Trấn Thiên, phòng bệnh tuyết rơi với ông Bảo và hệ thống chiến đấu cận chiến chiến thuật (né đòn `Shift`, phản công `J` / chuột trái).
- **Chương 3:** Vòng lặp 3 ca (Sáng / Chiều / Tối), 7 khu vực nhà tù, stealth tuần tra, mini-map/blueprint, kho đồ & chế tạo, bảng chỉ dẫn nhiệm vụ.
- **Chương 4:** Đêm bùng phát đại dịch, tháo chạy cùng ông Bảo và màn kết Phần 1 (`ending_part1`).
- **Hệ thống & Autoload:** `GameState`, `SaveManager`, `AudioManager`, `DialogueBox`, `SceneTransition`, `InspectOverlay`, `PauseMenu`, `TouchControls` (hỗ trợ bàn phím/chuột và cảm ứng).
- **Kiểm tra build C#:** `dotnet build First2DProject.csproj --nologo`
