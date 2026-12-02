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
3. Chạy scene chính: `scenes/main/main.tscn`.

## Cấu trúc thư mục

```
scenes/            Scene Godot (.tscn)
  main/            Scene chính (menu)
  ui/              Scene UI
scripts/           Code C# (.cs)
  main/            Script scene chính
  systems/         Hệ thống game (di chuyển, thoại, lưu/tải...)
  ui/              Script UI
assets/
  sprites/
    characters/    Sprite nhân vật
    items/         Sprite vật phẩm
  tilesets/        Tileset
  backgrounds/     Background các cảnh
  audio/
    music/         Nhạc nền
    sfx/           Hiệu ứng âm thanh
docs/              Tài liệu thiết kế (bổ sung sau)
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
