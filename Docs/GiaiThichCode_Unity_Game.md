# Giải thích mã nguồn Unity của game

Tài liệu này dựa trên 52 tệp C# thực tế trong Assets/Scripts, hai scene Famer và GamePlay, prefab, Input Actions và các asset dữ liệu được scene/prefab tham chiếu. Tên class, file, API Unity và định danh C# được giữ nguyên để tiện tra cứu. Không có tệp C# nào trong phạm vi bị thiếu hoặc không đọc được.

Kết luận về hành vi dựa trên mã và YAML hiện có; tài liệu không khẳng định kết quả chạy Play Mode. Khi cấu hình scene/prefab chưa thể chứng minh từ repository, mục đó được đánh dấu cần kiểm tra trong Inspector. Các giá trị ví dụ giả định chỉ minh họa, không phải thông số đã xác nhận.

## A. Tổng quan dự án

### Các nhóm mã và cây thư mục thực tế

```text
Assets/Scripts/
├── Enemy/
│   ├── Enemy.cs
│   ├── EnemyHealth.cs
│   ├── EnemySpawner.cs
│   └── SO/EnemyData.cs
├── MenuTeleport/MenuTele.cs
├── Player/
│   ├── PlayerInputHandler.cs
│   ├── PlayerStats/PlayerExperience.cs
│   ├── PlayerStats/PlayerHealth.cs
│   ├── SM/PlayerStateMachine/Player.cs
│   ├── SM/PlayerStateMachine/PlayerState.cs
│   ├── SM/PlayerStateMachine/PlayerStateMachine.cs
│   ├── SM/PlayerStates/SubStates/PlayerIdleState.cs
│   ├── SM/PlayerStates/SubStates/PlayerMoveState.cs
│   ├── SM/PlayerStates/SuperStates/PlayerGroundStates.cs
│   └── SO/Data/PlayerData.cs
├── PlayerNotDestroy_Camera/
│   ├── CameraFollow2D.cs
│   ├── DontDestroy.cs
│   └── SceneSpawnManager.cs
├── UI/
│   ├── DamageText/DamageText.cs
│   ├── ExperienceBar/ExperienceBarUI.cs
│   ├── HealthBar/HealthBarUI.cs
│   ├── LevelUpChoiceUI.cs
│   ├── LevelUpManager.cs
│   ├── PlayerStatsUI.cs
│   ├── SkillSlotUI.cs
│   └── SkillTooltipUI.cs
├── Upgrades/{PlayerUpgradeStats.cs, UpgradeData.cs}
├── Utils/AnimatedObjectDestroy.cs
└── Weapons/
    ├── AreaWeapon/{AreaWeapon.cs, Weapon.cs}
    ├── BallWeapon/{BallProjectile.cs, BallWeapon.cs}
    ├── BloodAreaWeapon/{BloodAreaEffect.cs, BloodAreaWeapon.cs}
    ├── BloodWeapon/{BloodAttack.cs, BloodProjectile.cs, BloodWeapon.cs}
    ├── Lightning2Weapon/{Lightning2Strike.cs, Lightning2Weapon.cs}
    ├── LightningWeapon/{LightningEffect.cs, LightningWeapon.cs}
    ├── SO/
    │   ├── AreaWeaponData/AreaWeaponData.cs
    │   ├── BallWeaponData/BallProjectileData.cs
    │   ├── BloodAreaWeaponData/BloodAreaWeaponData.cs
    │   ├── BloodWeaponData/BloodWeaponData.cs
    │   ├── Lightning2WeaponData/Lightning2WeaponData.cs
    │   ├── LightningWeaponData/LightningWeaponData.cs
    │   └── SwordWeaponData/SwordWeaponData.cs
    └── SwordWeapon/{SwordSlash.cs, SwordSlashGroup.cs, SwordWeapon.cs}
```

| Nhóm | Trách nhiệm thể hiện trong mã |
|---|---|
| Enemy | Đọc EnemyData, đuổi Player, gây sát thương khi va chạm, nhận sát thương, thưởng XP khi chết và được EnemySpawner tạo theo wave. |
| Player | Nhận đầu vào, chuyển trạng thái Idle/Move, điều khiển Rigidbody2D, giữ HP/XP và tham chiếu PlayerData. |
| PlayerNotDestroy_Camera, MenuTeleport | Giữ Player qua lần chuyển scene, đặt Player vào SpawnPoint, gắn CinemachineCamera vào Player và chuyển từ Famer sang GamePlay. |
| UI | Hiển thị HP/XP, số sát thương, lựa chọn nâng cấp và bảng chỉ số/kỹ năng. |
| Upgrades | UpgradeData mô tả lựa chọn; PlayerUpgradeStats áp dụng bonus trong lúc chơi và phát sự kiện khi chỉ số đổi. |
| Weapons | Kích hoạt tấn công, tìm mục tiêu, tạo projectile/effect, tính sát thương và dọn dẹp. |
| SO | Các ScriptableObject chứa cấu hình dùng chung cho Player, Enemy và vũ khí. |
| Utils | Tiện ích tự hủy GameObject theo độ dài animation hiện tại. |

### Cách Unity và C# được dùng tại đây

- MonoBehaviour là thành phần gắn vào GameObject. Unity gọi Awake, Start, Update, FixedUpdate, OnTriggerEnter2D, OnDisable... theo vòng đời; chúng không phải hàm tự chạy trong mọi class C#.
- State Machine trong dự án là các class C# thường. PlayerStateMachine giữ CurrentState; Player gọi LogicUpdate trong Update và PhysicsUpdate trong FixedUpdate. PlayerIdleState và PlayerMoveState quyết định đổi trạng thái.
- ScriptableObject là asset dữ liệu, không phải GameObject. PlayerData, EnemyData và các WeaponData lưu thông số; script runtime đọc asset đó. PlayerUpgradeStats lưu phần bonus trong phiên chơi.
- Kế thừa: state con kế thừa PlayerGroundStates rồi PlayerState; component Unity kế thừa MonoBehaviour. Kết hợp component: Player lấy component khác bằng GetComponent; weapon tạo projectile/effect từ prefab bằng Instantiate.
- [SerializeField] cho phép trường private được lưu và gán trong Inspector. private/public/protected, static, readonly, virtual/override, new, base, generics như List<T>/Dictionary<TKey,TValue> là cú pháp C#; chúng không tự thân là API Unity.
- Time.deltaTime phục vụ cập nhật theo frame; Time.fixedDeltaTime phục vụ bước vật lý; coroutine IEnumerator của Lightning/Sword chạy qua nhiều frame và có thể dừng bằng StopAllCoroutines/StopCoroutine.
- UnityEvent trong PlayerInput ở Famer nối action Movement tới PlayerInputHandler.OnMoveInput. Event C# LevelUp được LevelUpManager đăng ký/hủy; StatsChanged được PlayerStatsUI đăng ký/hủy.

## B. Giải thích từng tệp C#

### Enemy

#### Enemy.cs — Assets/Scripts/Enemy/Enemy.cs

**Mục đích và quan hệ.** MonoBehaviour điều khiển hướng nhìn, truy đuổi Player bằng Rigidbody2D và phản ứng va chạm với Player. Nó đọc EnemyData, dùng Player.Instance, PlayerHealth và EnemyHealth; không tự giữ HP.

**Trường.** spriteRenderer, rb, enemyData là tham chiếu Inspector; hai component đầu có fallback GetComponent. moveSpeed, damage, destroyEffect, isSpriteFacingRight được sao chép từ EnemyData trong Awake; moveDirection lưu hướng. movementSlowMultipliers là Dictionary keyed theo nguồn slow, readonly ngăn thay dictionary chứ không ngăn sửa nội dung.

**Phương thức, thứ tự và flow.** Awake lấy component và dữ liệu; thiếu EnemyData thì log lỗi và thoát khỏi Awake. Update lật sprite theo vị trí ngang Player. FixedUpdate dừng velocity nếu Player chết; nếu không, chuẩn hóa hướng tới Player và đặt linearVelocity. OnCollisionEnter2D lọc tag Player, gọi PlayerHealth.TakeDamage, rồi EnemyHealth.Kill nếu có; nếu không có EnemyHealth, tạo destroyEffect (nếu có) và Destroy. AddMovementSlow giới hạn slow 0–0.8; RemoveMovementSlow bỏ đúng nguồn. GetMovementSpeedMultiplier lấy mức slow mạnh nhất bằng Mathf.Min. OnDestroy xóa dictionary.

**Trích mã thật.**

```csharp
moveDirection = ((Vector2)Player.Instance.transform.position
                - (Vector2)transform.position).normalized;
rb.linearVelocity = moveDirection * moveSpeed * GetMovementSpeedMultiplier();
```

**Ví dụ và thiết lập.** Nếu tốc độ asset là 2 và một vùng slow 20% đang tác động, vận tốc đi theo Player với hệ số 0,8. Đây chỉ là phép tính minh họa. Enemy prefab cần Rigidbody2D, SpriteRenderer, collider phù hợp, tag Player trên Player; EnemyData cần được gán hoặc component được tìm trên cùng GameObject.

**Rủi ro và ghi nhớ.** Thiếu Rigidbody2D/SpriteRenderer sau fallback có thể gây null; mã chỉ kiểm tra EnemyData. Cần cấu hình vật lý để OnCollisionEnter2D được gọi. FixedUpdate ghi velocity liên tục, nên script khác cùng điều khiển rb có thể xung đột. Enemy xử lý di chuyển/va chạm; EnemyHealth xử lý HP và phần thưởng.

#### EnemyHealth.cs — Assets/Scripts/Enemy/EnemyHealth.cs

**Mục đích và quan hệ.** Quản lý HP Enemy, số sát thương nổi, XP thưởng và chết; dùng EnemyData, Canvas, DamageText prefab, DamageText, Player.Instance và PlayerExperience.

**Trường.** enemyData, damageTextPrefab là tham chiếu Inspector. maxHealth, destroyEffect, experienceReward được nạp từ EnemyData; isDead chặn chết lặp; damageCanvas được tìm một lần ở Start. CurrentHealth có private setter.

**Phương thức và flow.** Start báo lỗi nếu thiếu EnemyData; nếu có thì nạp giá trị, đặt CurrentHealth=maxHealth và tìm Canvas đầu tiên. TakeDamage trừ damage, gọi ShowDamage, log HP, gọi Kill khi HP <= 0. ShowDamage thoát nếu không có Canvas; nếu có thì Instantiate damageTextPrefab làm con Canvas, đặt tại vị trí màn hình phía trên Enemy, rồi gọi DamageText.Setup. Kill chỉ chạy một lần, cộng experienceReward vào PlayerExperience nếu tìm thấy rồi gọi Die. Die tạo destroyEffect nếu có và Destroy GameObject.

**Ví dụ và thiết lập.** Enemy1/2/3 và pikachu prefab có EnemyHealth, EnemyData và DamageText prefab serialized. Với 12 sát thương giả định, mã trừ HP, hiện số đã làm tròn; nếu HP hết thì cộng XP trước khi xóa Enemy.

**Rủi ro và ghi nhớ.** Nếu Canvas có nhưng damageTextPrefab null, Instantiate có thể lỗi; mã chỉ bỏ qua khi Canvas null. Thiếu EnemyData khiến HP không khởi tạo. TakeDamage không từ chối damage âm, nên caller truyền số âm sẽ hồi HP; đây là rủi ro điều kiện, chưa phải lỗi runtime đã quan sát. Kill có guard isDead để không thưởng XP lặp.

**Mã nguồn tiêu biểu.**

```csharp
if (isDead)
    return;
CurrentHealth -= damage;
```

#### EnemySpawner.cs — Assets/Scripts/Enemy/EnemySpawner.cs

**Mục đích và quan hệ.** Tạo Enemy từ danh sách Wave và bốn điểm ở rìa. Wave là lớp lồng được đánh dấu Serializable để Unity lưu prefab và bộ đếm.

**Trường.** Wave có enemyPrefab, spawnTimer=0, spawnInterval=1, enemiesPerWave=20, spawnedEnemyCount=0. waves/waveNumber public; topLeft, topRight, bottomLeft, bottomRight là tham chiếu Inspector.

**Phương thức và thứ tự.** Update dừng nếu Player thiếu hoặc chết. Nếu sống, tăng timer bằng deltaTime; khi đủ interval đặt timer về 0 và SpawnEnemy. Khi đủ số lượng wave thì reset bộ đếm, giảm interval xuống 95% nếu còn lớn hơn 0.2, tăng waveNumber; cuối Update đưa waveNumber về 0 nếu vượt số wave. SpawnEnemy Instantiate prefab tại RandomSpawnPoint rồi tăng đếm. RandomSpawnPoint chọn một trong bốn cạnh và nội suy tọa độ trên cạnh.

**Cấu hình đã xác minh.** GamePlay.unity có bốn wave: Enemy1, Enemy2, pikachu, Enemy3; mỗi wave được cấu hình spawnInterval=1, enemiesPerWave=2. Bốn điểm biên đã gán.

**Rủi ro và ghi nhớ.** waves rỗng hoặc waveNumber khởi đầu sai sẽ bị index trước khi đoạn reset cuối Update chạy. enemyPrefab null thì không thể spawn đúng. Mỗi Update chỉ spawn tối đa một prefab dù timer có thể vượt nhiều interval. Spawner quản lý nhịp; Enemy tự đuổi Player.

**Mã nguồn tiêu biểu.**

```csharp
if (waves[waveNumber].spawnTimer >= waves[waveNumber].spawnInterval)
{
    waves[waveNumber].spawnTimer = 0f;
    SpawnEnemy();
}
```

#### EnemyData.cs — Assets/Scripts/Enemy/SO/EnemyData.cs

**Mục đích và quan hệ.** ScriptableObject có menu tạo Data/Enemy Data; Enemy và EnemyHealth đọc asset này.

**Trường.** maxHealth=30, contactDamage=5, experienceReward=1, moveSpeed=1; isSpriteFacingRight=false; destroyEffect null nếu asset không gán. Các Min hướng dẫn Inspector về giá trị hợp lệ nhưng không kiểm soát mọi phép gán bằng code.

**Flow, ví dụ, thiết lập.** Prefab Enemy tham chiếu asset tương ứng; Enemy.Awake đọc tốc độ/sát thương/hiệu ứng/hướng, EnemyHealth.Start đọc HP và XP. Asset có thể ghi đè default source; để biết giá trị thực của một enemy cần xem asset được prefab tham chiếu.

**Rủi ro và ghi nhớ.** Asset là cấu hình dùng chung; sửa asset ảnh hưởng mọi đối tượng đang tham chiếu. Các consumer copy một số trường lúc Awake/Start nên thay asset trong khi chơi không tự cập nhật các bản sao. Asset tách thông số khỏi hành vi.

**Mã nguồn tiêu biểu.**

```csharp
[Min(0.01f)] public float maxHealth = 30f;
[Min(0f)] public float contactDamage = 5f;
```

### Player, input, chỉ số và state machine

#### PlayerInputHandler.cs — Assets/Scripts/Player/PlayerInputHandler.cs

**Mục đích và quan hệ.** Chuyển callback Input System thành RawMovementInput và hướng nguyên NormInputX/NormInputY. Không tự Enable action; PlayerInput trong Famer phát OnMoveInput.

**Trường và phương thức.** Ba property public getter/private setter mặc định 0. OnMoveInput đọc Vector2 từ InputAction.CallbackContext, rồi RoundToInt từng trục. PlayerInputActions có action GamePlay/Movement với WASD và Gamepad leftStick; scene nối action tới method này.

**Ví dụ, setup, rủi ro.** Stick (0.6,0.6) thành (1,1), sau đó state chuẩn hóa vector chéo. Nếu event không nối hoặc action map không chạy, input không đổi. Script chỉ nhận dữ liệu; PlayerMoveState mới di chuyển.

**Mã nguồn tiêu biểu.**

```csharp
RawMovementInput = context.ReadValue<Vector2>();
NormInputX = Mathf.RoundToInt(RawMovementInput.x);
```

#### PlayerExperience.cs — Assets/Scripts/Player/PlayerStats/PlayerExperience.cs

**Mục đích và quan hệ.** Lưu Level, XP hiện tại, ngưỡng kế tiếp; phát Action<int> LevelUp để LevelUpManager hiện lựa chọn.

**Trường.** playerData serialized. Level, CurrentExperience, ExperienceToNextLevel có private setter. Awake yêu cầu PlayerData; nếu thiếu log lỗi và disable component; nếu có thì Level=1, XP=0, gọi RecalculateRequirement.

**Phương thức và flow.** AddExperience bỏ qua amount<=0; cộng XP, rồi while xử lý nhiều cấp trong một lần: trừ ngưỡng, tăng Level, tính ngưỡng mới, Invoke(Level). RecalculateRequirement giới hạn base ít nhất 0.01 và multiplier ít nhất 1; công thức base * multiplier^(Level-1).

**Ví dụ và setup.** Famer gán PlayerData cho PlayerExperience. Với default source 10 và 1.3, nhận 25 XP giả định: ngưỡng đầu 10, lên cấp rồi ngưỡng mới là 13; vòng lặp tiếp tục nếu còn dư.

**Rủi ro và ghi nhớ.** Nhiều LevelUp có thể phát liên tiếp trước khi người chơi chọn; LevelUpManager lưu pendingLevelUps. Event consumer cần unsubscribe khi disabled; LevelUpManager làm việc này. Ngưỡng không giảm do multiplier tối thiểu là 1.

**Mã nguồn tiêu biểu.**

```csharp
LevelUp?.Invoke(Level);
```

#### PlayerHealth.cs — Assets/Scripts/Player/PlayerStats/PlayerHealth.cs

**Mục đích và quan hệ.** Lưu HP và trạng thái chết, hỗ trợ tăng max HP; Enemy gọi TakeDamage, HealthBarUI đọc, PlayerUpgradeStats gọi IncreaseMaxHealth.

**Trường và phương thức.** playerData serialized; currentHealth/IsDead có private setter; maxHealth private. Start nạp maxHealth/currentHealth và IsDead=false hoặc disable nếu thiếu PlayerData. GetMaxHealth trả max. IncreaseMaxHealth bỏ qua amount<=0, tăng max và tùy healByIncrease hồi thêm, không vượt max. TakeDamage trừ HP; nếu <=0 đặt 0, IsDead=true và SetActive(false) trên toàn GameObject Player.

**Thiết lập và ví dụ.** Famer gắn PlayerHealth lên Player và gán PlayerData. Nếu đang 40 HP và max 100, nhận nâng cấp +10 với healByIncrease=true thì thành 50/110 (ví dụ giả định).

**Rủi ro và ghi nhớ.** Chết disable cả Player và child Weapons. DontDestroyOnLoad không tự bật lại object inactive; SceneSpawnManager tìm Player active nên không phải hồi sinh. TakeDamage không chặn damage âm hay kiểm tra IsDead đầu method; hiện chưa chứng minh có caller truyền âm.

**Mã nguồn tiêu biểu.**

```csharp
if (currentHealth <= 0)
{
    currentHealth = 0;
    IsDead = true;
    gameObject.SetActive(false);
}
```

#### Player.cs — Assets/Scripts/Player/SM/PlayerStateMachine/Player.cs

**Mục đích và quan hệ.** MonoBehaviour đầu mối Player: singleton Instance, cache component, tạo state, cập nhật state và vận tốc. MovementSpeed dùng PlayerData.movementVelocity nhân PlayerUpgradeStats.MovementSpeedMultiplier.

**Trường và flow.** Anim, InputHandler, RB, CurrentVelocity, Data, StateMachine, IdleState, MoveState public getter/private setter. Awake loại duplicate bằng Destroy, lấy Animator/InputHandler/Rigidbody2D, gán Data và tạo hai state. Start khởi tạo IdleState. Update lấy velocity rồi gọi LogicUpdate; FixedUpdate gọi PhysicsUpdate. SetVelocity ghi cả Rigidbody2D.linearVelocity và CurrentVelocity.

**Trích mã thật.**

```csharp
public float MovementSpeed
{
    get
    {
        if (Data == null) return 0f;
        PlayerUpgradeStats upgrades = GetComponent<PlayerUpgradeStats>();
        return Data.movementVelocity *
            (upgrades == null ? 1f : upgrades.MovementSpeedMultiplier);
    }
}
```

**Thiết lập và rủi ro.** Famer xác nhận tag Player, Animator, Rigidbody2D, PlayerInputHandler, Player, DontDestroy, PlayerHealth, PlayerExperience, PlayerUpgradeStats; PlayerData đã gán. Thiếu component bắt buộc sẽ để null và state có thể lỗi. Singleton không reset trong OnDestroy; nhánh duplicate gọi Destroy nhưng không return trước các khởi tạo sau đó.

#### PlayerState.cs — Assets/Scripts/Player/SM/PlayerStateMachine/PlayerState.cs

**Mục đích và quan hệ.** Lớp cha C# thường cho state; giữ protected Player, machine, PlayerData và startTime.

**Phương thức.** Constructor gán các tham chiếu. Enter gọi DoChecks và ghi Time.time; Exit hiện chỉ có phần animation bool đã comment. LogicUpdate rỗng để override; PhysicsUpdate gọi DoChecks; DoChecks rỗng. Đây không phải MonoBehaviour nên Unity không tự gọi; Player/machine dispatch.

**Ví dụ và giới hạn.** Idle gọi base.Enter để dùng logic chung. playerData hiện được lưu nhưng chưa dùng. Lớp này không tự đổi state.

**Mã nguồn tiêu biểu.**

```csharp
public virtual void PhysicsUpdate() { DoChecks(); }
```

#### PlayerStateMachine.cs — Assets/Scripts/Player/SM/PlayerStateMachine/PlayerStateMachine.cs

**Mục đích và flow.** Quản lý CurrentState. Initialize gán state đầu rồi Enter. ChangeState gọi Exit state cũ, thay CurrentState, gọi Enter state mới. Không có danh sách state hoặc null guard.

**Rủi ro và ghi nhớ.** Initialize/ChangeState với null hoặc CurrentState chưa gán sẽ lỗi. Điều kiện Idle/Move nằm ở state; machine chỉ đảm bảo thứ tự Exit → gán → Enter.

**Mã nguồn tiêu biểu.**

```csharp
CurrentState.Exit();
CurrentState = newState;
CurrentState.Enter();
```

#### PlayerGroundStates.cs — Assets/Scripts/Player/SM/PlayerStates/SuperStates/PlayerGroundStates.cs

**Mục đích và quan hệ.** Lớp cha trung gian của Idle/Move, kế thừa PlayerState, lưu xInput/yInput protected.

**Flow.** Constructor chuyển tham chiếu lên base. LogicUpdate gọi base, rồi đọc NormInputX/Y từ Player.InputHandler. Player gọi method này qua state hiện tại.

**Rủi ro và ghi nhớ.** InputHandler phải tồn tại. State con cần gọi base.LogicUpdate để cập nhật xInput/yInput mới.

**Mã nguồn tiêu biểu.**

```csharp
xInput = player.InputHandler.NormInputX;
yInput = player.InputHandler.NormInputY;
```

#### PlayerIdleState.cs — Assets/Scripts/Player/SM/PlayerStates/SubStates/PlayerIdleState.cs

**Mục đích và flow.** Khi Enter, gọi base, đặt velocity 0, CrossFade("Idle",0.1f). LogicUpdate đọc input qua base; nếu x hoặc y khác 0 thì chuyển MoveState. Player gọi hai method, Unity không tự gọi.

**Thiết lập và rủi ro.** Animator Controller cần state Idle. Thiếu Animator/Rigidbody2D/InputHandler sẽ lỗi. Khi input bằng 0 state ở lại Idle.

**Mã nguồn tiêu biểu.**

```csharp
if (xInput != 0 || yInput != 0)
{
    stateMachine.ChangeState(player.MoveState);
}
```

#### PlayerMoveState.cs — Assets/Scripts/Player/SM/PlayerStates/SubStates/PlayerMoveState.cs

**Mục đích và flow.** Enter gọi base rồi CrossFade("move",0.1f). LogicUpdate đọc hướng; nếu có input ghi Animator float Move X/Move Y, nếu không chuyển Idle. PhysicsUpdate gọi base, chuẩn hóa (xInput,yInput) rồi SetVelocity(hướng * MovementSpeed).

**Ví dụ và setup.** WASD chéo thành hướng normalized độ dài 1. Animator cần state "move" và float parameters đúng casing. FixedUpdate giúp đặt velocity cùng nhịp vật lý.

**Mã nguồn tiêu biểu.**

```csharp
Vector2 moveDirection = new Vector2(xInput, yInput).normalized;
player.SetVelocity(moveDirection * player.MovementSpeed);
```

#### PlayerData.cs — Assets/Scripts/Player/SO/Data/PlayerData.cs

**Mục đích và quan hệ.** ScriptableObject tạo qua Data/Player Data/Base Data; Player giữ Data, PlayerHealth và PlayerExperience đọc asset.

**Trường.** movementVelocity=5, maxHealth=100, firstLevelExperienceRequirement=10, experienceRequirementMultiplier=1.3 là default trong source; asset có thể override.

**Rủi ro và ghi nhớ.** Một asset dùng chung có thể được nhiều đối tượng tham chiếu. Consumer trong mã đọc dữ liệu và có nơi copy sang state runtime; asset không phải component sống trong scene.

**Mã nguồn tiêu biểu.**

```csharp
public float movementVelocity = 5f;
public float maxHealth = 100;
```

### Scene, camera và chuyển cảnh

#### MenuTele.cs — Assets/Scripts/MenuTeleport/MenuTele.cs

**Mục đích và quan hệ.** Bật/tắt teleport UI khi Player đi qua trigger và chuyển scene bằng SceneManager.

**Trường và phương thức.** teleportUI serialized; sceneToLoad mặc định GamePlay. Start ẩn UI. OnTriggerEnter2D/Exit2D chỉ xử lý tag Player. OnClickStart ẩn UI rồi LoadScene(sceneToLoad); OnClickExit chỉ ẩn UI. SetUIActive kiểm tra tham chiếu null.

**Đã xác minh và setup.** Famer.unity gán teleportUI và sceneToLoad=GamePlay; hai Button lần lượt gọi OnClickStart/OnClickExit. Cổng cần Collider2D Is Trigger và Player có collider/physics phù hợp. Build Settings bật Famer và GamePlay.

**Rủi ro và ghi nhớ.** Tên scene phải đúng. OnClickExit không thoát ứng dụng; nó chỉ ẩn UI.

**Mã nguồn tiêu biểu.**

```csharp
SetUIActive(false);
SceneManager.LoadScene(sceneToLoad);
```

#### DontDestroy.cs — Assets/Scripts/PlayerNotDestroy_Camera/DontDestroy.cs

**Mục đích và flow.** Awake đặt instance đầu thành DontDestroyOnLoad(gameObject); duplicate bị Destroy rồi return.

**Thiết lập và rủi ro.** Famer gắn script lên root Player, vì vậy child Weapons đi cùng. instance static không được xóa trong OnDestroy; DontDestroyOnLoad cũng không tự hồi sinh GameObject đã inactive.

**Mã nguồn tiêu biểu.**

```csharp
instance = this;
DontDestroyOnLoad(gameObject);
```

#### SceneSpawnManager.cs — Assets/Scripts/PlayerNotDestroy_Camera/SceneSpawnManager.cs

**Mục đích và flow.** Start tìm active GameObject tag Player và đặt transform.position của Player bằng transform của SpawnPoint.

**Đã xác minh và giới hạn.** GamePlay có object SpawnPoint mang script này. Script chỉ đặt vị trí; không tạo Player, bật lại Player inactive hay đặt velocity. Luồng cần đi từ Famer với Player active.

**Mã nguồn tiêu biểu.**

```csharp
if (player != null)
    player.transform.position = transform.position;
```

#### CameraFollow2D.cs — Assets/Scripts/PlayerNotDestroy_Camera/CameraFollow2D.cs

**Mục đích và flow.** Awake lấy CinemachineCamera cùng GameObject; Start tìm tag Player, rồi gán vcam.Follow nếu cả hai tồn tại.

**Đã xác minh và giới hạn.** GamePlay có CinemachineCamera và CameraFollow2D. Nếu Player không được tìm thấy tại Start, script không thử tìm lại mỗi frame.

**Mã nguồn tiêu biểu.**

```csharp
vcam.Follow = player.transform;
```

### UI

#### DamageText.cs — Assets/Scripts/UI/DamageText/DamageText.cs

**Mục đích và quan hệ.** Hiển thị số damage nổi; được EnemyHealth tạo và gọi Setup. MonoBehaviour cần TMP_Text.

**Trường và phương thức.** damageText serialized; moveSpeed=50, duration=0.5, timer mặc định 0. Setup làm tròn damage thành int rồi ghi text. Update di chuyển transform lên trên theo moveSpeed*deltaTime, cộng timer và Destroy khi đủ duration.

**Thiết lập và rủi ro.** Prefab Assets/Prefabs/UI/DamageText.prefab có TMP_Text và DamageText. Cần gán text field. Nếu field null thì Setup lỗi. Vận tốc theo deltaTime nên tương đối độc lập với FPS.

**Mã nguồn tiêu biểu.**

```csharp
transform.position += Vector3.up * moveSpeed * Time.deltaTime;
```

#### ExperienceBarUI.cs — Assets/Scripts/UI/ExperienceBar/ExperienceBarUI.cs

**Mục đích và quan hệ.** Đọc PlayerExperience hiển thị slider, XP dạng chữ và Level.

**Trường / flow.** experienceSlider, experienceText, levelText serialized. Start lấy Player.Instance rồi GetComponent<PlayerExperience>, log lỗi nếu thiếu. Update dừng nếu component chưa có; mỗi frame đặt min=0, max=ExperienceToNextLevel, value=CurrentExperience; text hiển thị floor XP/ceil ngưỡng và Level.

**Cấu hình scene đã xác minh.** GamePlay.unity gán slider, nhưng experienceText và levelText cùng trỏ tới fileID 174102612. Vì Update ghi XP rồi ghi Level vào cùng TMP_Text, cuối frame nội dung còn lại là Level; đây là lỗi cấu hình xác nhận trong YAML. Hai field nên trỏ tới hai TMP_Text khác nhau.

**Mã nguồn tiêu biểu.**

```csharp
experienceText.text = $"{Mathf.FloorToInt(playerExperience.CurrentExperience)} / " +
    $"{Mathf.CeilToInt(playerExperience.ExperienceToNextLevel)}";
```

#### HealthBarUI.cs — Assets/Scripts/UI/HealthBar/HealthBarUI.cs

**Mục đích và quan hệ.** Hiển thị HP từ PlayerHealth lên UI Slider và TMP_Text.

**Trường / flow.** healthSlider và hpText serialized. Start resolve PlayerHealth từ singleton; nếu thiếu log lỗi và return, nếu có đặt max/value rồi UpdateHPText. Update mỗi frame đồng bộ max/value và text; UpdateHPText làm tròn current/max.

**Setup / rủi ro.** GamePlay gắn script và có tham chiếu slider/text đã serialized. Mã không kiểm tra null cho hai UI field; chúng phải được gán. PlayerHealth khởi tạo ở Start; thứ tự Start giữa object không đảm bảo tuyệt đối, nên giá trị đầu có thể cần refresh ở Update.

**Mã nguồn tiêu biểu.**

```csharp
healthSlider.value = playerHealth.currentHealth;
UpdateHPText();
```

#### LevelUpChoiceUI.cs — Assets/Scripts/UI/LevelUpChoiceUI.cs

**Mục đích và quan hệ.** Một thẻ lựa chọn nâng cấp. Lưu UpgradeData hiện chọn và Action callback tới LevelUpManager.

**Trường / lifecycle.** nameText, descriptionText, iconImage, choiceButton serialized; Awake tìm con theo tên nếu thiếu, gồm DescriptionText có dấu cách cuối trước rồi tên không dấu cách; lấy Button trên root nếu cần, lưu icon mặc định và AddListener(HandleClicked). Configure cập nhật text/icon/interactable; Clear gọi Configure(null,null). HandleClicked callback chỉ khi upgrade khác null. FindText tìm trực tiếp child bằng Transform.Find.

**Ví dụ / setup / rủi ro.** Choice1.prefab có NameText, DescriptionText (tên thật có khoảng trắng cuối), Weapon Icon, Button và LevelUpChoiceUI. Khi nhấn, callback trả đúng UpgradeData. Nếu hierarchy đổi tên, fallback không tìm được; tham chiếu null được bỏ qua nhưng thẻ có thể trống.

**Mã nguồn tiêu biểu.**

```csharp
choiceButton.onClick.AddListener(HandleClicked);
```

#### LevelUpManager.cs — Assets/Scripts/UI/LevelUpManager.cs

**Mục đích và quan hệ.** Lắng nghe PlayerExperience.LevelUp, chọn UpgradeData hợp lệ, tạm dừng gameplay và áp lựa chọn qua PlayerUpgradeStats.

**Trường.** levelUpPanel, choicesContainer, titleText, chooseText, upgradePool và choicesPerLevel=3 là cấu hình. choiceCards lấy từ con kể cả inactive; playerExperience/playerUpgradeStats được resolve runtime; pendingLevelUps đếm level phát sinh khi panel đang mở; isShowingChoices giữ trạng thái.

**Phương thức và thứ tự.** Awake tìm panel/container/text theo tên nếu thiếu, lấy LevelUpChoiceUI con; nếu pool rỗng thì Resources.LoadAll<UpgradeData>("Upgrades"). OnEnable resolve XP và đăng ký event; Start ẩn panel, đặt nhãn. Update thử resolve lại nếu cần. OnDisable unsubscribe và trả Time.timeScale=1 nếu đang hiển thị. HandleLevelUp tăng pending nếu panel đang mở, nếu không gọi ShowChoices.

ShowChoices xác thực panel/card; lấy hoặc AddComponent PlayerUpgradeStats lên Player; lọc upgrade null/maxed; PickRandomUnique chọn ngẫu nhiên không lặp trong lượt; nếu rỗng thì kết thúc. Nếu có thẻ, set title, isShowingChoices=true, Time.timeScale=0, bật panel rồi Configure thẻ sau Awake. SelectUpgrade gọi TryApplyUpgrade; FinishSelection ẩn panel, trả timeScale 1 và mở dần các level chờ.

**Setup / rủi ro / ghi nhớ.** GamePlay.unity gán panel/container/title/chooseText; upgradePool serialized đang rỗng nên mã nạp asset trong Resources/Upgrades. Các asset ở thư mục đó có trong repository. UI manager nên ở Canvas active, không đặt trên panel bị tắt, nếu không OnDisable có thể unsubscribe. Time.timeScale=0 không dừng Update dùng unscaledDeltaTime nhưng dừng gameplay dựa deltaTime; trả về 1 có thể ảnh hưởng hệ thống pause khác.

**Mã nguồn tiêu biểu.**

```csharp
playerExperience.LevelUp += HandleLevelUp;
```

#### PlayerStatsUI.cs — Assets/Scripts/UI/PlayerStatsUI.cs

**Mục đích và quan hệ.** Mở bảng chỉ số bằng InputActionReference, định kỳ hiển thị dữ liệu Player và tạo slot kỹ năng theo weapon components; kết hợp PlayerHealth, PlayerExperience, PlayerUpgradeStats, PlayerData và bảy loại weapon.

**Trường.** statsPanel, toggleStatsAction; legacy attributesText/skillsText; năm text chỉ số; skillGrid, skillSlotPrefab, skillTooltip; refreshInterval=0.1. List skillSlots readonly; các tham chiếu player/health/experience/upgrades/data/weapons được cache; refreshTimer, skillGridDirty, lastSkillSignature điều khiển làm mới.

**Lifecycle / flow.** Awake ResolveUIReferences tìm panel, SkillGrid, SkillTooltip và các row Value theo tên, đồng thời cache slot con. OnEnable bật action và thử resolve Player; OnDisable unsubscribe StatsChanged và disable action. Start ẩn panel và đặt dirty. Update bắt WasPressedThisFrame để TogglePanel; nếu panel mở và Player đã resolve thì dùng Time.unscaledDeltaTime đếm refresh. Khi tới hạn gọi RefreshAttributeValues; tính skill signature, dựng lại grid khi dirty/thay đổi.

TryResolvePlayerReferences lấy component từ Player.Instance; khi Player đổi thì unsubscribe cũ, cache các component và vũ khí con kể cả inactive, lấy data/icon source, đánh dấu grid dirty. SubscribeToUpgradeStats trước tiên trừ rồi cộng cùng handler để tránh đăng ký trùng. OnStatsChanged đánh dirty, làm mới ngay khi panel mở và gọi tooltip.Refresh. TogglePanel đổi active; khi mở ép refresh, khi đóng ẩn tooltip.

RefreshAttributeValues ghi level, HP, speed, global damage % và XP; hỗ trợ legacy attributesText. RefreshSkillGrid tạo slot bằng Instantiate nếu thiếu prefab, Configure theo weapon presence/skill level/icon, ẩn slot dư và cập nhật skillsText. GetSkillSignature kết hợp tồn tại weapon, level nâng cấp và số Ball. Các Get*Icon đọc SpriteRenderer từ prefab; BloodArea dùng Icon property. GetAreaData/GetBallData lấy WeaponData từ component ở prefab. FindChildRecursive tìm cây con.

**Cấu hình / rủi ro.** GamePlay gán panel, InputActionReference (ToggleStats), text, grid, SkillSlot prefab và tooltip; Input Actions định nghĩa Tab. Nếu grid có weapon nhiều hơn slot hiện có nhưng prefab null, slot mới không được tạo. Một số weapon được cache khi Player đổi; thêm/xóa component sau đó có thể cần resolve/refresh lại. Bảng dùng unscaled time nên vẫn cập nhật khi timeScale=0.

**Mã nguồn tiêu biểu.**

```csharp
refreshTimer -= Time.unscaledDeltaTime;
if (refreshTimer > 0f)
    return;
```

#### SkillSlotUI.cs — Assets/Scripts/UI/SkillSlotUI.cs

**Mục đích và quan hệ.** Đại diện một skill trong grid, implement IPointerEnterHandler/IPointerExitHandler để hiện/ẩn SkillTooltipUI.

**Kiểu và trường.** Enum PlayerSkillType gồm Area, Ball, Blood, Lightning, Lightning2, Sword, BloodArea. icon/levelText serialized; owner, skillType, level, tooltip được lưu khi Configure. Property chỉ đọc SkillType/Owner/Level.

**Flow / setup / rủi ro.** Awake tìm Icon/LevelText đệ quy nếu chưa gán, tắt raycast trên child để pointer hit root. Configure đặt type/owner/level (tối thiểu 1), tooltip/icon, text Lv.n và bật object. Pointer enter gọi tooltip.Show(this), exit gọi Hide(this). Prefab SkillSlot có icon và text con. Cần EventSystem, GraphicRaycaster và Image root nhận raycast; nếu thiếu callback không đến.

**Mã nguồn tiêu biểu.**

```csharp
public void OnPointerEnter(PointerEventData eventData)
{
    if (tooltip != null)
        tooltip.Show(this);
}
```

#### SkillTooltipUI.cs — Assets/Scripts/UI/SkillTooltipUI.cs

**Mục đích và quan hệ.** Hiện mô tả/thông số skill đang trỏ chuột; đọc PlayerUpgradeStats và data/property weapon.

**Trường / lifecycle.** Bốn TMP_Text, mouseOffset=(20,-20), Canvas serialized; Awake cache RectTransform/CanvasGroup, tự tìm text theo tên, lấy Canvas cha, tắt interactable/raycast và ẩn object. Show nhận slot, lấy owner hoặc Player.Instance, resolve upgrades và cả bảy weapon, gọi GetAreaData/GetBallData, rồi Populate theo PlayerSkillType. ForceRebuildLayoutImmediate trước khi bật tooltip và UpdatePosition.

**Các nhánh dữ liệu.** PopulateArea/Ball lấy giá trị cấu hình và áp nâng cấp qua PlayerUpgradeStats; các nhánh Blood, BloodArea, Lightning, Lightning2, Sword đọc property runtime đã tính nâng cấp. Mỗi nhánh đặt tên, level, mô tả và chỉ số; nếu weapon/data chưa cấu hình thì hiện Not configured. GetSkillLevel fallback 1 nếu không có upgrade component.

Hide(slot) chỉ ẩn nếu đúng active slot; Hide() ẩn bất kể slot; Refresh gọi Show lại slot hiện tại. UpdatePosition đọc Mouse.current, đổi screen point sang local Canvas point, cộng mouseOffset, lật sang phía còn chỗ khi sát cạnh và clamp tooltip trong Canvas. FindChildRecursive/GetAreaData/GetBallData là helper.

**Setup / rủi ro.** GamePlay có SkillTooltip dưới Canvas và các text đã gán; Canvas serialized null nhưng Awake tìm Canvas cha. Cần Mouse.current để bám chuột; nếu thiếu chuột/RectTransform/Canvas, nội dung có thể hiện nhưng vị trí không cập nhật. Mô tả là chuỗi tĩnh trong code; số liệu đọc từ component/data.

**Mã nguồn tiêu biểu.**

```csharp
rectTransform.anchoredPosition = desired;
```

### Upgrades và tiện ích

#### UpgradeData.cs — Assets/Scripts/Upgrades/UpgradeData.cs

**Mục đích và quan hệ.** Định nghĩa hai enum và asset ScriptableObject cho lựa chọn. LevelUpManager chọn asset; PlayerUpgradeStats dùng upgradeType/value để áp dụng và targetWeapon để nhóm level hiển thị.

**Enums.** UpgradeType gồm AreaDamage, AreaSize, AreaAttackSpeed, AreaDuration; BallDamage, BallCount, BallBounce, BallSpeed, BallSize, BallAttackSpeed; BloodDamage, BloodRadius, BloodPull, BloodDuration, BloodCooldown, BloodTickRate; PlayerMaxHealth, PlayerMoveSpeed, PlayerGlobalDamage; LightningDamage, LightningTargets, LightningAttackSpeed, LightningChainSpeed, LightningRange; Lightning2Damage, Lightning2Radius, Lightning2AttackSpeed, Lightning2StrikeCount, Lightning2StrikeSpeed, Lightning2Range; SwordDamage, SwordRange, SwordCooldown, SwordAttackSpeed, SwordArc, SwordKnockback, SwordFinisher; BloodAreaDamage, BloodAreaRadius, BloodAreaDuration, BloodAreaCooldown, BloodAreaTickRate, BloodAreaSlow, BloodAreaCount.

UpgradeTargetWeapon gồm None, Area, Ball, Blood, Lightning, Lightning2, Sword, BloodArea.

**Trường / phương thức.** upgradeName, description, icon là phần hiển thị; upgradeType, value=0.1, targetWeapon là hiệu ứng; maxLevel=0 có nghĩa vô hạn theo Tooltip. HasReachedMaxLevel trả true khi maxLevel>0 và currentLevel>=maxLevel.

**Rủi ro / ghi nhớ.** targetWeapon phân loại level, còn upgradeType quyết định switch effect; asset có thể ghép sai cặp nếu cấu hình không khớp. value được hiểu khác nhau tùy loại.

**Mã nguồn tiêu biểu.**

```csharp
return maxLevel > 0 && currentLevel >= maxLevel;
```

#### PlayerUpgradeStats.cs — Assets/Scripts/Upgrades/PlayerUpgradeStats.cs

**Mục đích và quan hệ.** Runtime store của bonus Player/weapons. Không có Unity callback; LevelUpManager gọi TryApplyUpgrade, weapon/Player đọc getter, PlayerStatsUI lắng nghe StatsChanged.

**Dữ liệu.** Các multiplier ban đầu 1; bonus đếm/số cộng ban đầu 0. Nhóm Area: damage, size, interval, duration. Ball: damage, count, hits, speed, size, cooldown. Blood: damage/radius/pull/duration/cooldown/interval. BloodArea: damage/radius/duration/cooldown/interval/slow/count. Lightning: damage/cooldown/chain delay/range/targets. Lightning2: damage/radius/cooldown/strike interval/range/count. Sword: damage/range/cooldown/animation speed/arc/knockback/finisher. Player có MaxHealthBonus, MovementSpeedMultiplier, GlobalDamageMultiplier. Dictionary<UpgradeData,int> lưu level riêng từng asset.

**API cấp và sự kiện.** GetUpgradeLevel trả 0 nếu null/chưa có. GetSkillLevel cộng level các asset cùng targetWeapon vào base 1. IsMaxed dùng HasReachedMaxLevel. TryApplyUpgrade từ chối null/maxed, gọi ApplyEffect, tăng level rồi StatsChanged?.Invoke; trả bool thành công.

**Công thức helper.** GetAreaDamage/GetBallDamage/GetBloodDamage/GetBloodAreaDamage/GetLightningDamage/GetLightning2Damage/GetSwordDamage nhân multiplier riêng với GlobalDamageMultiplier. Helper khác tính interval/duration/cooldown, range/radius/size, count/hits, speed/pull/slow, arc, animation speed, finisher. Code áp giới hạn: interval/duration tối thiểu 0.01; cooldown 0.05; Ball hits/count >=1; BloodArea slow 0–0.8, areas 1–8; Lightning target/strike >=1; Sword arc 1–360, animation >=0.1, finisher >=1.

**ApplyEffect.** percentageMultiplier=1+max(0,value), attackSpeedMultiplier=1-clamp(value,0,0.95). Switch UpgradeType tương ứng nhân multiplier, cộng bonus count/duration/slow/arc, hoặc PlayerMaxHealth cộng MaxHealthBonus và gọi PlayerHealth.IncreaseMaxHealth(value,true). PlayerMoveSpeed nhân MovementSpeedMultiplier; PlayerGlobalDamage nhân global damage. AttackSpeed các nhóm giảm interval/cooldown bằng multiplier dưới 1.

**Ví dụ / rủi ro / ghi nhớ.** UpgradeData value=0.2 cho damage làm multiplier tăng 1.2 mỗi lần áp dụng. Nếu targetWeapon không khớp upgradeType, effect vẫn chạy nhưng level có thể hiển thị sai nhóm. Một component trên Player chứa bonus; các weapon truy vấn giá trị hiện tại.

**Mã nguồn tiêu biểu.**

```csharp
upgradeLevels[upgrade] = GetUpgradeLevel(upgrade) + 1;
StatsChanged?.Invoke();
```

#### AnimatedObjectDestroy.cs — Assets/Scripts/Utils/AnimatedObjectDestroy.cs

**Mục đích và flow.** Start đọc Animator.GetCurrentAnimatorStateInfo(0).length rồi gọi Destroy(gameObject,length).

**Trường / setup / rủi ro.** animator serialized. Prefab Effect1 có AnimatedObjectDestroy. Cần Animator hợp lệ và state 0 phát clip có độ dài hữu ích; mã không kiểm tra null hoặc clip đang chuyển state. Đây là hẹn giờ theo độ dài state lúc Start, không theo Animation Event.

**Mã nguồn tiêu biểu.**

```csharp
Destroy(gameObject, animator.GetCurrentAnimatorStateInfo(0).length);
```

### Weapons — logic runtime

#### Weapon.cs — Assets/Scripts/Weapons/AreaWeapon/Weapon.cs

**Mục đích và quan hệ.** Bộ kích hoạt vùng AreaWeapon; field prefab/cooldown được gán trên component Weapons trong Famer. Cooldown mặc định 5 giây.

**Flow.** Update chỉ chạy bộ đếm khi scene hiện hành tên GamePlay. Khi spawnCounter đạt cooldown, trừ cooldown và SpawnAreaWeapon. Hàm này Instantiate prefab tại cùng vị trí, làm con của transform Weapon. Không có Start/Awake hay kiểm tra null.

**Setup / rủi ro / ghi nhớ.** Famer có Weapon trên child Weapons và tham chiếu Area Weapon Prefab. Prefab Area có AreaWeaponData cùng collider trigger. cooldown phải >0 và prefab phải gán. Component này chỉ tạo vùng theo thời gian; nâng cấp cooldown không được áp dụng ở đây.

**Mã nguồn tiêu biểu.**

```csharp
if (SceneManager.GetActiveScene().name != "GamePlay")
    return;
```

#### AreaWeapon.cs — Assets/Scripts/Weapons/AreaWeapon/AreaWeapon.cs

**Mục đích và quan hệ.** Vùng sát thương tồn tại có thời hạn; dùng AreaWeaponData, PlayerUpgradeStats và EnemyHealth.

**Trường / lifecycle.** areaWeaponData serialized, Data public getter; enemyTimers lưu timer riêng cho mỗi EnemyHealth; targetScale, timer, upgradeStats là runtime. Start báo lỗi và disable nếu thiếu data; tìm PlayerUpgradeStats một lần; tính size scale, đặt localScale về 0. Update tính duration/scale in/out, tăng timer, nội suy từ 0 tới target rồi co lại và Destroy khi hết.

**Combat flow.** OnTriggerStay2D chỉ nhận tag Enemy trên collider trực tiếp, lấy EnemyHealth cùng GameObject. Tạo timer lần đầu; trừ Time.deltaTime và khi <=0 gọi TakeDamage, đặt interval đã nâng cấp. OnTriggerExit2D xóa timer khi collider rời vùng. AreaWeapon không có OnTriggerEnter2D.

**Trích mã thật.**

```csharp
enemyHealth.TakeDamage(damage);
enemyTimers[enemyHealth] = upgradeStats == null
    ? Mathf.Max(0.01f, areaWeaponData.damageInterval)
    : upgradeStats.GetAreaDamageInterval(areaWeaponData.damageInterval);
```

**Setup / rủi ro / ghi nhớ.** Prefab Assets/Prefabs/Weapons/Area Weapon Prefab.prefab có collider trigger và AreaWeapon, data asset được tham chiếu. Do GetComponent không phải GetComponentInParent, collider Enemy đặt trên child nhưng EnemyHealth ở parent sẽ không được xử lý; đây là giới hạn từ code. Vùng cần collider kích hoạt và Rigidbody2D phù hợp. Prefab vùng xử lý tick damage; Weapon tạo nó.

#### BallWeapon.cs — Assets/Scripts/Weapons/BallWeapon/BallWeapon.cs

**Mục đích và quan hệ.** Theo cooldown tìm Enemy gần nhất trong targetRange rồi bắn loạt projectile; dùng prefab, PlayerUpgradeStats, EnemyHealth và enemyLayer.

**Trường / phương thức.** projectilePrefab, cooldown=3, targetRange=15, enemyLayer, projectileCount=3, spreadAngle=15°, fireImmediately=true serialized. Properties expose prefab/cooldown/range/count/spread; EffectiveCooldown và EffectiveProjectileCount đọc nâng cấp. Start đặt spawnCounter đủ cooldown nếu fireImmediately. Update chỉ ở GamePlay, tăng counter; khi đủ trừ cooldown và TrySpawnBalls. TrySpawnBalls lấy target, tính hướng, tạo số projectile hiệu lực với góc lệch đối xứng, Instantiate rồi gọi Initialize nếu có BallProjectile. FindNearestEnemy dùng Physics2D.OverlapCircleAll theo layer, bỏ enemy null/inactive/chết và duplicate, chọn khoảng cách ngắn nhất. OnDrawGizmosSelected vẽ range.

**Cấu hình / ví dụ / rủi ro.** Scene Famer gán prefab, range=8, layer bit 128, projectileCount=4, spread=15. Không có target thì cooldown vẫn được tiêu thụ. Prefab cần BallProjectile/Rigidbody2D/collider trigger; thiếu script, projectile được tạo nhưng không Initialize. Layer mask phải gồm layer enemy (prefab enemy hiện layer 7).

**Mã nguồn tiêu biểu.**

```csharp
if (spawnCounter >= effectiveCooldown)
{
    spawnCounter -= effectiveCooldown;
    TrySpawnBalls();
}
```

#### BallProjectile.cs — Assets/Scripts/Weapons/BallWeapon/BallProjectile.cs

**Mục đích và quan hệ.** Bay, gây damage rồi phản xạ hướng khi chạm Enemy; tự hủy sau lifetime. Data trong BallProjectileData.

**Trường / lifecycle.** projectileData serialized; Data getter; rb cache, direction khởi đầu Vector2.right, hitCount; upgradeStats; HashSet hitEnemies ngăn đánh cùng Enemy nhiều lần. Awake lấy Rigidbody2D, kiểm tra data (disable nếu thiếu), resolve upgrades và scale. Initialize chuẩn hóa hướng (fallback right), đặt velocity theo GetSpeed, FaceDirection gán transform.right. Start hẹn Destroy sau lifetime tối thiểu 0.01.

**Va chạm.** OnTriggerEnter2D lọc tag Enemy, tìm EnemyHealth parent, chỉ xử lý một lần mỗi enemy; tính damage nâng cấp, gọi TakeDamage, tăng hitCount. Khi đạt maxHits thì Destroy; nếu chưa, tính normal, dùng Vector2.Reflect, cập nhật velocity/hướng và dịch nhẹ khỏi enemy. GetSpeed đọc nâng cấp; FaceDirection xoay projectile.

**Trích mã thật.**

```csharp
direction = Vector2.Reflect(direction, normal).normalized;
rb.linearVelocity = direction * GetSpeed();
FaceDirection();
```

**Setup / rủi ro / ghi nhớ.** Prefab BallProjectile có Rigidbody2D, trigger collider và data asset. HashSet không reset trong projectile (mỗi instance có vòng đời ngắn). Nếu thiếu Rigidbody2D, Initialize dùng rb.linearVelocity và lỗi dù Awake không kiểm tra rb.

#### BloodWeapon.cs — Assets/Scripts/Weapons/BloodWeapon/BloodWeapon.cs

**Mục đích và quan hệ.** Tìm enemy trong tầm và bắn BloodProjectile tới đó; projectile tạo BloodAttack/vortex. Dùng BloodWeaponData, prefab, LayerMask, PlayerUpgradeStats.

**Trường / lifecycle.** bloodProjectilePrefab, bloodAttackPrefab, data, enemyLayer, fireImmediately=true. Awake/Start resolve upgrades. Start báo lỗi và disable nếu thiếu data/projectile/vortex prefab; nếu bắn ngay đặt counter bằng cooldown. Update chỉ ở GamePlay, tăng counter; khi tới hạn trừ cooldown, chọn target gần nhất, SpawnBloodProjectile nếu có. Getter GetCooldown/Damage/DamageInterval/Duration/Radius/PullStrength/MinimumDistance/ProjectileSpeed/TargetRange đọc data và nâng cấp với clamp.

**Tìm và sinh.** FindNearestEnemy OverlapCircleAll theo layer, nhận tag Enemy từ collider hoặc health object, loại inactive/chết/duplicate, chọn gần nhất. SpawnBloodProjectile Instantiate projectile, xác thực component rồi Initialize(target, target position, this). OnDrawGizmosSelected vẽ tầm.

**Trích mã thật.**

```csharp
projectile.Initialize(target, target.transform.position, this);
```

**Setup / rủi ro.** Famer có BloodWeapon trên Weapons và asset/prefab đã gán. Không có target thì counter vẫn tiêu cooldown, không retry nhanh. Layer mask 128 tương ứng Enemy layer 7 trong prefab.

#### BloodProjectile.cs — Assets/Scripts/Weapons/BloodWeapon/BloodProjectile.cs

**Mục đích và quan hệ.** Di chuyển tới đúng target đã chọn; nếu target chết/mất thì đi tới vị trí cuối; khi đến gần tạo BloodAttack.

**Trường / lifecycle.** data, Rigidbody2D, CircleCollider2D, arrivalDistance=0.1, maxLifetime=8; owner, target, lastTargetPosition, projectileSpeed, lifetime, targetInstanceId, initialized, impacted. Awake cache rb/collider và bật isTrigger. Initialize lưu owner/target/ID/vị trí, lấy data/speed từ owner hoặc fallback asset, reset flags. FixedUpdate dùng fixedDeltaTime, kiểm tra fail-safe, cập nhật vị trí target; Impact nếu gần, nếu không MoveTowards và MovePosition (hoặc transform nếu thiếu body).

OnTriggerEnter2D lấy EnemyHealth parent, xác nhận tag/liveness, bỏ qua enemy không phải target khóa rồi Impact. Impact khóa một lần, đặt vị trí, xác thực owner/vortex prefab, Instantiate BloodAttack, gọi Initialize nếu component có, rồi Destroy projectile.

**Trích mã thật.**

```csharp
Vector2 nextPosition = Vector2.MoveTowards(
    currentPosition, destination, projectileSpeed * Time.fixedDeltaTime);
```

**Setup / rủi ro.** Prefab projectile có Rigidbody2D, trigger CircleCollider2D và BloodWeaponData. Initialize có fallback khi owner null nhưng Impact yêu cầu owner và BloodAttackPrefab; fallback không đủ để hoàn thành tấn công.

#### BloodAttack.cs — Assets/Scripts/Weapons/BloodWeapon/BloodAttack.cs

**Mục đích và quan hệ.** Vortex tồn tại trong khoảng thời gian, gây damage theo tick, kéo Enemy bằng Rigidbody2D và chạy animation start/loop/end.

**Trường / khởi tạo.** bloodWeaponData, animator, attackCollider, enemyLayer serialized; damageTimers và enemiesInArea theo EnemyHealth. Awake cache Animator/CircleCollider2D và bật trigger. Initialize nhận owner, ưu tiên Data/runtime getters của BloodWeapon; thiếu data thì disable. Nạp damage/interval/duration/radius/pull/minDistance, set collider radius 0.5, scale theo đường kính radius*2, reset flags/timers, tìm state BloodStart rồi PlayState.

**Flow.** Update chờ animation start hoàn tất bằng normalizedTime hoặc fallback duration, rồi phát BloodLoop. Đủ activeTimer thì BeginEnding, xóa tập enemy, chạy BloodEnd; khi kết thúc hoặc fallback hết thì Destroy. FixedUpdate kéo enemy hợp lệ vào tâm, bỏ qua minimumDistance; entries invalid được xóa. OnTriggerEnter đăng ký; OnTriggerStay trừ timer rồi TakeDamage/reset; OnTriggerExit bỏ enemy/timer. RegisterEnemy/GetEnemy kiểm tra EnemyHealth, tag collider/parent và mask nếu mask khác 0. BeginEnding có guard; HasState/PlayState kiểm tra Animator.

**Trích mã thật.**

```csharp
if (distance <= minimumDistance)
    continue;
Vector2 pullVelocity = toCenter.normalized * pullStrength;
enemyBody.linearVelocity = Vector2.MoveTowards(
    enemyBody.linearVelocity,
    enemyBody.linearVelocity + pullVelocity,
    pullStrength * Time.fixedDeltaTime);
```

**Setup / rủi ro / ghi nhớ.** BloodWeaponPrefab có BloodAttack, trigger CircleCollider2D và Animator Controller. Collider null không làm component disable nên không có trigger damage. Animator cần state BloodStart/BloodLoop/BloodEnd; fallback giữ vòng đời nhưng animation có thể không phát.

#### BloodAreaWeapon.cs — Assets/Scripts/Weapons/BloodAreaWeapon/BloodAreaWeapon.cs

**Mục đích và quan hệ.** Quét enemy, đặt BloodAreaEffect tại vị trí enemy và giới hạn số vùng đang hoạt động. Không tạo projectile; attack là zone đặt xuống.

**Trường / lifecycle.** Data/effect prefab/LayerMask/fireImmediately/noTargetRetryInterval=0.2/debugLogging=true; overlapResults, checkedEnemies, activeAreas tái dùng; ContactFilter2D, upgrades, playerHealth, nextAttackTime và log flags. Awake cấu hình filter trigger và resolve Player. Start xác thực data/effect, đặt lần đầu và log/cảnh báo mask rỗng.

**Flow.** Update chỉ hoạt động ở GamePlay; resolve refs, dừng nếu Player chết, bỏ effect đã xong, chờ cooldown. Nếu đạt active area cap thì retry ngắn. FindNearestEnemy dùng OverlapCircle theo range/filter, loại duplicate/inactive/chết. Nếu có target thì SpawnArea tại vị trí target, gọi Initialize với radius/damage/tick/duration/slow/mask/interval đã chỉnh rồi thêm activeAreas; cooldown bắt đầu. Nếu không có target, retry và chỉ log một lần. Các getter áp nâng cấp; LogEffectPrefabConfiguration kiểm tra SpriteRenderer/Animator; OnDisable kết thúc effect; Gizmo vẽ range.

**Trích mã thật.**

```csharp
effect.Initialize(
    target.transform.position,
    GetAreaRadius(),
    GetDamage(),
    GetDamageInterval(),
    GetDuration(),
    GetSlowPercent(),
    enemyLayer,
    bloodAreaWeaponData.overlapCheckInterval);
```

**Setup / rủi ro.** Famer gán data, prefab BloodAreaEffect và layer 128. Mask rỗng không tìm target; thiếu hai asset bắt buộc khiến script disable. Cap vùng làm đòn mới lùi tới retry.

#### BloodAreaEffect.cs — Assets/Scripts/Weapons/BloodAreaWeapon/BloodAreaEffect.cs

**Mục đích và quan hệ.** Zone đứng yên tại chỗ cast, quét Collider2D định kỳ, gây damage và áp/loại slow bằng Enemy.AddMovementSlow/RemoveMovementSlow.

**Trường / khởi tạo.** animator/debugLogging serialized; overlapBuffer, overlappingEnemies, nextDamageTime, enemiesToRemove tái sử dụng. Initialize đặt world position, clamp radius/damage/interval/duration/slow/check interval, scale visual theo diameter, cấu hình filter layer/trigger, reset state, log và phát Base Layer.BloodAreaLoop. Physics dùng radius trực tiếp theo world unit, không lấy radius từ transform scale.

**Flow.** Update chỉ sau Initialize và trước ended; hết duration thì EndImmediately. Theo overlapCheckInterval, UpdateOverlapsAndDamage dùng Physics2D.OverlapCircle. Enemy mới trong vùng được slow và damage ngay; enemy ở lại nhận tick khi Time.time đạt nextDamageTime. Enemy rời vùng/bị xóa được RemoveSlow và gỡ dictionary. ApplySlow/RemoveSlow tìm Enemy cùng object rồi parent. EndImmediately dọn slow, tắt rồi Destroy; OnDisable cũng dọn.

**Trích mã thật.**

```csharp
if (!nextDamageTime.TryGetValue(enemy, out float nextTick))
{
    ApplySlow(enemy);
    ApplyDamage(enemy);
    nextDamageTime.Add(enemy, now + damageInterval);
}
```

**Setup / rủi ro.** Prefab BloodAreaEffect có SpriteRenderer/Animator và script. Truy vấn overlap không cần collider trên effect. Nếu enemy thiếu component Enemy, damage vẫn có nhưng slow không tác dụng.

#### LightningWeapon.cs — Assets/Scripts/Weapons/LightningWeapon/LightningWeapon.cs

**Mục đích và quan hệ.** Tấn công chuỗi: đánh enemy gần Player rồi tìm enemy gần điểm đánh trước; tạo hình tia LightningEffect pool.

**Trường / lifecycle.** Data/effect prefab/layer/fireImmediately; colliderBuffer và effectPool; upgrades/playerHealth/filter/cooldownTimer. Awake cấu hình filter và refs. Start xác thực data/prefab, cảnh báo mask rỗng và nạp cooldown ban đầu. Update chỉ ở GamePlay, resolve refs, dừng nếu Player chết, đếm cooldown rồi StartCoroutine(RunChain).

**RunChain.** Tạo HashSet riêng mỗi đòn, giữ source và target. Mỗi vòng xác nhận Player/target, lấy effect pool và Initialize từ source tới target. Damage = base * (1-damageReduction)^targetsHit, gọi TakeDamage; target thành source kế. Chờ chainDelay bằng coroutine rồi chọn enemy chưa hit quanh source. Dừng khi đủ MaxTargets hoặc không còn mục tiêu.

FindNearestEnemy dùng OverlapCircle/filter, tag/liveness/range và hit set. GetPooledEffect dùng inactive hoặc Instantiate làm con Weapon; RecycleEffect tắt object. Getter áp upgrades. OnDisable dừng coroutine và tắt pool.

**Trích mã thật.**

```csharp
float damage = GetDamage() *
    Mathf.Pow(1f - GetDamageReductionPerJump(), targetsHit);
nextTarget.TakeDamage(Mathf.Max(0f, damage));
```

**Setup / rủi ro.** Famer gán LightningWeaponData, LightningEffectPrefab và Enemy layer 7. Mask rỗng không tìm target. Nếu playerHealth chưa resolve, IsPlayerAlive trả true; coroutine không biết Player chết.

#### LightningEffect.cs — Assets/Scripts/Weapons/LightningWeapon/LightningEffect.cs

**Mục đích và quan hệ.** Hiển thị một tia nối hai Transform; LightningWeapon cấp endpoint và tái sử dụng effect.

**Trường / lifecycle.** spriteRenderer, animator, segmentThickness=0.38; owner/endpoints/fallbacks/remainingDuration/initialized runtime. Awake cache component và đặt SpriteRenderer DrawMode=Tiled, TileMode=Continuous. Initialize lưu owner/endpoint/fallback/thời lượng, Play LightningAttack, cập nhật segment. LateUpdate theo dõi endpoint còn tồn tại, cập nhật midpoint/rotation/size, trừ deltaTime; hết hạn gọi RecycleEffect hoặc SetActive(false). OnDisable reset target/owner.

**Trích mã thật.**

```csharp
spriteRenderer.size = new Vector2(
    Mathf.Max(0.05f, distance),
    Mathf.Max(0.01f, segmentThickness));
```

**Setup / rủi ro.** Prefab LightningEffect có SpriteRenderer, Animator, script. Sprite cần hỗ trợ tiled để kéo dài. Nếu target bị xóa, giữ fallback position cuối. Sát thương do LightningWeapon, effect chỉ là hình ảnh.

#### Lightning2Weapon.cs — Assets/Scripts/Weapons/Lightning2Weapon/Lightning2Weapon.cs

**Mục đích và quan hệ.** Tạo burst nhiều tia đánh xuống mục tiêu; mỗi strike gây sát thương diện rộng tại vị trí khóa và được pool.

**Trường / lifecycle.** Data/strikePrefab/layer/fireImmediately; colliderBuffer, strikePool; upgrades/playerHealth/filter/cooldown. Awake thiết lập filter/refs. Start kiểm tra data/prefab/mask, đặt cooldown. Update chỉ ở GamePlay, dừng nếu Player chết, tăng cooldown; đủ thì StartCoroutine(RunStrikeBurst).

**Flow.** RunStrikeBurst chụp strikeCount/interval lúc đầu, giữ HashSet selectedTargets. Mỗi lượt tìm target gần Player chưa chọn (nếu hết enemy duy nhất thì fallback target gần nhất), khóa vị trí, lấy pooled strike, bật root, Initialize với damage/radius/layer. Sau mỗi lượt chờ interval. FindNearestEnemy dùng OverlapCircle/filter/tag/health/range. GetPooledStrike lấy inactive hoặc Instantiate; RecycleStrike tắt root. Getter áp nâng cấp. OnDisable dừng coroutine và tắt pool.

**Trích mã thật.**

```csharp
strike.Initialize(this, lockedImpactPosition, GetDamage(),
    GetImpactRadius(), enemyLayer);
```

**Setup / rủi ro.** Famer gán data, strike prefab và Enemy layer 7. Không có target thì cooldown đã tiêu thụ. Sát thương không nằm trong Update mà được Animation Event gọi trên Lightning2Strike.

#### Lightning2Strike.cs — Assets/Scripts/Weapons/Lightning2Weapon/Lightning2Strike.cs

**Mục đích và quan hệ.** Visual strike đã pool; tại impact truy vấn vùng và gọi EnemyHealth.TakeDamage tối đa một lần mỗi enemy.

**Trường / lifecycle.** animator, visual, impactRoot, animationState="Base Layer.Lightning2Strike", failSafeLifetime=1; colliderBuffer/damagedEnemies; owner/filter/damage/radius/elapsed/flags. Awake cache animator/renderer/root. Initialize lưu weapon/damage/radius/filter, reset state, đặt root tại lockedImpactPosition, phát state và animator.Update(0).

ApplyImpactDamage guard initialized/impactApplied; OverlapCircle quanh impactRoot theo radius/layer, lọc tag/liveness/duplicate, gọi TakeDamage. Đây là Animation Event tại frame va chạm. Update theo normalizedTime hoặc failSafeLifetime rồi ReturnToPool; OnDisable reset.

**Trích mã thật.**

```csharp
public void ApplyImpactDamage()
{
    if (!initialized || impactApplied)
        return;
    impactApplied = true;
}
```

**Đã xác minh / rủi ro.** Prefab có component và animatorState; Lightning2Strike.anim chứa event ApplyImpactDamage. Nếu event bị bỏ, object vẫn hết hạn/về pool nhưng không gây damage. Event trùng bị guard.

#### SwordWeapon.cs — Assets/Scripts/Weapons/SwordWeapon/SwordWeapon.cs

**Mục đích và quan hệ.** Tìm mục tiêu rồi chạy combo bốn đòn qua SwordSlashGroup và clip; dùng SwordWeaponData/PlayerUpgradeStats.

**Trường / lifecycle.** data/slashPrefab/enemyLayer/fireImmediately=true/acquireRetryInterval=0.2. Awake cấu hình filter/refs. Start xác thực data/prefab, cảnh báo layer rỗng, Instantiate một slash group làm con Weapon rồi tắt; set cooldown ban đầu.

**Flow.** Update ngừng combo ngoài GamePlay; resolve refs và dừng nếu Player chết. Khi chưa combo tích cooldown. Khi đủ và hết retry, tìm enemy gần nhất, khóa hướng, bật group, chạy RunCombo. Coroutine lặp stage 0..3, truyền damage/range/arc/speed; stage 3 thêm final multiplier/knockback; chờ IsSlashComplete và interval giữa đòn. Cuối cùng tắt group và FinishAttack đặt cooldown 0. FindNearestEnemy dùng overlap/filter/range; getters áp upgrades. StopCombo dừng coroutine, cancel group, tắt; gọi khi disable/chuyển scene/chết.

**Trích mã thật.**

```csharp
bool isFinisher = stage == 3;
bool started = slashGroup.BeginSlash(
    this, stage, lockedDirection, GetDamage(), GetAttackRange(),
    GetSlashArc(), GetAnimationSpeed(),
    isFinisher ? GetFinalSlashDamageMultiplier() : 1f,
    isFinisher ? GetKnockbackStrength() : 0f,
    swordWeaponData.slashForwardOffset, swordWeaponData.spriteAngleOffset);
```

**Setup / rủi ro.** Famer gán SwordWeaponData, SwordSlashPrefab, Enemy layer 7; prefab có bốn con stage 0–3. Cần clip và Animation Event. UNITY_EDITOR chỉ bọc code vẽ Gizmo arc.

#### SwordSlashGroup.cs — Assets/Scripts/Weapons/SwordWeapon/SwordSlashGroup.cs

**Mục đích và quan hệ.** Điều phối bốn SwordSlash reusable, giữ thông số hit hiện tại và tìm enemy trong cung kiếm.

**Trường / lifecycle.** RequiredSlashCount=4; slashEffects array 4; buffer/hashset/stageIndicesFound/filter; owner/activeSlash/direction/stats/flags. Awake cache children, bật trigger filter. BeginSlash xác thực owner/stage/đủ stage, chọn child, tắt effect khác, lưu thông số, set filter/hit set, đặt vị trí/rotation, bật child rồi gọi SwordSlash.BeginSlash. Nếu lỗi thì HandleSlashFinished(false).

ApplyImpact được SwordSlash gọi từ Animation Event. Tính origin/range/arc, dot product giới hạn cung, OverlapCircle; lọc tag/health/range/góc, chỉ hit mỗi enemy một lần mỗi stage, TakeDamage(damage*multiplier). Finisher AddForce impulse nếu Rigidbody2D Dynamic. HandleSlashFinished trả trạng thái và tắt child. Cancel dừng stage/effects. CacheSlashEffects tìm child nếu thiếu; HasFourSlashEffects yêu cầu từng StageIndex 0–3 duy nhất. OnDisable Cancel.

**Trích mã thật.**

```csharp
float minimumDot = impactArc >= 360f
    ? -1f
    : Mathf.Cos(impactArc * 0.5f * Mathf.Deg2Rad);
```

**Setup / rủi ro.** SwordSlashPrefab có root group và bốn con stage 0,1,2,3. Thiếu/duplicate stage khiến BeginSlash thất bại. Thiếu impact event thì animation không gây damage.

#### SwordSlash.cs — Assets/Scripts/Weapons/SwordWeapon/SwordSlash.cs

**Mục đích và quan hệ.** Chạy clip của một stage và báo hit/completion cho SwordSlashGroup.

**Trường / lifecycle.** SlashStateHashes là Base Layer.SwordSlash1–4; stageIndex Range 0–3, animator/visual serialized; group, elapsed, failSafeDuration, state hash và flags. Awake cache component. BeginSlash xác thực group/animator/index, reset state, đặt animator.speed tối thiểu 0.1, Play hash và Update(0), xác nhận đúng state rồi tính fail-safe từ clip length/speed. ApplySlashDamage chỉ gọi một lần rồi group.ApplyImpact(this).

Update xử lý group/animator bị tắt hoặc state bị ngắt bằng Finish(false); normalizedTime>=1 thì Finish(true); fail-safe cũng thoát. Finish reset speed và gọi HandleSlashFinished. Cancel và OnDisable reset trạng thái.

**Trích mã thật.**

```csharp
if (!isPlaying || damageEventRaised || attackGroup == null)
    return;
damageEventRaised = true;
attackGroup.ApplyImpact(this);
```

**Đã xác minh / rủi ro.** Bốn clip SwordSlash1–4 có Animation Event ApplySlashDamage. Nếu event thiếu, stage có thể hoàn tất mà không gây damage. visual được cache nhưng không dùng trong logic hiện tại.

### ScriptableObject dữ liệu vũ khí

#### AreaWeaponData.cs — Assets/Scripts/Weapons/SO/AreaWeaponData/AreaWeaponData.cs

**Mục đích và trường.** Asset menu Data/Weapon Data/Area Weapon. duration=3, damage=10, damageInterval=0.5, scaleInTime=0.3, scaleOutTime=0.3. AreaWeapon đọc cấu hình khi chạy.

**Trích đoạn thật.**

```csharp
[Min(0.01f)] public float duration = 3f;
[Min(0f)] public float damage = 10f;
```

**Flow / rủi ro.** AreaWeapon clamp duration/interval; scaleIn/out điều khiển hiệu ứng co giãn. Asset AreaWeaponData.asset gán vào prefab. Inspector có thể override default.

#### BallProjectileData.cs — Assets/Scripts/Weapons/SO/BallWeaponData/BallProjectileData.cs

**Mục đích và trường.** Asset Data/Weapon Data/Ball Projectile, speed=5, lifetime=5, damage=10, maxHits=2. BallProjectile đọc velocity, lifetime, damage và số hit.

**Trích đoạn thật.**

```csharp
[Min(0.01f)] public float speed = 5f;
[Min(1)] public int maxHits = 2;
```

**Setup / rủi ro.** Asset được gán trên BallProjectile prefab. Runtime giới hạn maxHits tối thiểu 1; asset này không điều khiển projectileCount, thuộc BallWeapon.

#### BloodAreaWeaponData.cs — Assets/Scripts/Weapons/SO/BloodAreaWeaponData/BloodAreaWeaponData.cs

**Mục đích và trường.** Asset Blood Area: damage=10, cooldown=5, targetRange=8, areaRadius=2.5, duration=3, damageInterval=0.5, slowPercent=0.2, maxActiveAreas=2, overlapCheckInterval=0.1.

**Trích đoạn thật.**

```csharp
[Range(0f, 0.8f)] public float slowPercent = 0.2f;
[Min(1)] public int maxActiveAreas = 2;
```

**Flow / setup.** BloodAreaWeapon đọc thông số attack; BloodAreaEffect dùng check interval. Famer gán asset. LayerMask/prefab nằm trên component chứ không ở asset.

#### BloodWeaponData.cs — Assets/Scripts/Weapons/SO/BloodWeaponData/BloodWeaponData.cs

**Mục đích và trường.** Asset Blood: damage=8, cooldown=6, damageInterval=0.5, duration=3, radius=2.5; pullStrength=2.5, minimumDistance=0.35; projectileSpeed=8, targetRange=12; start/end fallback animation duration=0.25.

**Trích đoạn thật.**

```csharp
[Min(0f)] public float pullStrength = 2.5f;
[Min(0.01f)] public float projectileSpeed = 8f;
```

**Flow / setup.** BloodWeapon dùng combat config; BloodProjectile dùng speed/target range data; BloodAttack dùng tick/radius/animation timing. Owner truyền asset và runtime values.

#### LightningWeaponData.cs — Assets/Scripts/Weapons/SO/LightningWeaponData/LightningWeaponData.cs

**Mục đích và trường.** Chain attack: damage=10, cooldown=4, targetRange=8, maxTargets=4, chainDelay=0.2, damageReductionPerJump=0.2; effectDuration=1.

**Trích đoạn thật.**

```csharp
[Min(1)] public int maxTargets = 4;
[Range(0f, 1f)] public float damageReductionPerJump = 0.2f;
```

**Flow / setup.** LightningWeapon dùng combat values; LightningEffect dùng visual duration. Damage suy giảm bằng lũy thừa trong weapon, không lưu state vào asset.

#### Lightning2WeaponData.cs — Assets/Scripts/Weapons/SO/Lightning2WeaponData/Lightning2WeaponData.cs

**Mục đích và trường.** Thunder Strike: damage=30, cooldown=4, targetRange=10, impactRadius=2, strikeCount=1, strikeInterval=0.25.

**Trích đoạn thật.**

```csharp
[Min(1)] public int strikeCount = 1;
[Min(0f)] public float strikeInterval = 0.25f;
```

**Flow / setup.** Weapon chụp count/interval khi bắt đầu burst; mỗi strike chụp damage/radius lúc Initialize. Famer gán asset; Animation Event điều khiển thời điểm sát thương.

#### SwordWeaponData.cs — Assets/Scripts/Weapons/SO/SwordWeaponData/SwordWeaponData.cs

**Mục đích và trường.** Asset kiếm: damage=15, attackRange=2.5, comboCooldown=3, slashInterval=0.15, slashArc=120; knockbackStrength=1, finalSlashDamageMultiplier=1.5; animationSpeed=1, slashForwardOffset=0.75, spriteAngleOffset=0.

**Trích đoạn thật.**

```csharp
[Tooltip("Damage multiplier applied to Slash4 only.")]
[Min(1f)] public float finalSlashDamageMultiplier = 1.5f;
```

**Flow / setup.** SwordWeapon đọc combat/placement; SlashGroup đọc knockback/arc. Famer gán asset. Slash4 mới nhận final multiplier.

## C. Các luồng game đầu-cuối

### 1. Khởi tạo Player, state, input và chuyển động

Khi Famer được nạp, Player trong scene có tag Player, Animator, Rigidbody2D, PlayerInput, PlayerInputHandler, Player, PlayerHealth, PlayerExperience, PlayerUpgradeStats và DontDestroy. Player.Awake cache các component, tạo PlayerStateMachine và state Idle/Move; các component chỉ số đọc cùng PlayerData.asset. Player.Start gọi Initialize(IdleState), state Idle đặt velocity 0 và phát animation Idle.

PlayerInput của scene dùng action map GamePlay; action Movement được nối tới PlayerInputHandler.OnMoveInput. Method lưu Vector2 rồi làm tròn từng trục. Mỗi Player.Update gọi LogicUpdate trên state; Idle chuyển Move khi có trục khác 0. Mỗi Player.FixedUpdate gọi PhysicsUpdate; Move chuẩn hóa hướng rồi đặt velocity theo MovementSpeed. Khi không còn input, Move.LogicUpdate chuyển lại Idle, state mới sẽ đặt velocity về 0 và phát animation Idle.

```mermaid
stateDiagram-v2
    [*] --> Idle: Player.Start / Initialize
    Idle --> Move: LogicUpdate / input x != 0 hoặc y != 0
    Move --> Idle: LogicUpdate / input = 0
    Move --> Move: FixedUpdate / normalized input * MovementSpeed
```

### 2. Spawn enemy, truy đuổi, va chạm và chết

GamePlay.EnemySpawner.Update chọn wave hiện tại và tạo prefab tại một trong bốn cạnh. Prefab có tag Enemy, Enemy/EnemyHealth và EnemyData. Enemy.FixedUpdate hướng velocity tới Player; Update lật hình theo hướng Player.

Va chạm trực tiếp Enemy.OnCollisionEnter2D với tag Player gây PlayerHealth.TakeDamage(contactDamage), rồi gọi EnemyHealth.Kill ngay nếu component đó tồn tại. Vì vậy va chạm này không trừ HP của Enemy qua TakeDamage; nó giết thẳng Enemy theo logic hiện tại. Tấn công vũ khí thì gọi EnemyHealth.TakeDamage(damage), hiện DamageText và chỉ Kill khi CurrentHealth<=0. Kill cộng XP đúng một lần, tạo destroy effect nếu gán và xóa Enemy.

```mermaid
flowchart LR
    S[EnemySpawner.Update] --> W[Wave hiện tại]
    W --> I[Instantiate enemyPrefab tại cạnh ngẫu nhiên]
    I --> E[Enemy.Awake / Enemy.FixedUpdate]
    E --> P[Đuổi Player]
    P --> C{Va chạm Player?}
    C -- Có --> D[PlayerHealth.TakeDamage]
    D --> K[EnemyHealth.Kill trực tiếp]
    P --> A[Vũ khí gọi EnemyHealth.TakeDamage]
    A --> H{CurrentHealth <= 0?}
    H -- Có --> K
    K --> X[PlayerExperience.AddExperience]
    K --> Z[Effect nếu có và Destroy Enemy]
```

### 3. HP, chết Player và health bar

PlayerHealth.Start nạp HP từ PlayerData. Enemy va chạm gọi TakeDamage; PlayerUpgradeStats có thể gọi IncreaseMaxHealth(true). HealthBarUI.Start lấy PlayerHealth một lần, rồi Update đồng bộ Slider và text. Khi HP đạt 0, PlayerHealth đặt IsDead=true rồi tắt GameObject Player. Spawner và weapon scripts kiểm tra IsDead; các weapon là con Player nên cũng bị tắt. UI object nằm riêng trong scene vẫn có thể đọc component reference và hiển thị HP bằng 0.

Luồng chuyển scene không có hồi sinh: Player inactive không được GameObject.FindGameObjectWithTag("Player") tìm thấy; SceneSpawnManager chỉ dịch chuyển Player đang tìm được. Đây là giới hạn được suy ra từ API và flow mã, không phải kết quả Play Mode đã chạy.

### 4. XP, level-up, chọn và áp dụng nâng cấp

EnemyHealth.Kill lấy PlayerExperience và gọi AddExperience. AddExperience xử lý cả nhiều level trong một vòng while, sau mỗi level phát event LevelUp(level). LevelUpManager đăng ký event, lọc asset null/maxed, chọn ngẫu nhiên tối đa choicesPerLevel asset khác nhau, pause bằng Time.timeScale=0 và Configure các thẻ. Button gọi callback SelectUpgrade; PlayerUpgradeStats.TryApplyUpgrade cập nhật field runtime rồi phát StatsChanged. Hệ số này được Player, weapon và tooltip đọc ở lần cập nhật kế tiếp; PlayerMaxHealth còn tăng HP hiện hành theo IncreaseMaxHealth. Nếu nhiều level xảy ra trong khi UI mở, pendingLevelUps xếp lần lựa chọn kế tiếp.

```mermaid
flowchart LR
    E[EnemyHealth.Kill] --> XP[PlayerExperience.AddExperience]
    XP --> L{XP vượt ngưỡng?}
    L -- Có --> EV[LevelUp.Invoke]
    EV --> M[LevelUpManager.HandleLevelUp]
    M --> R[Resources/Upgrades và lọc maxed]
    R --> UI[Thẻ LevelUpChoiceUI]
    UI --> SEL[SelectUpgrade]
    SEL --> U[PlayerUpgradeStats.TryApplyUpgrade]
    U --> S[StatsChanged]
    S --> REFRESH[PlayerStatsUI / tooltip]
    U --> W[Player và weapon đọc multiplier]
```

### 5. Bảng chỉ số, skill slot và tooltip

PlayerStatsUI bật InputActionReference khi enabled. InputAction ToggleStats được khai báo trên Tab trong Assets/PlayerInput.inputactions; scene gán reference. Khi mở panel, PlayerStatsUI resolve Player và component, cập nhật chỉ số theo refreshInterval bằng unscaledDeltaTime. Skill slot được sinh theo component weapon đang có dưới Player, cấp skill lấy từ PlayerUpgradeStats, icon thường đọc SpriteRenderer trong prefab. SkillSlotUI nhận pointer enter/exit và gọi SkillTooltipUI.Show/Hide. Tooltip đọc config và multiplier hiện tại, sau đó đổi vị trí để nằm trong Canvas quanh chuột.

GamePlay scene xác nhận LevelUpManager/PlayerStatsUI/SkillTooltipUI đã có tham chiếu chính. Riêng ExperienceBarUI có hai text trùng cùng một fileID, vì vậy phần XP dạng chữ bị Level ghi đè như mô tả ở mục UI.

### 6–7. Vòng đời từng nhóm vũ khí và khác biệt giữa logic/data

| Nhóm | Data → owner/kích hoạt → effect/đạn → tìm mục tiêu và damage → cleanup |
|---|---|
| Area | AreaWeaponData.asset → Weapon.Update theo cooldown ở GamePlay → Instantiate Area Weapon Prefab làm con Weapon → collider OnTriggerStay2D tìm EnemyHealth trực tiếp, damage theo timer → AreaWeapon co giãn rồi Destroy. Do là child của Weapon/Player, vùng có thể di chuyển theo Player trong thời gian sống. |
| Ball | BallProjectileData.asset trên projectile prefab; volley config (cooldown/count/range/spread) ở BallWeapon → BallWeapon tìm enemy gần nhất bằng OverlapCircleAll → tạo nhiều BallProjectile, gọi Initialize → OnTriggerEnter2D damage và reflect sang hướng mới, tối đa maxHits → hết hit hoặc lifetime thì Destroy. |
| BloodArea | BloodAreaWeaponData.asset → BloodAreaWeapon quét enemy gần nhất trong layer/range → đặt BloodAreaEffect không parent tại tọa độ target và truyền snapshot thông số → effect overlap scan damage theo tick, slow Enemy → hết duration hoặc owner disable thì dọn slow và Destroy. |
| Blood | BloodWeaponData.asset → BloodWeapon chọn target và tạo BloodProjectile → projectile homing tới target đã khóa (hoặc điểm cuối) → Impact tạo BloodAttack → vortex trigger damage theo tick và kéo địch → animation/fallback kết thúc rồi Destroy. |
| Lightning | LightningWeaponData.asset → LightningWeapon cooldown/coroutine chọn chuỗi mục tiêu → LightningEffect được pool để nối source-target; sát thương được weapon gọi trực tiếp, giảm mỗi jump → effect theo dõi endpoints rồi recycle khi hết duration. Không có projectile/collision damage. |
| Lightning2 | Lightning2WeaponData.asset → Lightning2Weapon tạo burst strike nhắm mục tiêu khác nhau nếu có → Lightning2Strike pool khóa tọa độ → Animation Event ApplyImpactDamage overlap vùng và gây damage mỗi Enemy một lần → animation normalizedTime/fail-safe trả object về pool. |
| Sword | SwordWeaponData.asset → SwordWeapon tìm target và khóa hướng → SwordSlashGroup bật Slash1–4 → từng clip gọi ApplySlashDamage event, group truy vấn hình tròn + cung, damage một lần mỗi địch mỗi stage; Slash4 có finisher/knockback → tắt group, bắt đầu cooldown. |

MonoBehaviour weapon là hành vi runtime: timer, lựa chọn target, coroutine, physics query, pool, damage và cleanup. ScriptableObject weapon data là cấu hình dùng chung. Cấu hình nào không nằm ở data thì vẫn ở owner: ví dụ Weapon cooldown cho Area và BallWeapon projectileCount/targetRange/enemyLayer. BallProjectileData chỉ điều khiển từng quả cầu. Những nâng cấp không sửa asset; PlayerUpgradeStats giữ multiplier trong runtime.

```mermaid
flowchart TB
    subgraph Config["Asset cấu hình ScriptableObject"]
      A[AreaWeaponData]
      B[BallProjectileData]
      C[BloodWeaponData]
      D[BloodAreaWeaponData]
      E[LightningWeaponData]
      F[Lightning2WeaponData]
      G[SwordWeaponData]
    end
    subgraph Runtime["MonoBehaviour runtime"]
      WA[Weapon → AreaWeapon]
      WB[BallWeapon → BallProjectile]
      WC[BloodWeapon → BloodProjectile → BloodAttack]
      WD[BloodAreaWeapon → BloodAreaEffect]
      WE[LightningWeapon → LightningEffect]
      WF[Lightning2Weapon → Lightning2Strike]
      WG[SwordWeapon → SwordSlashGroup → SwordSlash]
    end
    A --> WA
    B --> WB
    C --> WC
    D --> WD
    E --> WE
    F --> WF
    G --> WG
    UP[PlayerUpgradeStats] -. multiplier runtime .-> Runtime
```

### 8. Persistence và chuyển scene

Build Settings bật Famer và GamePlay. Famer có Player root mang DontDestroy; child Weapons giữ chung. MenuTele.OnClickStart gọi LoadScene("GamePlay"). GamePlay có SpawnPoint/SceneSpawnManager để đặt Player persistent sang tọa độ mới, và CameraFollow2D gán Cinemachine Follow. SceneSpawnManager không tự instantiate Player nếu chạy riêng GamePlay.

## D. Sơ đồ phụ thuộc và tổng hợp

### Phụ thuộc module cấp cao

```mermaid
flowchart TD
    INPUT[Input System] --> PI[PlayerInputHandler]
    PI --> STATE[PlayerStateMachine / Idle / Move]
    PD[PlayerData] --> P[Player / Health / Experience]
    P --> UP[PlayerUpgradeStats]
    SPAWN[EnemySpawner] --> EN[Enemy + EnemyHealth]
    ED[EnemyData] --> EN
    EN --> XP[PlayerExperience]
    XP --> LV[LevelUpManager]
    LV --> UD[UpgradeData]
    LV --> UP
    UP --> WEAPONS[Weapon runtime]
    SO[Weapon ScriptableObjects] --> WEAPONS
    WEAPONS --> EN
    P --> HUD[Health / XP / Stats UI]
    UP --> HUD
    PORTAL[MenuTele] --> SCENE[Famer → GamePlay]
    SCENE --> SPAWN
    SCENE --> CAM[CameraFollow2D / Cinemachine]
```

### State Machine Player

Sơ đồ điều kiện Idle ↔ Move xem mục 1. StateMachine.ChangeState luôn gọi Exit cũ, Enter mới. LogicUpdate đọc input mỗi frame; PhysicsUpdate đặt velocity ở nhịp vật lý. Animation là side effect Animator, không phải nguồn quyết định movement.

## E. Unity Inspector và setup đã xác minh

Các đường dẫn dưới đây là vị trí trong scene/prefab YAML. Khi một trường được tự tìm theo hierarchy, tên con cần khớp chính xác. “Đã xác minh” nghĩa là reference được serialized; không xác nhận hành vi runtime bằng Play Mode.

| Script | GameObject/Prefab location (verified) | Required Component/Reference | Purpose | How to verify |
|---|---|---|---|---|
| Player, PlayerInputHandler, PlayerHealth, PlayerExperience, DontDestroy, PlayerUpgradeStats | Famer.unity, root Player | Tag Player, Animator, Rigidbody2D, PlayerInput/action map GamePlay, PlayerData | Điều khiển và giữ Player/HP/XP qua scene | Mở Famer, kiểm tra component Player; action Movement nối OnMoveInput |
| Weapon, BallWeapon, BloodWeapon, LightningWeapon, Lightning2Weapon, SwordWeapon, BloodAreaWeapon | Famer.unity, child Weapons | Từng prefab/data; enemyLayer bit 128 (layer 7); cooldown/count/range | Kích hoạt bảy loại vũ khí | Inspector child Weapons; so sánh field YAML đã serialized |
| AreaWeapon | Assets/Prefabs/Weapons/Area Weapon Prefab.prefab | AreaWeaponData, collider trigger | Vùng damage theo tick | Component script, trigger collider và data ref |
| BallProjectile | Assets/Prefabs/Weapons/BallProjectile Prefab.prefab | BallProjectileData, Rigidbody2D, trigger collider | Đạn nảy gây damage | Component script, rb/collider/data |
| BloodProjectile | Assets/Prefabs/Weapons/BloodProjectilePrefab.prefab | Rigidbody2D, trigger CircleCollider2D; owner truyền runtime | Đạn tới target | Prefab components và owner refs tại Famer |
| BloodAttack | Assets/Prefabs/Weapons/BloodWeaponPrefab.prefab | Animator, CircleCollider2D trigger, BloodAttack | Vortex damage/pull | Kiểm tra controller và collider |
| BloodAreaEffect | Assets/Prefabs/Weapons/BloodAreaEffectPrefab.prefab | Animator/SpriteRenderer; data truyền từ owner | Zone damage/slow | Prefab; Animation Controller BloodAreaLoop |
| LightningEffect | Assets/Prefabs/Weapons/LightningEffectPrefab.prefab | SpriteRenderer tiled, Animator | Visual segment tia | Prefab và controller LightningAttack |
| Lightning2Strike | Assets/Prefabs/Weapons/Lightning2StrikePrefab.prefab | Animator, event ApplyImpactDamage, impactRoot | Damage AoE tại impact | Clip Lightning2Strike.anim có event cùng tên |
| SwordSlashGroup, SwordSlash | Assets/Prefabs/Weapons/SwordSlashPrefab.prefab | Root group; 4 child stage 0–3; Animator mỗi slash; Animation Events | Combo bốn nhát | Kiểm tra stageIndex và clips SwordSlash1–4 |
| Enemy, EnemyHealth | Assets/Prefabs/Enemy/Enemy1.prefab, Enemy2.prefab, Enemy3.prefab, pikachu.prefab, Boss_Mewtwo.prefab | Tag Enemy, layer 7, Rigidbody2D/collider, EnemyData; DamageText prefab cho HP scripts | Di chuyển, health, death/XP | Mở từng prefab; Boss_Mewtwo chỉ có Enemy, không thấy EnemyHealth trong block đã kiểm tra |
| EnemySpawner | GamePlay.unity, object mang EnemySpawner | 4 wave prefab refs và top/bottom left/right | Tạo wave | Inspector scene; refs đã trỏ Enemy1/2/pikachu/Enemy3 |
| HealthBarUI, ExperienceBarUI | GamePlay.unity, Canvas HUD | Slider và TMP_Text | Hiển thị HP/XP/level | Kiểm tra field refs; sửa trùng text ExperienceBar |
| LevelUpManager, LevelUpChoiceUI | GamePlay.unity Canvas + Assets/Prefabs/LevelUpChoice/Choice1.prefab | Panel, ChoicesContainer, child cards; Resources/Upgrades | Mở lựa chọn khi lên cấp | Pool scene rỗng nên manager sẽ Resources.LoadAll |
| PlayerStatsUI, SkillTooltipUI | GamePlay.unity Canvas/PlayerStatsPanel | ToggleStats InputActionReference, SkillGrid, SkillSlot prefab, tooltip texts | Bảng chỉ số và tooltip | Inspector field và InputAction ToggleStats |
| SkillSlotUI | Assets/Prefabs/SkillSlot/SkillSlot.prefab | Root Image, Icon, LevelText, EventSystem/GraphicRaycaster trong scene | Pointer hover skill | Prefab hierarchy và scene EventSystem |
| DamageText | Assets/Prefabs/UI/DamageText.prefab | TMP_Text | Số damage nổi | Prefab field damageText |
| MenuTele | Famer.unity, portal trigger | teleportUI, sceneToLoad=GamePlay, collider trigger; Button callbacks | Chọn vào game | Kiểm tra OnClickStart/OnClickExit trên Button |
| SceneSpawnManager | GamePlay.unity, SpawnPoint | Player tag | Đặt Player persistent tại điểm spawn | Kiểm tra component trên SpawnPoint |
| CameraFollow2D | GamePlay.unity, CinemachineCamera | CinemachineCamera cùng object; Player tag | Camera theo Player | Kiểm tra Follow được gán runtime ở Start |
| AnimatedObjectDestroy | Assets/Prefabs/Effect/Effect1.prefab | Animator | Tự hủy hiệu ứng | Animator controller và script field |
| Các ScriptableObject data | Assets/Scripts/Enemy/SO/*.asset; Player/SO/Data/PlayerData.asset; Weapons/SO/*/*.asset | Giá trị Inspector có thể override code defaults | Cấu hình enemy/player/vũ khí | Mở asset đúng GUID tham chiếu từ prefab/scene |

Các vị trí khác không được gắn sẵn trong scene/prefab đã kiểm tra cần xác minh trực tiếp trong Inspector trước khi dùng. Các yêu cầu component/collider được suy ra từ API và callback của script nếu hàng chưa ghi reference YAML cụ thể.

## F. Rà soát kỹ thuật (không sửa mã)

### Điểm tổ chức tốt

- Tách dữ liệu và hành vi: EnemyData/PlayerData/WeaponData là asset riêng; nâng cấp runtime gom vào PlayerUpgradeStats.
- Player có state Idle/Move rõ; input cập nhật trong frame, velocity đặt trong FixedUpdate.
- Nhiều vùng/vũ khí loại enemy trùng lặp bằng HashSet; BloodAreaEffect dọn modifier slow khi enemy rời vùng hoặc effect tắt.
- LevelUpManager và PlayerStatsUI unsubscribe các event khi disable. Lightning/Sword dừng coroutine khi component tắt.
- Các prefab projectile/effect được hủy hoặc pool; LightningEffect và Lightning2Strike dùng pool, giảm Instantiate lặp.

### Vấn đề đã xác nhận trong repository

| Mức | Bằng chứng | Tác động |
|---|---|---|
| Cấu hình scene xác nhận | GamePlay.unity serialized cùng fileID 174102612 cho ExperienceBarUI.experienceText và levelText. | XP text bị ghi đè bởi Level text mỗi Update; thanh Slider vẫn cập nhật. |
| Hành vi code xác nhận | Enemy.OnCollisionEnter2D gọi EnemyHealth.Kill sau khi gây contact damage cho Player. | Enemy có EnemyHealth chết khi va chạm, bất kể CurrentHealth. Đây là behavior hiện tại; cần cân nhắc nếu không chủ đích. |
| Hành vi code xác nhận | Weapon.SpawnAreaWeapon Instantiate với transform parent là Weapon. | Area prefab con Weapon/Player và sẽ đi cùng parent; zone không cố định world position. Có thể đúng thiết kế, có thể không. |
| Hành vi code xác nhận | PlayerHealth.TakeDamage gọi gameObject.SetActive(false); SceneSpawnManager chỉ tìm Player bằng FindGameObjectWithTag. | Không có luồng bật lại/restart Player trong script được đọc; inactive Player không được tìm để đặt spawn. |

### Rủi ro tiềm năng theo điều kiện

- Player.Awake không kiểm tra Animator/InputHandler/Rigidbody2D/Data sau GetComponent; state có thể lỗi nếu setup thiếu. Singleton Instance cũng không được clear trong OnDestroy.
- EnemySpawner truy cập waves[waveNumber] trước khi kiểm tra list/count. Wave null hoặc reference prefab/edge null có thể làm luồng hỏng.
- EnemyHealth.ShowDamage giả định damageTextPrefab khác null khi Canvas tồn tại. PlayerHealth/EnemyHealth không lọc damage âm.
- BallProjectile.Awake không disable khi thiếu Rigidbody2D, nhưng Initialize dùng rb. linearVelocity.
- AreaWeapon.OnTriggerStay2D tìm EnemyHealth trên cùng collider object, không lên parent; enemy child collider cần component tại chỗ hoặc sẽ không nhận damage.
- Nhiều script phụ thuộc tag Enemy/Player và layer mask; Enemy prefab hiện layer 7/tag Enemy, weapon layer mask serialized là bit 128. Đổi tag/layer phải cập nhật cấu hình.
- Lightning2/Sword phụ thuộc Animation Event đã xác minh. Clip/Controller thay đổi nhưng event bị mất sẽ để animation chạy mà bỏ damage. Fail-safe chỉ thu hồi object, không tự áp sát thương.
- LevelUpManager luôn trả Time.timeScale về 1 khi đóng/disable; nếu có hệ pause khác cùng hoạt động, trạng thái pause đó không được khôi phục.
- Các component thường đọc asset ScriptableObject và chỉ cập nhật runtime fields. Mã đã đọc không ghi bonus vào asset; nếu sau này thay đổi asset ở runtime thì dữ liệu asset có thể được chia sẻ giữa consumer.
- UI HealthBar/ExperienceBar giữ component Player lấy ở Start. Nếu Player bị thay bằng instance khác khi chuyển scene, các UI đó không resolve lại; PlayerStatsUI và LevelUpManager có logic resolve lại riêng.

### Cải tiến tùy chọn theo mức ảnh hưởng

1. Sửa reference ExperienceBarUI trong GamePlay để dùng hai TMP_Text riêng; dễ kiểm chứng nhất.
2. Quyết định rõ va chạm Enemy–Player có chủ ý giết Enemy trực tiếp hay cần trừ HP Enemy.
3. Thêm kiểm tra cấu hình cho các component bắt buộc, prefab/layer/wave list để lỗi Inspector hiện rõ sớm.
4. Xác định Area effect có cần đứng yên hay theo Player; nếu đứng yên thì không parent nó vào Weapon.
5. Gom resolve Player refs/guard singleton và quy ước layer/tag để lifecycle scene ổn định hơn.
6. Cân nhắc pause state có owner/ref count để một manager không vô tình resume hệ thống pause khác.

## G. Thuật ngữ và lộ trình học

### Glossary

| Thuật ngữ | Nghĩa trong project này |
|---|---|
| MonoBehaviour | Base class cho component gắn vào GameObject, nhận callback Unity. |
| ScriptableObject | Asset cấu hình như PlayerData, EnemyData, WeaponData, UpgradeData. |
| Prefab | Mẫu GameObject được Instantiate khi cần projectile, effect, Enemy hoặc UI card. |
| SerializeField | Lưu private field vào scene/prefab để gán qua Inspector. |
| State machine | Bộ quản lý state hiện thời và thứ tự Exit/Enter. |
| Event / Action | Cơ chế C# thông báo LevelUp/StatsChanged cho consumer đăng ký. |
| Coroutine | Hàm IEnumerator có thể yield qua frame, dùng cho chuỗi đòn. |
| Rigidbody2D | Component vật lý 2D; ở đây velocity được cập nhật trong FixedUpdate. |
| Collider2D / Trigger | Vùng va chạm; callback OnTrigger* không đẩy vật thể như collision thường. |
| LayerMask | Bộ lọc layer cho Physics2D overlap query. |
| Instantiate / Destroy | Tạo bản sao từ prefab và đánh dấu object để xóa. |
| Time.deltaTime | Thời gian giữa frame; dùng cho timer/update. |
| Time.fixedDeltaTime | Bước thời gian vật lý; dùng trong projectile/pull. |
| HashSet | Tập hợp không lặp, dùng để tránh hit cùng Enemy nhiều lần. |
| Dictionary | Bản đồ khóa-giá trị, ví dụ timer theo từng EnemyHealth. |
| Object pool | Giữ object tắt để bật lại thay vì tạo/xóa liên tục. |
| Animation Event | Method gọi tại thời điểm cụ thể trong clip; Lightning2/Sword dùng để gây damage. |
| UnityEvent | Callback serialized trong Inspector; PlayerInput/Button scene đang nối method qua cơ chế này. |
| Singleton | Truy cập một instance qua static property Player.Instance. |
| normalizedTime | Tiến trình animation clip; giá trị >=1 nghĩa đã qua một lượt. |

### Checklist học theo thứ tự

1. Player và PlayerData: component, singleton, Rigidbody2D.
2. PlayerInputHandler và Input Actions.
3. Enemy/EnemyHealth/EnemySpawner: collision, trigger, tag, layer.
4. PlayerHealth rồi PlayerExperience: trạng thái HP, event, vòng while lên level.
5. UI: serialized reference, Slider/TMP, lifecycle và pointer event.
6. UpgradeData/PlayerUpgradeStats: enum, switch, dictionary, multiplier.
7. Weapon đơn giản trước (Area/Ball), sau đó Blood, Lightning, Lightning2, Sword.
8. ScriptableObject/prefab/scene wiring, animation events, pool và cleanup.

### Tự kiểm tra: 12 câu hỏi và đáp án

1. Player bắt đầu ở state nào? **IdleState**, trong Player.Start gọi StateMachine.Initialize.
2. Movement action gọi method nào? **PlayerInputHandler.OnMoveInput**, được nối trong Famer PlayerInput.
3. Vì sao di chuyển chéo không nhanh hơn? **PlayerMoveState.PhysicsUpdate chuẩn hóa vector trước khi nhân MovementSpeed.**
4. Enemy va vào Player có trừ HP của Enemy không? **Không theo code hiện tại; nó gọi PlayerHealth.TakeDamage rồi EnemyHealth.Kill.**
5. XP thưởng được cộng ở đâu? **EnemyHealth.Kill gọi PlayerExperience.AddExperience.**
6. Một lần AddExperience có thể lên nhiều cấp không? **Có, dùng while và trừ từng ngưỡng.**
7. LevelUpManager lấy pool từ đâu khi field rỗng? **Resources.LoadAll<UpgradeData>("Upgrades").**
8. Nâng cấp max health có hồi HP ngay không? **Có, ApplyEffect gọi IncreaseMaxHealth(value,true).**
9. BallWeaponData có cấu hình số quả cầu không? **Không; data asset điều khiển projectile; count nằm ở BallWeapon và nâng cấp.**
10. LightningWeapon gây damage bằng trigger của effect không? **Không; coroutine của LightningWeapon gọi TakeDamage, effect chỉ vẽ tia.**
11. Điều gì kích hoạt damage cho Lightning2 và Sword? **Animation Event ApplyImpactDamage hoặc ApplySlashDamage trong clip.**
12. Vì sao XP text HUD bị mất? **GamePlay gán experienceText và levelText cùng một TMP_Text, lần ghi Level chạy sau lần ghi XP.**

## H. Bảng coverage theo yêu cầu

52/52 tệp C# trong phạm vi hiện diện và đã đọc. Cột section trỏ tới nhóm giải thích ở phần B; đường dẫn là path repository thực tế. Giới hạn xác minh chung: YAML scene/prefab đã đọc nhưng không chạy Unity Play Mode; data value có thể được asset override source defaults.

| Tệp được yêu cầu | Tình trạng | Section đã ghi | Giới hạn xác minh riêng |
|---|---|---|---|
| Enemy/SO/EnemyData.cs | Có | B. EnemyData | Giá trị asset cụ thể có thể override default source |
| Enemy/Enemy.cs | Có | B. Enemy.cs | Component/prefab tùy cấu hình scene |
| Enemy/EnemyHealth.cs | Có | B. EnemyHealth.cs | Canvas được tìm runtime |
| Enemy/EnemySpawner.cs | Có | B. EnemySpawner.cs | Wave refs xác minh ở GamePlay YAML |
| Player/PlayerStats/PlayerExperience.cs | Có | B. PlayerExperience.cs | Không chạy Play Mode |
| Player/PlayerStats/PlayerHealth.cs | Có | B. PlayerHealth.cs | Không có luồng hồi sinh trong script được đọc |
| Player/SM/PlayerStateMachine/Player.cs | Có | B. Player.cs | Animation Controller không chạy xác nhận |
| Player/SM/PlayerStateMachine/PlayerState.cs | Có | B. PlayerState.cs | Không có |
| Player/SM/PlayerStateMachine/PlayerStateMachine.cs | Có | B. PlayerStateMachine.cs | Không có |
| Player/SM/PlayerStates/SubStates/PlayerIdleState.cs | Có | B. PlayerIdleState.cs | Tên Animator state cần giữ đúng |
| Player/SM/PlayerStates/SubStates/PlayerMoveState.cs | Có | B. PlayerMoveState.cs | Tên parameters cần giữ đúng |
| Player/SM/PlayerStates/SuperStates/PlayerGroundStates.cs | Có | B. PlayerGroundStates.cs | Không có |
| Player/SO/Data/PlayerData.cs | Có | B. PlayerData.cs | Asset có thể ghi đè default |
| Player/PlayerInputHandler.cs | Có | B. PlayerInputHandler.cs | PlayerInput config đã xem trong Famer |
| PlayerNotDestroy_Camera/CameraFollow2D.cs | Có | B. CameraFollow2D.cs | Follow được gán tại runtime |
| PlayerNotDestroy_Camera/DontDestroy.cs | Có | B. DontDestroy.cs | Không có hồi sinh |
| PlayerNotDestroy_Camera/SceneSpawnManager.cs | Có | B. SceneSpawnManager.cs | Chỉ đặt vị trí |
| MenuTeleport/MenuTele.cs | Có | B. MenuTele.cs | Button/trigger refs đã xác minh Famer |
| UI/DamageText/DamageText.cs | Có | B. DamageText.cs | TMP_Text cần đúng prefab |
| UI/ExperienceBar/ExperienceBarUI.cs | Có | B. ExperienceBarUI.cs | Hai text trùng ref trong scene |
| UI/HealthBar/HealthBarUI.cs | Có | B. HealthBarUI.cs | Cần các UI refs non-null |
| UI/LevelUpChoiceUI.cs | Có | B. LevelUpChoiceUI.cs | Hierarchy name-sensitive |
| UI/LevelUpManager.cs | Có | B. LevelUpManager.cs | Pool nạp runtime từ Resources |
| UI/PlayerStatsUI.cs | Có | B. PlayerStatsUI.cs | InputActionReference đã serialized |
| UI/SkillSlotUI.cs | Có | B. SkillSlotUI.cs | Pointer phụ thuộc EventSystem |
| UI/SkillTooltipUI.cs | Có | B. SkillTooltipUI.cs | Vị trí phụ thuộc Mouse.current/Canvas |
| Upgrades/PlayerUpgradeStats.cs | Có | B. PlayerUpgradeStats.cs | Runtime values khởi đầu mới mỗi component |
| Upgrades/UpgradeData.cs | Có | B. UpgradeData.cs | Asset mapping có thể cấu hình lệch enum |
| Utils/AnimatedObjectDestroy.cs | Có | B. AnimatedObjectDestroy.cs | Animator state 0 phải hợp lệ |
| Weapons/AreaWeapon/AreaWeapon.cs | Có | B. AreaWeapon.cs | Collider direct GetComponent |
| Weapons/AreaWeapon/Weapon.cs | Có | B. Weapon.cs | Generic cooldown không nâng cấp |
| Weapons/BallWeapon/BallProjectile.cs | Có | B. BallProjectile.cs | Rigidbody2D cần có |
| Weapons/BallWeapon/BallWeapon.cs | Có | B. BallWeapon.cs | LayerMask phải khớp enemy |
| Weapons/BloodAreaWeapon/BloodAreaEffect.cs | Có | B. BloodAreaEffect.cs | Animator state đã xem prefab/controller |
| Weapons/BloodAreaWeapon/BloodAreaWeapon.cs | Có | B. BloodAreaWeapon.cs | Layer mask phụ thuộc scene |
| Weapons/BloodWeapon/BloodAttack.cs | Có | B. BloodAttack.cs | State names/fallback timing |
| Weapons/BloodWeapon/BloodProjectile.cs | Có | B. BloodProjectile.cs | Owner prefab ref cần thiết ở impact |
| Weapons/BloodWeapon/BloodWeapon.cs | Có | B. BloodWeapon.cs | Data/prefabs serialized trong Famer |
| Weapons/Lightning2Weapon/Lightning2Strike.cs | Có | B. Lightning2Strike.cs | Animation Event đã xác minh clip |
| Weapons/Lightning2Weapon/Lightning2Weapon.cs | Có | B. Lightning2Weapon.cs | Data/prefab/layer serialized trong Famer |
| Weapons/LightningWeapon/LightningEffect.cs | Có | B. LightningEffect.cs | Sprite cần tiled visual |
| Weapons/LightningWeapon/LightningWeapon.cs | Có | B. LightningWeapon.cs | Data/prefab/layer serialized trong Famer |
| Weapons/SO/AreaWeaponData/AreaWeaponData.cs | Có | B. AreaWeaponData.cs | Asset có thể override defaults |
| Weapons/SO/BallWeaponData/BallProjectileData.cs | Có | B. BallProjectileData.cs | Asset có thể override defaults |
| Weapons/SO/BloodAreaWeaponData/BloodAreaWeaponData.cs | Có | B. BloodAreaWeaponData.cs | Asset có thể override defaults |
| Weapons/SO/BloodWeaponData/BloodWeaponData.cs | Có | B. BloodWeaponData.cs | Asset có thể override defaults |
| Weapons/SO/Lightning2WeaponData/Lightning2WeaponData.cs | Có | B. Lightning2WeaponData.cs | Asset có thể override defaults |
| Weapons/SO/LightningWeaponData/LightningWeaponData.cs | Có | B. LightningWeaponData.cs | Asset có thể override defaults |
| Weapons/SO/SwordWeaponData/SwordWeaponData.cs | Có | B. SwordWeaponData.cs | Asset có thể override defaults |
| Weapons/SwordWeapon/SwordSlash.cs | Có | B. SwordSlash.cs | Animation Events đã xác minh clips |
| Weapons/SwordWeapon/SwordSlashGroup.cs | Có | B. SwordSlashGroup.cs | 4 stage prefab đã xác minh |
| Weapons/SwordWeapon/SwordWeapon.cs | Có | B. SwordWeapon.cs | Data/prefab/layer serialized trong Famer |

Các lớp bổ sung được đưa vào flow vì được tham chiếu trực tiếp: MenuTele, CameraFollow2D, DontDestroy, SceneSpawnManager, PlayerUpgradeStats, UpgradeData và các component effect/projectile. Chúng đều là mã source có trong repository.

