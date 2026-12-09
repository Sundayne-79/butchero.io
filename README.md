# Butcher Hero: Idle RPG — Unity 6 Playtest Project

Project Unity 6 dựng từ **ButcherHero Unity ScriptableObject Pack** (16 JSON config → 17 ScriptableObject), cộng thêm một **bản playtest chơi được ngay** để kiểm tra số liệu cân bằng.

## Mở project
1. Cài **Unity 6 (6000.0.x LTS)** qua Unity Hub. `ProjectVersion.txt` ghi `6000.0.40f1`; bản 6000.0.x khác vẫn mở được (Hub sẽ hỏi chọn editor).
2. Unity Hub → **Add → Add project from disk** → chọn thư mục repo này.
3. Lần mở đầu Unity tự tạo `Library/`, `ProjectSettings/` mặc định và tải package `com.unity.nuget.newtonsoft-json` (đã khai báo trong `Packages/manifest.json`).

## Chơi thử (Playtest)
- Cách nhanh nhất: menu **Butcher Hero → Playtest → Play Now** (tự tạo `Assets/ButcherHeroPlaytest/Scenes/Playtest.unity`, thêm vào Build Settings, rồi Play).
- Hoặc bấm **Play** ở bất kỳ scene trống nào: `PlaytestBootstrap` tự spawn game. Tắt bằng **Butcher Hero → Playtest → Toggle Auto Start**.

Vòng chơi:
- Hero tự đánh quái của đảo hiện tại (HP/ATK lấy từ `02_islands_1_17.json`, giáp/DR từ `13_defense_combat_math.json`).
- Hạ 10 quái → gọi **Gate Boss** (HP/ATK, giới hạn thời gian = TTK chuẩn × 3). Thắng → mở đảo kế tiếp (17 đảo).
- **Souls** dùng nâng ATK / Max HP / Armor. **Chest Keys** mở rương theo bảng rơi `10_shop_gacha_drops.json` (25 cấp rương, hard pity Epic/Legendary/Divine/Mythic), item lấy từ `03_equipment_65_items.json`; trùng item = sharpen +10%.
- Khắc chế: vũ khí Cut/Pierce/Smash vs `weakness_type`/`resistance_type` của đảo theo `counter_matrix`.
- Thu nhập offline theo `15_offline_push_config.json`. Save bằng PlayerPrefs (tự lưu mỗi 10s).
- Tab **Data** hiển thị kết quả Validator và bảng số liệu đảo / benchmark hero.
- Nút tốc độ x1/x2/x5/x10 và nút cheat để test nhanh.

Hệ số riêng của playtest (giá nâng cấp, souls/kill, tỉ lệ rơi key...) nằm ở component `IdlePlaytestGame` → **Tuning** trong Inspector (scene Playtest).

## Config pipeline
| Thư mục | Nội dung |
|---|---|
| `Assets/ButcherHeroConfig/Resources/ButcherHeroJson/` | 16 JSON từ Master Sheet (nguồn sự thật) |
| `Assets/ButcherHeroConfig/Resources/ButcherHero/` | `.asset` sinh ra bởi menu **Butcher Hero → Quick Generate All Assets** |
| `Assets/ButcherHeroConfig/Scripts/Runtime/` | Data models, 17 SO, `ConfigJsonImporter`, `ConfigValidator`, `GameDatabaseLoader` |
| `Assets/ButcherHeroConfig/Scripts/Editor/` | Cửa sổ Generator (JSON → .asset, giữ GUID khi update) |
| `Assets/ButcherHeroPlaytest/` | Game playtest (IMGUI) + menu Editor |
| `Tools/ConfigHarness/` | Harness .NET kiểm tra ngoài Unity |

Runtime tìm database theo thứ tự: `Resources/ButcherHero/GameMasterDatabaseSO.asset` → nếu chưa generate thì dựng trực tiếp từ JSON trong bộ nhớ. Vì vậy có thể Play ngay mà không cần generate.

Sau khi sửa JSON: chạy lại **Quick Generate All Assets** (update-in-place, không đổi GUID) rồi **Validate Generated Assets**.

## Thay đổi so với pack gốc
- Dời `JsonConfigs/` → `Resources/ButcherHeroJson/` để build/runtime đọc được JSON; output `.asset` → `Resources/ButcherHero/`.
- Tách logic import (DTO cho `f2p_unlock_day` nullable và `unlock_map` Dictionary) sang `ConfigJsonImporter` dùng chung Editor + Runtime.
- `UnityObjectSafeContractResolver`: Newtonsoft chỉ đổ vào field public, không chạm `name`/`hideFlags` của `UnityEngine.Object`.
- Validator chuyển sang runtime (`ConfigValidator`), thêm check đủ 25 cấp rương và hero slots.
- Thêm `Packages/manifest.json` (Newtonsoft 3.2.1), `.gitignore`/`.gitattributes` chuẩn Unity.

## Kiểm tra ngoài Unity (tùy chọn)
Cần .NET 8 SDK:
```bash
dotnet run --project Tools/ConfigHarness -c Release
```
Harness import 16 JSON, báo key JSON nào không có field tương ứng, chạy Validator, quét kiểu Unity không serialize được, và cho bot chơi 3 giờ game để xem tiến độ đảo.
