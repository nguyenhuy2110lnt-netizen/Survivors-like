# Survivors-like

> Game 2D kết hợp mô phỏng nông trại và sinh tồn, phát triển bằng Unity và C#.

Người chơi chăm sóc nông trại, thu thập tài nguyên và xây dựng, sau đó bước vào đấu trường sinh tồn để chống lại các đợt quái. Hạ quái giúp nhận XP, lên cấp và chọn nâng cấp cho nhân vật hoặc vũ khí.

## Tính năng

- **Nông trại:** làm đất, gieo hạt, tưới nước, trồng và thu hoạch cây.
- **Thu thập và chế tạo:** chặt cây lấy gỗ, nhặt và quản lý vật phẩm qua hotbar.
- **Xây dựng:** đặt các cấu kiện và đồ nội thất trong nông trại bằng tài nguyên thu thập được.
- **Sinh tồn:** quái xuất hiện theo wave và truy đuổi người chơi.
- **Chiến đấu:** vũ khí tự động tấn công với các kiểu đánh và hiệu ứng khác nhau.
- **Tiến trình nhân vật:** nhận XP, lên cấp, chọn nâng cấp và mở khóa kỹ năng.
- **Chuyển đổi chế độ:** đi lại giữa nông trại và khu vực sinh tồn; dữ liệu nông trại được giữ trong phiên chơi.

## Công nghệ

- Unity **6000.3.24f1**
- C# và Unity Input System
- Unity 2D, Tilemap, Physics 2D và Universal Render Pipeline
- ScriptableObject để cấu hình nhân vật, quái, vũ khí, vật phẩm, cây trồng và công trình

## Chạy dự án

1. Cài Unity Hub và Unity Editor phiên bản **6000.3.24f1**.
2. Trong Unity Hub, chọn **Add** hoặc **Open**, rồi trỏ tới thư mục gốc của dự án.
3. Chờ Unity nhập asset và cài các package được khai báo trong `Packages/manifest.json`.
4. Mở scene `Assets/Scenes/Menu.unity` và nhấn **Play**.

Các scene chính:

- `Menu` — màn hình bắt đầu.
- `Famer` — khu vực nông trại (giữ nguyên tên scene trong dự án).
- `GamePlay` — chế độ sinh tồn và chiến đấu theo wave.

## Điều khiển cơ bản

| Thao tác | Điều khiển |
|---|---|
| Di chuyển | `W`, `A`, `S`, `D` |
| Tương tác với cửa | `E` |
| Chọn ô hotbar | Phím `1`–`8` hoặc con lăn chuột |
| Dùng công cụ / đặt công trình | Chuột trái |
| Hủy đặt công trình | Chuột phải hoặc `Esc` |
| Phá công trình | Chuột giữa |

> Một số hành động chỉ khả dụng khi chọn đúng vật phẩm hoặc đã mở khóa kỹ năng tương ứng.

## Cấu trúc mã nguồn

```text
Assets/Scripts/
├── Buildings/       # Xây dựng và tương tác nhà
├── Enemy/           # Quái, HP và quản lý wave
├── Farming/         # Đất, cây trồng và cây gỗ
├── Items/           # Vật phẩm rơi, nhặt và thả
├── Player/          # Điều khiển, trạng thái, HP và XP
├── Skills/          # Kỹ năng nông trại và mở khóa
├── Tools/           # Công cụ, hotbar và vật phẩm
├── Upgrades/        # Dữ liệu và chỉ số nâng cấp
├── UI/              # HUD, menu và giao diện chọn nâng cấp
└── Weapons/         # Vũ khí, projectile và hiệu ứng
```
