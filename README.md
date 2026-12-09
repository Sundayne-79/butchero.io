# Butcher Hero: Idle RPG — Unity 6 Playtest Project

Project Unity 6 dựng từ **ButcherHero Unity ScriptableObject Pack** (16 JSON config → 17 ScriptableObject), cộng thêm một **bản playtest chơi được ngay** để kiểm tra số liệu cân bằng.

## Mở project
1. Cài **Unity 6 (6000.0.x LTS)** qua Unity Hub. `ProjectVersion.txt` ghi `6000.0.40f1`; bản 6000.0.x khác vẫn mở được (Hub sẽ hỏi chọn editor).
2. Unity Hub → **Add → Add project from disk** → chọn thư mục repo này.
3. Lần mở đầu Unity tự tạo `Library/`, `ProjectSettings/` mặc định và tải package `com.unity.nuget.newtonsoft-json` (đã khai báo trong `Packages/manifest.json`).

## Chơi thử
- Menu **Butcher Hero → Playtest → Play Now**: tạo `Assets/ButcherHeroPlaytest/Scenes/ButcherHero3D.unity` rồi Play.
- Hoặc bấm **Play** ở scene trống: `PlaytestBootstrap` tự spawn game 3D. Tắt bằng **Butcher Hero → Playtest → Toggle Auto Start**.
- Bảng số liệu cũ (debug cân bằng): **Butcher Hero → Playtest → Balance Debug**.

### Bản 3D góc nhìn từ trên (`Scripts/Runtime/Rpg/`)
- Điều khiển: WASD/phím mũi tên, hoặc kéo joystick ở nửa dưới bên trái màn hình (chuột/cảm ứng). Lăn chuột để zoom. AUTO bật sẵn: đứng yên 1.2s thì hero tự đi đánh quái, nhặt rương ẩn và tới cổng boss.
- Đảo: 17 biome dựng bằng khối hình (placeholder), màu và vật trang trí riêng mỗi đảo. Rương ẩn đúng số `hidden_chests`, mở được +3 Keys (lưu theo save).
- Quái: lấy từ `representative_enemies` của đảo (HP/ATK thật, cooldown spawner), hình và hành vi theo archetype: Resource đứng yên, Swarm nhanh, Tank chậm, Ranged bắn đạn, Elite có đòn vùng đỏ. AI tuần tra, đuổi theo, về chỗ cũ khi bị kéo xa, hồi máu anti-cheese 5%/s sau 5s.
- Gate Boss: hạ 10 quái, tới **Cổng đỏ** (hoặc bấm ĐÁNH BOSS). Boss cứ 2 đòn tung 1 đòn **vùng đỏ cảnh báo** (x`boss_telegraph_mult`) có thể né. Giới hạn thời gian theo TTK x3. Thắng thì mở đảo mới, hero to dần theo `visual_scale`.
- HUD: minimap, thanh máu, boss bar, thanh ô vũ khí khóa theo `slots.weapon.unlock_map`, bảng Nâng cấp / Rương (gacha 25 cấp + pity) / Túi đồ / Bản đồ (đi đảo) / Cài đặt (tốc độ x1-x3, cheat, reset, validator).
- Thay art thật: sửa các hàm `Build*` trong `RpgArt.cs`.

Hệ số playtest (giá nâng cấp, souls/kill, tỉ lệ rơi key, tốc độ hồi quái...) nằm ở component `RpgGame` → **Tuning / RPG Tuning** trong Inspector.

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
