# HeroWar_NewMechanics.md

# HERO WAR — NEW MECHANICS UPDATE

> **Đây là bản cập nhật mechanic mới của Hero War.**
>
> Document này là **feature specification**, dùng làm nguồn tham chiếu khi implement các mechanic mới.
> Không thay thế `AI_CONTEXT.md` hoặc các `ConversationSummary_*.md`.
>
> **Nguyên tắc:** Khi implement, chỉ xử lý mechanic được yêu cầu ở task hiện tại. Không tự implement các mechanic khác hoặc refactor rộng nếu không cần thiết.

---

## Implementation Priority

### Phase 1 — Priority High
1. Lever
2. Locked Door
3. Fog

### Phase 2 — Priority Medium
4. Range Enemy

### Phase 3 — Priority Low
5. Bomber

### Dependency

```text
Lever
 ├── Locked Door
 └── Fog

Range Enemy
 └── Enemy / Combat system

Bomber
 └── Enemy / Damage / Timer / AoE
```

---

# A. FOG

## Summary

Fog là một loại Map Object có thể trigger trên map.

## Logic

### 1. Trigger

- Hiện tại Fog chỉ có thể bị xua tan bởi **Lever**.
- Khi Fog đang active:
  - Các node nằm dưới màn sương bị ẩn.
  - Các object nằm dưới màn sương không thể tương tác.
  - Không cho chọn/move tới target đang bị Fog che nếu logic hiện tại yêu cầu visibility.

### 2. Flow

```text
Player
  ↓
Di chuyển tới Lever
  ↓
Lever được activate
  ↓
Fog được clear
```

Fog không biến mất ngay lập tức; cần hỗ trợ transition/fade nếu Art/Animator yêu cầu.

### 3. State

```text
Active
Cleared
```

### 4. Tool / Data

Fog cần hỗ trợ:

- Chọn vị trí đặt trên map.
- Scale vùng Fog.
- Placement nằm trong phạm vi layer dùng để vẽ map.

### 5. Implementation Notes

- Reuse Node / Map / Interaction architecture hiện tại.
- Không disable toàn bộ GameObject một cách tùy tiện nếu việc đó làm mất data/runtime registration.
- Tách logic visibility / interaction / targetability nếu architecture hiện tại yêu cầu.

---

# B. LOCKED DOOR

## Summary

Locked Door là một loại Map Object block đường đi.

## Logic

### 1. Trigger

- Door ban đầu ở trạng thái **Closed**.
- Door chỉ có thể mở bằng **Lever**.

### 2. Node / Path Logic

Khi Door đóng:

```text
Player
  ↓
Path tới node phía sau Door
  ↓
Bị block
```

Player không thể chọn/move tới node nằm sau Door.

Khi Door mở:

```text
Door.Open()
  ↓
Node phía sau Door trở thành hợp lệ
```

### 3. State

```text
Closed
Opened
```

### 4. Important

Việc block nên được kiểm soát ở **Node / Path / Reachability logic hiện tại**, không chỉ bằng UI hoặc input guard.

Không tạo một pathfinding system riêng nếu hệ thống hiện tại đã hỗ trợ kiểm tra node/path.

### 5. Animation API

Code chỉ cần expose state/action tương ứng:

```text
Open()
```

Animation thực tế do Animator/Art xử lý.

---

# C. LEVER

## Summary

Lever là một loại Map Object có thể trigger các Object khác.

Đây là mechanic ưu tiên cao nhất vì Door và Fog phụ thuộc vào Lever.

## Logic

### 1. Flow

```text
Player chọn Node có Lever
        ↓
Player di chuyển tới Node
        ↓
Player thực sự tới Node
        ↓
Lever được activate
        ↓
Trigger các target liên kết
```

### 2. Important Rule

- Chọn node có Lever **không được activate Lever ngay lập tức**.
- Chỉ activate khi Player đã thực sự tới node chứa Lever.
- Lever chỉ activate một lần.
- Sau khi activate → Lever ở trạng thái On.

### 3. Trigger Target

Version hiện tại chỉ cần trigger:

- Locked Door
- Fog

Có thể mở rộng thêm các loại Object khác trong tương lai.

### 4. Possible Move

Cần hỗ trợ logic possible-move hiện tại:

- Xác định node Player có thể di chuyển tới.
- Hiển thị outline cho node hợp lệ.
- Không tạo hệ thống possible-move riêng nếu hệ thống hiện tại đã có.

### 5. Architecture

Trước khi tạo abstraction mới, inspect architecture hiện tại.

Ưu tiên:

```text
Lever
  ↓
Existing event / interaction mechanism
  ↓
Door / Fog
```

Chỉ tạo interface/trigger abstraction mới nếu architecture hiện tại thực sự chưa có cơ chế phù hợp.

Không hardcode logic kiểu:

```csharp
if (target is Door) ...
if (target is Fog) ...
```

nếu có thể dùng abstraction/event phù hợp với architecture hiện tại.

### 6. Animation API

Code cần expose state/action:

```text
Off → On
```

Animation thực tế do Animator xử lý.

---

# D. RANGE ENEMY

## Summary

Range Enemy là một loại Enemy mới, reuse tối đa Enemy system hiện tại.

## Logic

### 1. Initial State

Khi level bắt đầu:

```text
Sleep
```

Enemy hiển thị trạng thái ngủ.

### 2. Awake

Khi Player di chuyển vào phạm vi cách Range Enemy **2 Node**:

```text
Sleep
  ↓
Awake
  ↓
Idle
```

Awake chỉ đổi trạng thái/animation sang Idle.

**Không attack ngay tại thời điểm Awake.**

### 3. Attack

Sau khi Awake:

- Nếu Player vẫn ở trong phạm vi **2 Node** → Range Enemy có thể attack.
- Attack xảy ra theo movement flow hiện tại của game.
- Cần có projectile/attack visual rõ ràng để Player thấy đường đạn/bắn phép vào Player.

### 4. Sleep Again

Khi Player ra khỏi phạm vi 2 Node:

```text
Idle
  ↓
Sleep
```

Enemy tiếp tục quay lại trạng thái Sleep.

### 5. Warning

Không cần thêm warning zone riêng.

Player nhận biết trạng thái nguy hiểm thông qua:

```text
Sleep / Awake
```

### 6. Distance Rule

Khoảng cách nên được tính theo **Node / Grid logic hiện tại**, không tự thay bằng `Vector3.Distance()` nếu map đang vận hành theo Node.

### 7. Combat Integration

Reuse combat pipeline hiện tại cho:

```text
Attack
Projectile
Hit
Damage
```

Không tạo combat system riêng cho Range Enemy.

---

# E. BOMBER

## Summary

Bomber là một loại Enemy mới, hoạt động gần giống Enemy bình thường nhưng khi chết sẽ tạo Bomb.

## Logic

### 1. On Death

```text
Bomber chết
    ↓
Spawn Bomb
```

Bomb chỉ được spawn sau khi Bomber chết.

### 2. Bomb

Bomb có:

```text
Countdown = 15 seconds
Explosion Radius = 2 Grid Cells
```

Bomb hiển thị countdown:

```text
15
14
13
...
1
0
```

Text countdown nằm tại vị trí giữa/thân của Bomb.

### 3. Warning Area

Trong thời gian countdown:

- Hiển thị vùng warning hình tròn màu đỏ.
- Warning phải biểu diễn đúng phạm vi explosion.

### 4. Explosion

Khi timer về 0:

```text
Bomb
  ↓
Explosion
  ↓
Damage targets trong radius
  ↓
Destroy Bomb
```

Radius explosion = **2 Grid Cells**.

### 5. Single Source of Truth

Nên có một giá trị explosion radius duy nhất, ví dụ:

```csharp
ExplosionRadius = 2;
```

Cả:

- Damage detection
- Warning visual

đều sử dụng cùng giá trị này.

### 6. Damage / Value

Bomb cần sử dụng value/damage tương ứng với Enemy/Combat data hiện tại.

**Không tự suy diễn mapping giữa point, damage, HP nếu hệ thống hiện tại chưa quy định rõ; inspect code hiện tại trước khi implement.**

### 7. Timer

Bomb countdown phải được quản lý an toàn với lifecycle hiện tại:

- Không để timer tiếp tục chạy sau khi object bị disable/despawn.
- Reuse cancellation/pooling mechanism hiện tại nếu Bomb được pool.

---

# Implementation Rules

## 1. Inspect Before Coding

Trước mỗi mechanic:

```text
Inspect existing architecture
        ↓
Find responsible system/class
        ↓
Reuse existing mechanism
        ↓
Implement minimum required changes
```

## 2. Scope

Mỗi task chỉ implement mechanic đang được yêu cầu.

Ví dụ:

```text
Current Task: Lever
```

Không tự implement:

```text
Door
Fog
Range Enemy
Bomber
```

trừ khi cần một integration tối thiểu để test Lever.

## 3. Avoid Unrelated Refactor

Không refactor rộng project chỉ để phục vụ mechanic mới.

Không thay đổi behavior của mechanic cũ nếu không cần thiết.

## 4. Follow Existing Project Context

Luôn follow:

- `AI_CONTEXT.md`
- Các `ConversationSummary_*.md` hiện có
- Architecture và coding conventions hiện tại

## 5. Documentation

Sau khi một mechanic hoàn thành:

- Ghi lại implementation cuối cùng.
- Ghi các file đã thay đổi.
- Ghi architectural decisions quan trọng.
- Ghi bug đã fix.
- Ghi issue/chỗ chưa test hoặc chưa xác nhận.

Không ghi lại toàn bộ lịch sử trao đổi; chỉ lưu **final technical state** và các điểm cần nhớ cho lần sau.

---

# Definition of Done

Một mechanic được coi là hoàn thành khi:

```text
✅ Logic đúng theo spec
✅ Tích hợp đúng Node / Map / Player / Enemy system hiện tại
✅ Không phá behavior cũ
✅ State rõ ràng
✅ Không hardcode dependency không cần thiết
✅ Reuse existing architecture
✅ Lifecycle / cancellation / pooling an toàn nếu có
✅ Có thể mở rộng thêm mechanic tương tự trong tương lai
```

---

# Status

| Mechanic | Priority | Status |
|---|---|---|
| Lever | High | Not Implemented |
| Locked Door | High | Not Implemented |
| Fog | High | Not Implemented |
| Range Enemy | Medium | Not Implemented |
| Bomber | Low | Not Implemented |
