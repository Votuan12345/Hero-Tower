# Item trên Map theo skin (prefab riêng) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Khi chọn skin, item vũ khí/giáp trên Map spawn prefab item của skin (field `mapItemPrefab` trên đồ của skin), pool prefab skin được dọn khi đổi hero.

**Architecture:** `HeroLoadout` (C# thuần) resolve item gốc → đồ skin → `mapItemPrefab`. `LevelLoader` truyền prefab đó vào `EntitySpawner.SpawnItem` như `prefabOverride`; spawner/pool không biết hero, chỉ nhận prefab + cờ nhóm pool skin. `LevelLoader` dọn nhóm pool skin khi `HeroId` đổi.

**Tech Stack:** Unity 6000.0.73f1, C#, NUnit EditMode, Unity CLI (`unity recompile`, `unity command run_tests`).

**Spec:** `docs/superpowers/specs/2026-12-04-skin-map-item-prefab-design.md`

## Global Constraints

- Nguyên tắc: `C:\Users\VoTuan\.claude\principles\code-architecture-principles.md` (Gameplay không biết UI, không public setter mới trên data runtime, comment tối thiểu, targeted edit).
- **Không `git add` / `git commit`** — user tự commit. Bước "commit" = báo file đã sửa.
- Không Addressable cho prefab item skin. Màn Win / `ItemUnlockDatabase` không đổi.
- Hero gốc / skin không gán `mapItemPrefab` → hành vi y như hiện tại.
- `run_tests` CLI có thể save `Main.unity` đang dirty → kiểm tra / hỏi user trước khi chạy (memory `run-tests-saves-scene`).

## Review Focus

- Skin gán prefab **không có `ItemEntity`** → phải fallback prefab gốc (không spawn null làm mất item). Test ở Task 1 (validate) + guard ở Task 2.
- Cùng hero chơi nhiều level → pool skin **không** bị dọn (không Instantiate lại mỗi level). Kiểm tra ở Task 3 (so `HeroId` trước/sau).
- Đổi hero (Chrono → gốc → Chrono) → pool skin dọn đúng lúc, không cảnh báo "Clearing pool while … active" (dọn sau khi release entity của level cũ). Task 3.
- Item không phải đồ (Buff/DeBuff/Multiplier/Key) và item God đặt trên map → prefab gốc. Test Task 1.
- Entity khác (coin, decor, door…) sau khi sửa `GetEntity` vẫn lấy đúng prefab cũ (`data.prefab`). Task 2 — review diff + Play test.

---

### Task 1: Data field + `HeroLoadout.ResolveMapItemPrefab`

**Files:**
- Modify: `Assets/_Game/Scripts/Data/SO/Entity/WeaponDataSO.cs` (cạnh `mapSprite`, dòng ~29)
- Modify: `Assets/_Game/Scripts/Data/SO/Entity/SkinDataSO.cs` (cạnh `mapSprite`, dòng ~18)
- Modify: `Assets/_Game/Scripts/Gameplay/Hero/HeroLoadout.cs`
- Test: `Assets/_Game/Scripts/ToolEditor/Editor/Tests/Hero/HeroLoadoutTests.cs`

**Interfaces:**
- Produces: `public GameObject mapItemPrefab;` trên `WeaponDataSO` và `SkinDataSO` (tooltip: "Prefab item trên map khi hero dùng đồ này. Trống = prefab item gốc. Phải có ItemEntity.").
- Produces: `public string HeroId { get; }` trên `HeroLoadout` (Identity → `null`).
- Produces: `public GameObject ResolveMapItemPrefab(ItemDataSO item)` trên `HeroLoadout`.

- [ ] **Step 1: Viết test fail** (thêm helper `GameObject ItemPrefab(string name, bool withItemEntity = true)` tạo GameObject, `AddComponent<ItemEntity>()` nếu cần, add vào `_created`; helper `ItemDataSO Item(WeaponDataSO w = null, SkinDataSO s = null)`).

```csharp
[Test] public void ResolveMapItemPrefab_WeaponTiersToOneSkinWeapon_AllReturnSkinPrefab()
// Sword_1/2/3 → cùng Hero_Sword có mapItemPrefab = P → cả 3 item trả AreSame(P)
[Test] public void ResolveMapItemPrefab_Skin_ReturnsSkinPrefab()
[Test] public void ResolveMapItemPrefab_FieldEmpty_ReturnsNull()
[Test] public void ResolveMapItemPrefab_NotInTable_ReturnsNull()      // dùng HeroLoadout.From(hero, logMissing:false)
[Test] public void ResolveMapItemPrefab_NonEquipmentItem_ReturnsNull() // ItemDataSO không weapon/skin
[Test] public void ResolveMapItemPrefab_Identity_ReturnsNull()
[Test] public void ResolveMapItemPrefab_PrefabWithoutItemEntity_ReturnsNull()
[Test] public void HeroId_FromHero_ReturnsHeroId_IdentityNull()
```

- [ ] **Step 2: Chạy test, xác nhận FAIL (compile error vì chưa có API)**

Run: `unity recompile --project-path "G:/Project Unity/Hero Tower"` → lỗi CS thiếu `mapItemPrefab` / `ResolveMapItemPrefab`.

- [ ] **Step 3: Implement**

`ResolveMapItemPrefab`: weapon → `ResolveWeapon(item.weaponData)?.mapItemPrefab`, skin → `ResolveSkin(item.skinData)?.mapItemPrefab`; null nếu item null / không phải đồ / prefab null / prefab không có `ItemEntity` (`GetComponent<ItemEntity>() == null`). `HeroId` trả `_heroId` (Identity truyền null sẵn).

- [ ] **Step 4: Chạy test PASS**

Run: `unity command run_tests --mode EditMode --timeout 560` (lọc `HeroLoadoutTests` nếu CLI hỗ trợ). Expected: test mới PASS; toàn bộ còn đúng 5 fail GraphToMap có sẵn.

- [ ] **Step 5: Báo file đã sửa (không commit)**

---

### Task 2: Pool nhóm skin + `SpawnItem(prefabOverride)` + sửa `GetEntity`

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Entity/EntityPoolManager.cs`
- Modify: `Assets/_Game/Scripts/Gameplay/Spawn/EntitySpawner.cs` (`SpawnItem` dòng ~49, `GetEntity` dòng ~130–152)

**Interfaces:**
- Consumes: không (độc lập Task 1).
- Produces: `EntityPoolManager.Get<T>(EntityDataSO data, GameObject prefab, bool themedPool, bool levelAddressablePool = false, bool heroItemPool = false)` và `public void ClearHeroItemPools()`.
- Produces: `EntitySpawner.SpawnItem(ItemDataSO data, MapNode node, Vector3 spawnPos, bool faceRight, int effectiveValue = -1, float stopOffsetOverride = -1f, ItemType? itemType = null, int spawnIndex = 0, bool requireRewardedAd = false, GameObject prefabOverride = null)`.
- Produces: `public void ClearHeroItemPools()` trên `EntitySpawner` hoặc `LevelLoader` gọi thẳng `_poolManager.ClearHeroItemPools()` (LevelLoader đã giữ `_poolManager` — dùng cách này, không thêm hàm ở spawner).

- [ ] **Step 1: `EntityPoolManager`**: thêm `HashSet<GameObject> _heroItemPoolPrefabs`; `TrackPoolPrefab` nhận thêm `heroItemPool`; `ClearHeroItemPools() => ClearPools(_heroItemPoolPrefabs)`; `ClearPools` cũng `Remove` khỏi `_heroItemPoolPrefabs`.

- [ ] **Step 2: `EntitySpawner.GetEntity`** nhận thêm `GameObject prefabOverride = null`: override có `ItemEntity` → dùng override, `heroItemPool = true`; ngược lại `ResolvePrefab` như cũ. Luôn gọi `_pool.Get<T>(data, prefab, themedPool, levelAddressablePool, heroItemPool)` — bỏ nhánh `_pool.Get<T>(data)` (nhánh đó dùng `data.prefab`, bằng prefab resolve cho entity thường → giữ hành vi).

- [ ] **Step 3: `SpawnItem`** thêm tham số cuối `GameObject prefabOverride = null`, chuyển xuống `GetEntity`.

- [ ] **Step 4: Recompile + chạy EditMode toàn bộ**

Run: `unity recompile --project-path "G:/Project Unity/Hero Tower"` rồi `unity command run_tests --mode EditMode --timeout 560`. Expected: 0 lỗi compile; chỉ 5 fail GraphToMap có sẵn.

- [ ] **Step 5: Báo file đã sửa (không commit)**

---

### Task 3: `LevelLoader` nối dây + dọn pool khi đổi hero

**Files:**
- Modify: `Assets/_Game/Scripts/Gameplay/Level/LevelLoader.cs` (`SpawnEntities` ~351, `SpawnEntry` case `ItemDataSO` ~489)

**Interfaces:**
- Consumes: `HeroLoadout.HeroId`, `HeroLoadout.ResolveMapItemPrefab(ItemDataSO)` (Task 1); `SpawnItem(..., prefabOverride)`, `_poolManager.ClearHeroItemPools()` (Task 2).

- [ ] **Step 1:** Field `private string _lastItemHeroId;`. Đầu `SpawnEntities` (sau khi level cũ đã release — `SpawnEntities` chạy sau `ReleaseAll…`): `var heroId = _player != null ? _player.Loadout?.HeroId : null;` nếu `heroId != _lastItemHeroId` → `_poolManager.ClearHeroItemPools(); _lastItemHeroId = heroId;`.
- [ ] **Step 2:** Case `ItemDataSO item` truyền `prefabOverride: _player?.Loadout?.ResolveMapItemPrefab(item)` (named arg).
- [ ] **Step 3:** Xác minh thứ tự: đọc chỗ gọi `SpawnEntities` + chỗ release entity cũ, ghi lại trong báo cáo rằng clear diễn ra khi không còn instance active (nếu không chắc → dời clear vào cuối hàm release-level và báo user).
- [ ] **Step 4:** Recompile + EditMode toàn bộ. Expected như Task 2.
- [ ] **Step 5:** Báo file đã sửa (không commit) + checklist Play test:
  - User tạo prefab item Chrono (nhân bản prefab Sword_I / Bow_I / Armor_I, đổi hình), gán `mapItemPrefab` vào `Weapon_Sword_Chrono`, `Weapon_Gun_Chrono`, `Skin_Armor_Chrono`.
  - Chrono: Sword I/II/III, Bow, Armor trên Map ra prefab Chrono; power hiển thị đúng từng cấp; nhặt → đúng đồ Chrono + anim.
  - Hero gốc: item như cũ.
  - Chrono → Home đổi hero gốc → vào level: item gốc, không warning pool; quay lại Chrono: OK.
  - Restart / level kế cùng hero: không lỗi, item đúng.
  - Rương / end room icon vẫn như trước.
