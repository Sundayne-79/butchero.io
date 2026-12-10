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
- **Lục địa nhiều vùng môi trường** (`WorldMap` trong `IslandProgression.cs`, mesh ở `Rpg/RpgContinent.cs`):
  - 1 vùng đất liền rộng, chia thành 17 vùng biome. Không còn đảo nổi riêng lẻ và cầu qua biển. Biển chỉ còn ở rìa ngoài lục địa.
  - Ranh giới vùng: điểm thuộc vùng k khi `|p - tâm_k| - R_k` nhỏ nhất (Voronoi có trọng số). Phần lõi bên trong vòng cũng là đất liền.
  - **Công thức xếp map** (học cấu trúc thể loại từ ảnh map mẫu: biome là khối đất ngăn bởi kênh nước, nối ở eo đất có cổng, biome đầu nằm giữa; không chép tên/nội dung):
    1. **Vùng 1 ở giữa** (biome xuất phát, có quái như mọi vùng): ngã tư của bản đồ, có cổng sang 6 vùng vành trong. Không còn quảng trường riêng.
    2. **Vành trong** = vùng 2–7, ôm quanh vùng 1. Đi từ vùng này sang vùng kia qua vùng 1. Cổng vùng 1 -> vùng k mở khi hạ Gate Boss vùng k-1.
    3. **Vành ngoài** = vùng 8–17, to dần, ôm quanh vành trong. Đường chính đi thẳng 7 -> 8 -> ... -> 17 qua cổng sau Cổng Boss. Mỗi vùng vành ngoài có thêm cổng tắt vào vùng vành trong gần nhất. Vùng 17 khép vành về vùng 8.
    4. **Quãng đường**: giữa 2 vùng đã mở bất kỳ chỉ đi qua **tối đa 2 vùng** không tính vùng 1 (ngoài -> trong -> vùng 1 -> trong -> ngoài), ở mọi giai đoạn mở khóa. Tính cả vùng 1 thì tối đa 3.
    5. **Độ to tăng dần**: bán kính khu chơi `24 + 1.1 × vùng` (vùng 1: 25 m, vùng 17: 43 m). Diện tích đất: vùng 1 ~3.3k m² -> vùng 17 ~8.7k m², tăng đều theo số vùng.
    6. **Ranh giới là kênh nước** rộng ~5 m. Chỉ ở cổng có eo đất ~10 m để đi qua.
    - Vị trí tính tự động (`WorldMap.Build`): đặt vùng 1 ở giữa và 2 vành theo tổng dây cung, nắn bằng lò xo, nới ô vùng 1 dần tới khi mọi cổng nằm đúng ranh giới chung của 2 vùng. Cùng số vùng luôn ra cùng bản đồ.
  - Mỗi **cổng** có cột, đuốc, song sắt và biển "[KHÓA]". Cổng chính mở khi hạ Gate Boss vùng N, đúng `unlockedIsland` của master sheet. Cổng tắt mở khi đã tới vùng xa hơn.
  - Mặt đất: lưới chung toàn lục địa (ghép mép khít giữa các vùng). Màu đất pha dần sang biome bên kia trong dải 7 m quanh ranh giới. Gần biển chuyển cát rồi dốc xuống nước.
  - Mỗi biome có **hoa văn địa hình riêng**: hoa đồng cỏ, vân đá hẻm núi, hồ băng nứt, gợn đụn cát, bãi cát nhiệt đới, chấm bi kẹo, đốm bào tử, khe dung nham, vũng nước tàu ma, ô mộ, gạch tàn tích, tấm thép, sân đá cuội, vết nứt máu, rêu phát sáng, gạch đỏ ma cà rồng.
  - **Vật chắn dẫn đường + trang trí thưa** (học từ map mẫu: nền đất thoáng, vật to đóng khung lối đi, ít vật nhỏ):
    1. Hàng vật to (đá/cụm cây/tường đổ theo biome, có collider) 2 bên đường mòn và lối ra cổng, cách mép đường 2.6–4 m, mỗi 6 m một cụm.
    2. Nhịp **2–3 cụm rồi 1 khoảng hở**: đường đọc rõ mà vẫn có chỗ lách ra khám phá/tìm rương.
    3. Chừa trống: bãi quái (sân đánh rộng), vòng hồi máu, Cổng Boss, rương ẩn. Thêm vài cụm thưa dọc bờ kênh/biển để đóng khung vùng.
    4. Vật nhỏ chỉ để điểm nhấn: ~4 vật / 1000 m² (trước 14), không đặt sát đường. Cỏ/hoa giảm còn ~55%.
    5. Harness kiểm: vật chắn không bịt đường tới bãi quái, Cổng Boss và các cổng (loang lưới 0.7 m).
  - Mỗi vùng giữ trang trí, quái và khắc chế riêng (xem phần quái và khắc chế bên dưới). Vào vùng mới hiện banner tên, môi trường, Yếu/Kháng.
  - Game dựng vùng đang đứng + các vùng giáp nó khi hero tới gần ranh giới (< 45 m, mỗi 0.4 s dựng tối đa 1 vùng), huỷ vùng đã xa (> 65 m). Sang vùng khác (vào sâu 3 m qua cổng) thì dời gốc toạ độ.
  - Bảng Bản đồ có sơ đồ vòng (vùng, cổng chính, cổng tắt, cổng đang khóa) và vẫn dịch chuyển nhanh tới vùng đã mở.
  - Harness kiểm: mọi cổng nằm đúng ranh giới chung, sâu trong đất; ở mọi giai đoạn mở khóa, 2 vùng đã mở bất kỳ cách nhau tối đa 2 vùng; loang theo luật đi lại thì mở hết tới được cả 17 vùng, chỉ mở vùng 1 thì không lọt ra ngoài; đường mòn/bãi/rương nằm trong ô đất của vùng.
  - Xem trước: `BH_LAYOUT_JSON=layout.json dotnet run --project Tools/ConfigHarness -c Release`, rồi `python3 Tools/ConfigHarness/plot_layout.py layout.json islands.png world.png`.
- Map mỗi đảo (`IslandProgression.cs`, dùng chung cho game 3D, bản idle và bot):
  - Xuất phát ở **Vòng Hồi Máu** cạnh cổng vào: đứng trong vòng hồi 12% máu/giây, quái không vào được.
  - Một **đường mòn** uốn lượn băng qua giữa đảo. Dọc đường là **3–6 bãi quái** xếp theo độ khó (số bãi = 3 + đảo/5).
  - **Cổng Boss** ở cuối đường, ngay trước cổng ra. Cổng tắt có lối nhánh nối vào đường mòn.
  - **Rương ẩn** giấu sát mép đảo, xa đường mòn. Vùng to dần: bán kính khu chơi 24 + 1.1 × số vùng.
- **Khắc chế theo đặc điểm quái** (07_enemies_bestiary + ma trận khắc chế 01_master_config):
  - Mỗi quái có Vũ khí quái / Yếu / Kháng riêng. Ví dụ Grass Goblin: yếu Cut (-50%), kháng Smash (+50%).
  - Sát thương = ATK × (1 − resistance) theo vũ khí đang cầm. Yếu -50% -> x1.5. Kháng +75% -> x0.25. Kẹp trong [0.1, 1.9].
  - Quái sheet chưa ghi thì lấy Yếu/Kháng của đảo. Độ mạnh lấy theo quái đại diện cùng đảo (đảo sau mạnh hơn: -50% -> -70%, +50% -> +90%). Đảo không có quái đại diện (đảo 16) dùng đảo gần nhất.
  - Số sát thương: trắng = thường, vàng = crit, đỏ = supercrit, xám = bị kháng, "KHẮC" = đánh trúng điểm yếu.
  - Trên đầu quái hiện "KHẮC x1.5" / "KHÁNG x0.5". Quái đang nhắm và Boss hiện dòng Vũ khí quái / Yếu / Kháng. Bảng nhiệm vụ gắn nhãn này cho từng bãi.
  - Gate Boss chưa có trong sheet (đảo 2, 4, 6-8, 10-16) dùng tên tự đặt trong `IslandProgression.BossName`. Sheet bổ sung dòng Gate Guardian thì tên trong sheet được dùng thay.
- Quái theo archetype của sheet, mở dần theo đảo: Resource và Swarm từ đảo 1, Bruiser và Tank từ đảo 2, Ranged từ đảo 4, Elite từ đảo 7.
  - Có quái đại diện trong `representative_enemies` thì dùng số liệu thật.
  - Archetype còn thiếu thì sinh từ công thức đảo: `mob_hp × hp_mult`, `mob_atk × atk_mult`, CD spawner `spawner_cd_sec × spawn_cd_mult`.
  - Hình và hành vi theo archetype: Resource đứng yên, Swarm nhanh, Tank chậm, Ranged bắn đạn, Elite có đòn vùng đỏ.
  - AI tuần tra, đuổi theo, về chỗ cũ khi bị kéo xa, hồi máu anti-cheese 5%/s sau 5s.
  - Souls mỗi kill tỉ lệ với HP quái. Elite rơi Key nhiều gấp 5.
- **Điều kiện mở Cổng Boss**: xong chỉ tiêu của mọi bãi trên đảo (HUD hiện từng bãi, ví dụ "Hạ 30 Canyon Stalker").
  - Đảo 2 là Deep Mines Quest của sheet: 30 Canyon Stalker, chặt 20 cây, 10 Rock Shell Golem (yếu Pierce).
  - Đảo đã hạ boss thì cổng luôn mở để farm lại.
  - HUD hiện DPS khuyến nghị (`recommended_power`) và tính năng mở khi hạ boss (`unlock_milestone`).
- Gate Boss: xong chỉ tiêu bãi rồi tự đi tới **Cổng đỏ**. Boss cứ 2 đòn tung 1 đòn **vùng đỏ cảnh báo** (x`boss_telegraph_mult`) có thể né. Giới hạn thời gian theo TTK x2. Thắng thì mở đảo mới, hero to dần theo `visual_scale`.
- HUD: minimap realtime (tâm là hero, chỉ rộng bằng khung camera đang thấy, xoay theo camera; nền là biome + nước thật của lục địa, thấy cả đường mòn và cổng vùng bên cạnh), thanh máu, boss bar, thanh ô vũ khí khóa theo `slots.weapon.unlock_map`, bảng Nâng cấp / Rương (gacha 25 cấp + pity) / Túi đồ / Bản đồ (đi đảo) / Cài đặt (tốc độ x1-x3, cheat, reset, validator).
- Đồ họa học theo prototype web "Glutton Hook": shader toon 4 bậc + viền đen + rim light, mặt trời ấm + đèn viền tím, sương mù màu biển, vignette. Hero và quái là model riêng có animation (chạy, chém, trúng đòn, chết, ăn mừng); hero vừa chạy vừa chém (animation nửa thân trên).
- Thiếu model hoặc project chạy URP thì game tự quay về hình khối cũ (`RpgArt.Build*`).
- Hướng mặt nhân vật: lúc spawn, game đo hướng mũi chân (xương foot -> toe) của rig rồi xoay model cho mũi chân chỉ đúng chiều di chuyển. Console in góc dò được cho từng model. Muốn ép tay thì đặt `RpgModels.CharacterYawOverride`.
- **Va chạm đồ vật:**
  - Cây, đá, đạo cụ, rương ẩn và cột cổng boss được gắn MeshCollider theo đúng mesh. Cỏ nhỏ không có collider.
  - Hero và quái không đi xuyên qua được, mà trượt dọc theo vật cản.
  - Vật thấp hơn 0.2 m không chặn.
  - Model import với Read/Write bật (`ButcherHeroModelPostprocessor`), để MeshCollider chạy được trong bản build.
- **Map Editor** (menu **Butcher Hero → Art → Map Editor (sắp xếp map)**): tự sắp xếp map cho từng đảo.
  1. Bấm Play, mở tool, bật "Dừng gameplay khi sửa". Quái sẽ đứng yên và save không bị ghi.
  2. Trong Scene, click chọn vật (chọn cả vật, không chỉ mesh con) rồi chỉnh:
     - W kéo, E xoay, R scale.
     - Delete xoá, Ctrl+D nhân bản.
     - Rương ẩn kéo được nhưng không xoá được.
     - Trong tool: nhập số **Vị trí / Xoay / Scale theo cả 3 trục X Y Z**. Có nút xoay ±bước, lật 180° cho từng trục, scale đều hoặc riêng từng trục, đặt lại xoay/scale, đặt sát đất. Chọn nhiều vật thì nút xoay áp cho tất cả.
  3. Thêm vật mới: chọn id trong danh sách, chỉnh chiều cao, rồi bấm "Thêm … vào giữa Scene view".
  4. Scene hiện đường mòn (vàng), bãi quái (đỏ), cổng boss (tím), vòng hồi máu (xanh). Vật chắn đường hoặc bãi có khung đỏ.
  5. Bấm **Lưu bố cục đảo N** để ghi `Assets/ButcherHeroPlaytest/Resources/ButcherHero/MapLayouts/Island_N.asset`.
  - Ô "Sang đảo" mở được cả đảo chưa mở khóa (chỉ trong phiên Play đang sửa, không ghi save).
  - Đảo có file bố cục sẽ dùng bố cục đó thay cho cây/đá/đạo cụ quanh bãi rải ngẫu nhiên.
  - Bấm "Xoá bố cục đã lưu" để quay về bố cục ngẫu nhiên.
  - Ô "Sang đảo" và các nút ◀ ▶ đổi đảo để sửa.
  - Đường mòn, vị trí bãi quái và cổng vẫn lấy từ master sheet.
- **Scale & Light Tool** (menu **Butcher Hero → Art → Scale & Light Tool**):
  - Tab **Scale từng model**: chọn đúng id (danh sách, ô lọc, hoặc click đồ vật trong Scene để tool tự nhận id). Xem chiều cao và tỉ lệ so với hero, chỉnh "Scale riêng" hoặc "Đặt theo tỉ lệ hero". Nút "So sánh với hero" dựng hero + model đó cạnh nhau kèm thước 6 m (ngoài đảo, không lưu vào scene). "Hàng tất cả model" xếp mọi model thành 1 hàng.
  - Tab **Scale theo nhóm**: đồ vật chung, cây, đá, bụi cỏ, thùng/rương, cột/tường, hero, quái.
  - Tab **Ánh sáng**: độ sáng tổng, mặt trời, ambient, đèn viền, viền sáng model, lấp lánh nước, đuốc, độ đậm bóng đổ.
  - Đang Play thì đổi là thấy ngay. Bấm **Save** để lưu `Assets/ButcherHeroPlaytest/Resources/ButcherHero/RpgScaleSettings.asset`.
  - Trong game, mục Cài đặt có 3 slider nhanh: Đồ vật, Hero, Quái.

### Art pipeline (Blender → Unity)
| Thư mục | Nội dung |
|---|---|
| `ArtSource/glutton_gltf/` | glTF gốc (Unity bỏ qua thư mục này) |
| `Tools/BlenderPipeline/convert_models.py` | Sửa + xuất FBX: chân y=0, cao 1m, gắn vũ khí vào xương tay, vùng phát sáng mắt quái xương, bản lề nắp rương, tên clip gọn |
| `Tools/BlenderPipeline/weapon_fit.py` | Đo tư thế vũ khí chuẩn (khung đầu Idle) ghi vào manifest `weaponFits`; Unity dùng để tự xoay/đặt lại vũ khí nếu import FBX lệch trục (rìu cầm ngược) |
| `Tools/BlenderPipeline/render_preview.py` | Render ảnh kiểm tra FBX |
| `Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models/` | 43 FBX + `models_manifest.json` |
| `Assets/ButcherHeroArt/Shaders/Resources/` | `ButcherHero/Toon`, `ButcherHero/Water` (Built-in RP) |
| `Assets/ButcherHeroArt/Editor/` | Import FBX: animation Legacy, không tạo material. Menu **Butcher Hero → Art → Reimport Models** |
| `Assets/ButcherHeroArt/CREDITS.md` | Ghi công (một số model CC BY 4.0, phải ghi công khi phát hành) |

Xuất lại model sau khi sửa glTF:
```bash
blender -b -P Tools/BlenderPipeline/convert_models.py -- --src ArtSource/glutton_gltf --out Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models --manifest Assets/ButcherHeroArt/Resources/ButcherHeroArt/models_manifest.json
blender -b -P Tools/BlenderPipeline/weapon_fit.py -- Assets/ButcherHeroArt/Resources/ButcherHeroArt/Models Assets/ButcherHeroArt/Resources/ButcherHeroArt/models_manifest.json
```
Hướng mặt nhân vật và vũ khí trên tay được Unity tự căn lúc spawn (xem Console `[ButcherHero]`).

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
Preview bố cục: chạy harness với `BH_LAYOUT_JSON=layout.json` rồi `python3 Tools/ConfigHarness/plot_layout.py layout.json out.png` (ảnh mẫu: `Tools/ConfigHarness/layout_preview.png`).

Harness import 16 JSON, báo key JSON nào không có field tương ứng, chạy Validator, quét kiểu Unity không serialize được, và cho bot chơi 3 giờ game để xem tiến độ đảo.

Cân pacing: tham số thứ 2 là số giờ; có thể ghi đè tuning bằng `ten=giatri`. Harness in bảng so với mốc pacing của master sheet.
```bash
dotnet run --project Tools/ConfigHarness -c Release -- Assets/ButcherHeroConfig/Resources/ButcherHeroJson 26 keyDropChance=0.08
```
Kết quả bot 26 giờ với tuning mặc định hiện tại (giờ chơi tới đảo; trong ngoặc là bot chia mục tiêu):

| Đảo | 2 | 3 | 4 | 5 | 7 | 8 | 9 | 10 | 12 | 14 | 15 | 17 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Sheet | 0.7h | 1.3h | 2h | 2.7h | 3.3h | 4h | 4.7h | 6.7h | 9.3h | 14h | 16.7h | 20h |
| Bot | 0.05h | 0.14h | 1.5h (x0.74) | 1.6h (x0.58) | 4.4h (x1.32) | 4.5h (x1.13) | 5.2h (x1.12) | 5.5h (x0.81) | 9.1h (x0.98) | 14h (x1.0) | 16.5h (x0.99) | 18.6h (x0.93) |

Bot đánh 1-1 liên tục, không tốn thời gian đi lại hay né đòn. Đảo 1–2 nhanh hơn sheet nhiều: boss đảo 1–2 chỉ cần DPS ~78–167 (`recommended_power`), hero đạt mức đó sau vài lần nâng cấp.
