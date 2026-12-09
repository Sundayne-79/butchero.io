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
- Điều khiển: WASD/phím mũi tên, hoặc kéo joystick ở nửa dưới bên trái màn hình (chuột/cảm ứng). Lăn chuột để zoom. Hero chỉ di chuyển theo người chơi; khi quái vào tầm thì tự vung vũ khí.
- Đảo: 17 đảo low-poly có vách tầng đất, nước toon (nông/sâu, vòng bọt, lấp lánh), cây cỏ lắc theo gió, trang trí riêng mỗi đảo. Rương ẩn (model có nắp mở) đúng số `hidden_chests`, mở được +3 Keys (lưu theo save).
- Quái: lấy từ `representative_enemies` của đảo (HP/ATK thật, cooldown spawner), hình và hành vi theo archetype: Resource đứng yên, Swarm nhanh, Tank chậm, Ranged bắn đạn, Elite có đòn vùng đỏ. AI tuần tra, đuổi theo, về chỗ cũ khi bị kéo xa, hồi máu anti-cheese 5%/s sau 5s.
- Gate Boss: hạ 10 quái rồi tự đi tới **Cổng đỏ**. Boss cứ 2 đòn tung 1 đòn **vùng đỏ cảnh báo** (x`boss_telegraph_mult`) có thể né. Giới hạn thời gian theo TTK x3. Thắng thì mở đảo mới, hero to dần theo `visual_scale`.
- HUD: minimap, thanh máu, boss bar, thanh ô vũ khí khóa theo `slots.weapon.unlock_map`, bảng Nâng cấp / Rương (gacha 25 cấp + pity) / Túi đồ / Bản đồ (đi đảo) / Cài đặt (tốc độ x1-x3, cheat, reset, validator).
- Đồ họa học theo prototype web "Glutton Hook": shader toon 4 bậc + viền đen + rim light, mặt trời ấm + đèn viền tím, sương mù màu biển, vignette. Hero và quái là model riêng có animation (chạy, chém, trúng đòn, chết, ăn mừng); hero vừa chạy vừa chém (animation nửa thân trên).
- Thiếu model hoặc project chạy URP thì game tự quay về hình khối cũ (`RpgArt.Build*`).

### Art pipeline (Blender → Unity)
| Thư mục | Nội dung |
|---|---|
| `ArtSource/glutton_gltf/` | glTF gốc (Unity bỏ qua thư mục này) |
| `Tools/BlenderPipeline/convert_models.py` | Sửa + xuất FBX: chân y=0, cao 1m, gắn vũ khí vào xương tay, vùng phát sáng mắt quái xương, bản lề nắp rương, tên clip gọn |
| `Tools/BlenderPipeline/render_preview.py` | Render ảnh kiểm tra FBX |
| `Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models/` | 43 FBX + `models_manifest.json` |
| `Assets/ButcherHeroArt/Shaders/Resources/` | `ButcherHero/Toon`, `ButcherHero/Water` (Built-in RP) |
| `Assets/ButcherHeroArt/Editor/` | Import FBX: animation Legacy, không tạo material. Menu **Butcher Hero → Art → Reimport Models** |
| `Assets/ButcherHeroArt/CREDITS.md` | Ghi công (một số model CC BY 4.0, phải ghi công khi phát hành) |

Xuất lại model sau khi sửa glTF:
```bash
blender -b -P Tools/BlenderPipeline/convert_models.py -- --src ArtSource/glutton_gltf --out Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models --manifest Assets/ButcherHeroArt/Resources/ButcherHeroArt/models_manifest.json
```
Nếu model quay ngược hướng sau khi import, đặt `RpgModels.ModelYaw = 180`.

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
