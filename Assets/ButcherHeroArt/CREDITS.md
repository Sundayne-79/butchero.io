# Art credits — ButcherHeroArt

Model trong `Resources/ButcherHeroArt/Models/` được chuyển từ dự án web prototype của chủ repo (glTF trong `ArtSource/glutton_gltf/`) bằng `Tools/BlenderPipeline/convert_models.py` (Blender 4.x): chuẩn hoá kích thước, gắn vũ khí vào xương tay, đánh dấu vùng phát sáng, đặt bản lề nắp rương, xuất FBX kèm animation.

## CC0 (không bắt buộc ghi công, vẫn ghi để cảm ơn)
- **KayKit** của Kay Lousberg — https://kaylousberg.com — nhân vật `butcher`, quái xương `sk_*`, đạo cụ `p_*`, vũ khí `w_*`, cùng bộ animation (Idle, Running, Walking, 1H/2H Attack, Hit, Death, Spawn, Cheer...).

## CC BY 4.0 (BẮT BUỘC ghi công khi phát hành game)
Nguồn Sketchfab, đã giảm đa giác, tô màu phẳng (vertex color) và gắn động tác KayKit:
- “Low Poly Trees & Nature Pack (70 Props)” — **anastasita.3d** — cây, đá, bụi, nấm, hoa, cỏ (`n_*`).
- “Goblin Backstabber” (nam, nữ) — **milakpro**.
- “Goblin” — **Groccel**.
- “Rigged and animation stylized Troll” — **AlekseiPresnaykov**.
- “Bone Golem” — **mophs**.
- “Fantasy Stylized Troll” — **diegorequena**.

Các model quái `sf_*` (`sf_goblin_axe`, `sf_orc_shield`, `sf_troll_horn`, `sf_bone_golem`) lấy từ các tác phẩm CC BY 4.0 ở trên.
Giấy phép: https://creativecommons.org/licenses/by/4.0/ — khi phát hành, đưa danh sách trên vào màn hình Credits/Giới thiệu của game.

Shader `ButcherHero/Toon` và `ButcherHero/Water`, mesh đảo và nước sinh bằng code là bản tự viết.
