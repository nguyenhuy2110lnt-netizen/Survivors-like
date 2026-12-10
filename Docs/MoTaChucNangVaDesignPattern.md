# Chức năng hiện có và design pattern

Tài liệu này tổng hợp hành vi từ các script Unity trong `Assets/Scripts`. Mỗi hệ thống được mô tả theo ba câu hỏi: làm gì, dựa vào điều kiện/dữ liệu nào để quyết định, và cấu trúc nào trong code tương ứng với design pattern. Đây là phân tích mã nguồn; chưa chạy Play Mode. Các trường serialized trong scene, prefab và ScriptableObject có thể ghi đè giá trị mặc định trong code.

## 1. Vòng chơi tổng quát

Game có ba scene chính: `Menu`, `Famer` và `GamePlay`.

1. Menu nạp `Famer`. Người chơi có thể thu thập vật phẩm, chặt cây, làm đất, gieo trồng và xây dựng.
2. Cổng trong `Famer` mở giao diện vào sinh tồn. `SceneTransitionFlow` nạp `GamePlay` theo kiểu additive, giữ scene nông trại đang tải để bảo toàn cây trồng, công trình, đồ rơi và hotbar nông trại.
3. Trong `GamePlay`, quái xuất hiện theo wave và tự đuổi Player. Vũ khí tự tìm mục tiêu, tấn công theo quy tắc riêng; hạ quái cấp XP.
4. Đạt ngưỡng XP sẽ mở chọn nâng cấp. Player chết thì Game Over; chọn về nông trại sẽ chuyển scene ngược lại và hồi HP.

## 2. Player, điều khiển và trạng thái

| Chức năng | Cách làm và điều kiện quyết định | Pattern/cấu trúc |
|---|---|---|
| Di chuyển | `PlayerInputHandler` nhận Vector2 từ Input System, làm tròn mỗi trục thành -1/0/1. `PlayerIdleState` chuyển sang Move khi có input; `PlayerMoveState` chuẩn hóa vector nên đi chéo không nhanh hơn đi thẳng. Tốc độ là `PlayerData.movementVelocity × nâng cấp tốc độ × buff tốc độ tạm thời`. | **State**: `PlayerStateMachine` gọi `Exit`/`Enter` khi đổi Idle, Move, Hoe, Axe hoặc Water. **Component composition**: Player phối hợp Rigidbody2D, Animator, Input, HP và các controller. |
| Hướng nhìn / hướng dùng công cụ | `FacingDirection` cập nhật khi input có độ lớn bình phương > 0.01; nếu đứng yên thì giữ hướng trước. Hoe/Axe/Water chọn một trong bốn hướng bằng cách so sánh độ lớn trục X và Y. | Dữ liệu input được tách khỏi hành vi trạng thái; không có một “movement strategy” riêng có thể thay nóng. |
| Cuốc, rìu, tưới | Controller nhận click chuột khi đúng scene, đúng dụng cụ đang chọn, không kéo UI, không bị khóa và con trỏ không nằm trên UI. Player chuyển vào state hoạt ảnh, dừng di chuyển; Animation Event quyết định thời điểm áp dụng tác động. Hết hoạt ảnh thì trả về Idle/Move tùy input. | Cùng dùng **State** của Player; callback Animation Event đóng vai trò thời điểm commit hành động. |
| Tương tác cửa | Input tương tác được gom tới `LateUpdate` để kiểm tra trạng thái pointer UI đã cập nhật; `HouseDoorController` chọn cửa gần nhất trong tầm tương tác. Cửa không đóng khi Player còn trong lối đi. | **Observer/event** cho input Unity; controller cửa quản lý state đóng/mở riêng. |

## 3. Quái, chiến đấu và tiến trình sinh tồn

### Quái và wave

`EnemySpawner` đếm thời gian bằng `Time.deltaTime`; đủ `spawnInterval` thì tạo prefab wave hiện tại tại một trong bốn cạnh bản đồ. Khi đủ `enemiesPerWave`, chuyển wave, tăng nhịp spawn và quay vòng danh sách. Giá trị thật phụ thuộc cấu hình wave trong Inspector.

`Enemy` lấy hướng tới `Player.Instance` và đặt vận tốc Rigidbody2D trong `FixedUpdate`. `EnemyData` cấp tốc độ, sát thương chạm, HP/phần thưởng XP/hiệu ứng chết cho các component dùng nó. `EnemyHealth` trừ HP; HP <= 0 thì chết một lần, tạo hiệu ứng và cộng XP.

Quy tắc chạm hiện tại trong `Enemy.OnCollisionEnter2D` là chạm Player sẽ gây damage cho Player rồi gọi `EnemyHealth.Kill()` trực tiếp. Tức là code hiện tại cũng loại Enemy khỏi màn chơi khi nó va vào Player, thay vì chỉ làm Player mất HP.

### Các vũ khí

Các vũ khí hoạt động tự động; mỗi script có timer, truy vấn physics, giới hạn target và công thức sát thương riêng. Mục tiêu thường được lọc bằng `LayerMask` Enemy và `EnemyHealth`.

| Vũ khí | Cách chọn mục tiêu và tác động |
|---|---|
| Area | `Weapon` đếm cooldown rồi tạo vùng `AreaWeapon`; collider vùng tìm Enemy ở trong và gây sát thương theo tick đến khi hết thời lượng. |
| Ball | `BallWeapon` tìm Enemy gần nhất trong `targetRange`, bắn một loạt projectile. Mỗi quả gây damage khi va chạm rồi đổi hướng; `maxHits` và lifetime giới hạn số lần chạm/vòng đời. |
| Blood | Khóa mục tiêu gần trong tầm, bắn projectile đuổi theo nó. Khi đến nơi tạo vortex gây damage theo tick và kéo Enemy bằng Rigidbody2D. |
| Blood Area | Chọn các Enemy gần Player và đặt vùng tại vị trí mục tiêu. Mỗi vùng gây damage định kỳ và áp slow; giới hạn số vùng đang hoạt động. |
| Lightning | Chọn Enemy gần Player đầu tiên, sau đó lần lượt chọn Enemy gần vị trí vừa đánh nhưng chưa trúng, trong tầm và tối đa số target cấu hình. Damage giảm theo mỗi lần nhảy. |
| Lightning 2 | Tạo một hoặc nhiều strike nhắm mục tiêu trong tầm; mỗi impact gây damage theo vùng bán kính cấu hình, mỗi Enemy tối đa một hit trong strike đó. |
| Sword | Chọn mục tiêu/hướng đánh trong tầm rồi chạy combo bốn nhát. Animation Event mở thời điểm gây damage; nhát cuối có multiplier và knockback riêng. |

Thông số gốc nằm trong các `*WeaponData` ScriptableObject; một số thông số như số đạn/cấu hình wave nằm ngay trên component owner. `PlayerUpgradeStats` cung cấp multiplier runtime. Hiệu ứng Lightning/Lightning 2 được tái sử dụng; `SwordSlashGroup` cũng giữ các slash stage có sẵn.

### HP, XP, level và nâng cấp

- Player nhận damage qua `PlayerHealth`. Khi HP <= 0, `IsDead` bật, input và hotbar bị khóa, buff tạm hết hạn/xóa, các component triển khai `IPlayerDeathHandler` được yêu cầu dừng; `GameOverUI` nghe event `Died`, pause game và hiện nút về nông trại.
- Quái chết cấp XP qua `PlayerExperience`. Công thức ngưỡng là `baseExperienceToNextLevel × experienceMultiplier^(level - 1)`. Vòng `while` xử lý cả trường hợp một lần nhận XP vượt nhiều level.
- Mỗi level phát event `LevelUp`. `LevelUpManager` lọc các `UpgradeData` còn hiệu lực/chưa đạt max, chọn ngẫu nhiên số lựa chọn cấu hình, pause trong lúc chờ chọn và áp nâng cấp bằng `PlayerUpgradeStats`.
- `UpgradeData` xác định loại, target vũ khí, lượng tăng và max level. `PlayerUpgradeStats` giữ level/runtime multiplier trong dictionary; vũ khí đọc các getter tính damage, cooldown, tầm, kích thước, tốc độ, số mục tiêu… tùy loại.
- `PlayerStatsUI`, health/XP bars và tooltip đọc state hiện tại để hiển thị; các event như `StatsChanged` làm mới UI khi chỉ số đổi.

## 4. Nông trại: đất, cây trồng và cây gỗ

### Làm đất và trồng trọt

`FarmSoilManager` đổi vị trí chuột từ world sang ô của Tilemap. Ô chỉ hợp lệ nếu tile nền nằm trong allow-list `tillableInnerSoilTiles`; tile viền/trang trí bị loại. Trạng thái đất được lưu theo ô bằng `Dictionary<Vector3Int, SoilCellState>` và tile overlay trên Tilemap.

| Hành động | Điều kiện quyết định |
|---|---|
| Cuốc | Scene là `Famer`; cuốc đang chọn; ô trong `maximumHoeRange`; tile nằm trong danh sách đất cuốc được; ô chưa cày; Player không ở state công cụ khác; đã mở kỹ năng Hoe. Đất chỉ được đánh dấu cày tại Animation Event impact. |
| Gieo | Hạt đang chọn phải khớp `CropData.SeedItemData`; kỹ năng Farming đã mở; đất ở đúng `RequiredSoilState`; chưa có crop tại cell; trong tầm gieo; asset/prefab hợp lệ. Hạt bị trừ sau khi crop khởi tạo và được đăng ký thành công. |
| Tưới | Đang chọn watering can; cây cần nước; trong tầm tưới; Player hoàn thành animation tưới. `TryWater()` mới bắt đầu đồng hồ tăng trưởng. |
| Thu hoạch | Click cây trong tầm; cây đã được tưới và thời gian tăng trưởng đạt `TotalGrowthDuration`; tạo đủ item reward trước, sau đó mới gỡ crop và reset đất về chưa cày. |

`CropManager` lập chỉ mục crop theo ô. `CropData` định nghĩa item hạt/thu hoạch, bốn sprite giai đoạn, thời lượng, số lượng harvest và trạng thái đất yêu cầu. Crop tăng trưởng bằng `Time.time`; tăng trưởng dừng khi không ở scene Famer và tiếp tục đúng phần thời gian còn lại khi quay lại.

### Chặt cây và nhặt gỗ

`FarmTreeSpawnManager` duy trì số cây tối đa bằng cách chọn ngẫu nhiên các cell hợp lệ trong Tilemap nền. Cell phải là đất, có lề đủ một ô quanh thân, không phải đất trồng, tile bị chặn, collider chiếm chỗ hoặc crop. Số cây, số lần thử, loại cây và footprint là cấu hình Inspector.

Khi rìu được chọn, `AxeController` lấy hướng đang nhìn; tại Animation Event, `CircleCastAll` tìm thân cây gần nhất trong tầm. Nếu collider chặn gần hơn cây thì nhát đó không chặt. Mỗi lần chặt tạo đủ item gỗ ở vị trí an toàn rồi mới giảm `remainingChops`; về 0 thì cây bị xóa. `FarmTreeData` quyết định sprite thân/lá, cỡ cây, số hit và lượng gỗ mỗi hit. Tán cây mờ khi Player đi trong trigger phía trước.

## 5. Vật phẩm, hotbar và buff

`ToolData` là mô tả item dùng chung: ID, loại, hình, stack, có thể thả hay không, hồi máu và buff. `ToolHotbarManager` quản lý hotbar Farm 8 ô và Gameplay 5 ô; role + scene quyết định manager nào nhận input và item nào được phép vào.

- Chọn ô bằng phím số hoặc con lăn chuột. Kéo thả có thể đổi chỗ trong hotbar và chuyển một số loại vật phẩm giữa hai hotbar theo quy tắc role.
- `ItemPickupController` quét collider trong bán kính theo chu kỳ, lọc layer/item/scene, rồi thử thêm vào hotbar. Item chỉ bắt đầu bay về Player khi inventory còn chỗ; nếu thêm thất bại thì item trở lại mặt đất.
- `ItemDropController` tìm vị trí an toàn trước khi tạo world drop; hotbar chỉ trừ item sau khi drop tạo thành công. `WorldItem` có delay/lifetime, hoạt ảnh nảy/nhặt và cờ chặn nhặt lại ngay nếu item vừa rơi sát Player.
- Gameplay consumable chỉ dùng khi item đang chọn, không pause/khóa tương tác, không click UI, và còn hiệu ứng có thể áp dụng. Hồi máu bị chặn khi đầy HP; buff theo loại chỉ số và thời lượng. Buff cùng loại làm mới thời gian, giữ multiplier mạnh hơn thay vì cộng dồn; hết hạn thì `PlayerUpgradeStats` tính lại multiplier.

`InventoryChanged` và `SelectionChanged` là event để UI/pickup/controller cập nhật khi dữ liệu hotbar đổi. Vật liệu xây dựng được tiêu thụ theo `ItemId`, kiểm tra tổng số lượng trước khi trừ nhiều slot.

## 6. Kỹ năng nông trại và mở khóa

`FarmSkillBoardSettings` nạp từ `Resources/FarmSkills/FarmSkillBoardSettings`. Asset chứa kỹ năng hai tab và số điểm ban đầu/điểm nhận mỗi level. `FarmSkillProgress` lưu ID kỹ năng đã học cùng điểm hiện có; mỗi level Player cộng điểm theo settings; học cần asset hợp lệ, chưa học và đủ điểm.

Các ID cố định trong `FarmSkillIds` khóa Building, Hoe, Axe, Farming và bốn vũ khí (Lightning, Lightning 2, Sword, Blood Area). Controller của hành động kiểm tra `FarmSkillAccess.RequireLearned` trước khi chạy; nếu chưa học thì phát âm thanh/thông báo. Hiện phần kiểm tra trong `TryLearn` không có luật prerequisite giữa các kỹ năng: quyết định chính là ID hợp lệ, chưa học và đủ điểm.

## 7. Xây dựng và tương tác nhà

`BuildingMenuUI` nạp `BuildingData` từ `Resources/Buildings/Furniture`, tạo slot UI. Chọn món chuyển `BuildingPlacementController` sang placement mode, tạo ghost preview; chuột đổi cell qua Camera → mặt phẳng nền → Grid/Tilemap. Con lăn chọn biến thể sprite; tường/cửa sổ có thể tự đổi biến thể theo hàng xóm.

Ghost chuyển xanh/đỏ tùy kiểm tra vị trí và nguyên liệu. Đặt được khi mọi cell trong footprint qua các điều kiện sau:

- Có bề mặt nền đi được (hoặc sàn gỗ hỗ trợ cho các bộ phận cấu trúc) nếu asset yêu cầu; không nằm trên tile Block.
- Không đè đất/crop được bảo vệ trừ khi `AllowOnFarmCells` bật; không trùng cùng loại floor/roof; cửa không bị thay bằng cửa khác.
- Đồ treo tường phải có wall/window hỗ trợ. Collider đặc không được chặn bởi Player, vật thể hay công trình khác, ngoại trừ các kiểu chồng lớp được luật xây dựng cho phép.
- Có đủ từng nguyên liệu theo `BuildingData.CraftingRequirements`. Sau khi tạo/cấu hình object hoặc tile floor thành công mới trừ inventory.

Đặt floor dùng Tilemap sàn; các phần còn lại là prefab `BuildingPiece` + `BuildingInstance`. Click giữa để phá; code trả lại phần trăm nguyên liệu đã tiêu thụ theo cấu hình refund. Cửa mở/đóng theo animation frame, đổi collider ở frame đi qua; roof controller gom các mái kề nhau và fade khi Player bước vào vùng nội thất.

## 8. Scene, camera, UI và âm thanh

- `DontDestroy` giữ Player qua chuyển cảnh; `Player.Instance` là điểm truy cập runtime. `CameraFollow2D` gán Cinemachine Follow cho Player. `SceneSpawnManager` xử lý vị trí xuất hiện.
- `SceneTransitionFlow` là bộ điều phối tĩnh: kiểm soát pha chuyển, nạp scene additive, đổi active scene/EventSystem/camera, ẩn-hiện world/UI Farm và dọn scene khi quay lại. `GameOverUI` gọi đường về Farm; Player hồi đầy HP sau chuyển thành công.
- UI còn có bảng kỹ năng/tooltip, menu xây dựng, hotbar/tooltip vật phẩm, level-up cards, HUD HP/XP, thông báo kỹ năng và prompt cửa. Phần lớn UI đọc component dữ liệu hiện tại hoặc đăng ký event thay vì tự sở hữu luật gameplay.
- `BackgroundMusic` tạo một music player persistent. `GameSfxPlayer` cung cấp các hàm phát SFX tĩnh cho các sự kiện như trồng, tưới, nhặt đồ, đánh, chọn skill, đặt công trình và chuyển scene.

## 9. Design pattern đang được dùng

| Pattern | Vị trí và ý nghĩa | Mức độ |
|---|---|---|
| **State** | `PlayerStateMachine` cùng `PlayerState` và state Idle/Move/Hoe/Axe/Water đóng gói logic theo trạng thái, có `Enter`/`Exit`/`LogicUpdate`/`PhysicsUpdate`. | Dùng trực tiếp, rõ ràng nhất. |
| **Observer / event** | `PlayerExperience.LevelUp`, `PlayerHealth.Died/HealthChanged`, `PlayerUpgradeStats.StatsChanged`, `FarmSkillProgress.Changed`, `ToolHotbarManager.InventoryChanged/SelectionChanged`; UI và hệ thống khác subscribe/unsubscribe. | Dùng trực tiếp bằng C# events và Unity callbacks. |
| **Singleton** | `Player.Instance`, `BuildingPlacementController.Instance`, `FarmTreeSpawnManager.Instance`, `BackgroundMusic` giữ một instance; `ToolHotbarManager` giữ static instance riêng cho từng role. | Dùng trực tiếp nhưng rải nhiều biến thể; `FarmSkillAccess` có thêm kiểu service locator bằng cách tìm/tạo component. |
| **Data-driven / ScriptableObject** | `PlayerData`, `EnemyData`, weapon data, `UpgradeData`, `ToolData`, `CropData`, `FarmTreeData`, `BuildingData`, `FarmSkillData` tách thông số khỏi hành vi. | Mẫu kiến trúc Unity phổ biến; không đồng nghĩa tự động với Strategy hay Flyweight. |
| **Factory/spawner kiểu đơn giản** | EnemySpawner, CropManager, FarmTreeSpawnManager, ItemDropController, BuildingPlacementController và weapon owners tạo prefab qua `Instantiate`. | Factory-like creation; chưa có một interface/abstract factory chung. |
| **Object Pool** | `LightningWeapon` tái dùng LightningEffect; `Lightning2Weapon` tái dùng strike/impact objects; `SwordSlashGroup` giữ trước các stage slash và bật/tắt. | Pool viết riêng cho từng vũ khí, không dùng một pool framework chung. |
| **Component composition** | Gameplay ghép nhiều MonoBehaviour trên Player, Enemy, crop, item, door và building; các script lấy component liên quan qua `GetComponent`/Inspector references. | Cấu trúc mặc định của Unity, hiện diện xuyên suốt. |

Không thấy một lớp Strategy/Command/MVC chung cho toàn game. Mỗi vũ khí có class riêng và các hành vi riêng nên dễ sửa từng loại, nhưng đổi thuật toán vũ khí lúc runtime không được trừu tượng hóa qua interface Strategy. Tương tự, thao tác xây nhà là gameplay placement; bản thân nó không phải Builder design pattern.

## 10. File nên đọc theo từng chức năng

- Player và State: `Assets/Scripts/Player/SM/PlayerStateMachine/Player.cs`, `Assets/Scripts/Player/SM/PlayerStateMachine/PlayerStateMachine.cs`, `Assets/Scripts/Player/SM/PlayerStates/`.
- Sinh tồn/combat: `Assets/Scripts/Enemy/`, `Assets/Scripts/Weapons/`, `Assets/Scripts/Player/PlayerStats/`, `Assets/Scripts/Upgrades/`.
- Farm/crop/tree: `Assets/Scripts/Farming/`, `Assets/Scripts/Items/`, `Assets/Scripts/Tools/`.
- Xây dựng/nhà: `Assets/Scripts/Buildings/`.
- Mở khóa/UI/scene: `Assets/Scripts/Skills/`, `Assets/Scripts/UI/`, `Assets/Scripts/MenuTeleport/`, `Assets/Scripts/PlayerNotDestroy_Camera/`.
