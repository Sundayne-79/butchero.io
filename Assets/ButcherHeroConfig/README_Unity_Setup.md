# Butcher Hero: Idle RPG — Unity 6 ScriptableObject Generator Pack

Gói tích hợp trực tiếp vào Unity 6 để tự động chuyển toàn bộ **16 file JSON cấu hình** từ Master Sheet (18 Tabs Audited) thành **17 file `.asset` ScriptableObject** (16 Config SOs + 1 Hub `GameMasterDatabaseSO.asset`).

## Cài đặt & Tạo `.asset` trong 3 bước
1. **Cài Newtonsoft Json:** Mở *Window → Package Manager → `+` → Add package by name* → nhập `com.unity.nuget.newtonsoft-json`.
2. **Đã có sẵn trong project:** JSON nằm ở `Assets/ButcherHeroConfig/Resources/ButcherHeroJson/` (được dời từ `JsonConfigs/` để runtime đọc được khi chưa generate).
3. **Tạo toàn bộ `.asset`** (output: `Assets/ButcherHeroConfig/Resources/ButcherHero/`): Trên thanh menu Unity, bấm **`Butcher Hero → Quick Generate All Assets`** (hoặc mở cửa sổ tùy chọn tại **`Butcher Hero → Config Generator (JSON -> .asset)`**).

## Tính năng Kỹ thuật nổi bật
- **100% Unity Serializer-Safe:** Mọi kiểu dữ liệu không hỗ trợ bởi Unity Inspector (`Dictionary<string,string>` ở `unlock_map`, `int?` ở `f2p_unlock_day`) đều được Editor DTO tự động chuyển đổi sang `List<SlotUnlockEntry>` và `int` (`-1` = Paid-only) khi ghi vào `.asset`.
- **Update-in-Place (Giữ nguyên GUID):** Khi cập nhật số liệu mới từ Master Sheet, bấm Generate lại sẽ ghi đè trực tiếp lên `.asset` cũ bằng `EditorUtility.SetDirty`, **không bao giờ làm đứt tham chiếu** trên Prefab hay Scene.
- **1-Class-Per-File Standard:** Toàn bộ 17 lớp `ScriptableObject` đều đặt trong file `.cs` trùng tên 1-1 để đảm bảo Unity serialize MonoScript ổn định.
- **Tích hợp Kiểm định Tự động:** Nút **Validate Generated Assets** kiểm tra ngay trong Unity Console đủ 17 đảo, 57 rương ẩn, 65 trang bị, 15.400 bản sao Tier 15, 25 cấp rương tổng 100%, Mythic `0.50% → 5.00%` và chuẩn `130 VIP/tuần`.

## Cách sử dụng ở Runtime
Chỉ cần kéo 1 file duy nhất **`GameMasterDatabaseSO.asset`** vào GameManager / ScriptableObject Singleton của bạn:
```csharp
[SerializeField] private ButcherHero.Config.GameMasterDatabaseSO db;

void Start()
{
    var island9 = db.islands.GetIsland(9);
    float armorDR = db.defenseMath.ComputeArmorDR(effectiveArmor: 9500f, islandId: 9);
    var chestLv15 = db.shopGacha.GetChestTable(15); // Mythic = 0.005f (0.50%)
    var firebaseDefaults = db.remoteConfigDefaults.ToFirebaseDefaultsDictionary();
}
```
