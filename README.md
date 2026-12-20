1232312321321# GameProject_1 — 2.5D 像素风游戏工程说明

## 一、2.5D 的实现思路

工程使用「3D 世界 + 2D 精灵」的方式实现 2.5D：

| 元素 | 做法 |
| --- | --- |
| 相机 | `Camera3D` 透视投影，绕 X 轴 `-45°` 俯视 |
| 地面 | 水平放置的 `PlaneMesh`，用 shader 按世界坐标平铺图块 |
| 角色 / 建筑 / 植物 | `Sprite3D` 固定 `-45°` 倾角，不随相机转动 |
| 缩放基准 | 场景/敌人老素材 16 像素 = 1 格 = 1 世界单位（`pixel_size = 1/16`）；玩家新素材 48 像素 = 1 世界单位（`pixel_size = 1/48`） |
| 遮挡关系 | 由 3D 深度缓冲自动处理，无需手写 Y 排序 |

因为相机在 -45° 俯视，地面图块在画面上会被纵向压缩，形成“地面向远处延伸”的立体感；精灵统一向后倾 45°，在画面中心与视线垂直，像素画不会被压扁，离开中心时则通过透视自然产生角度变化，保留立体感。

---

## 二、目录结构

```
Main.tscn                         主场景（关卡）
scenes/
  Player.tscn                     玩家角色场景（含胶囊 Hurtbox / AttackHitbox / 头顶血条）
  Enemy.tscn                      敌人场景（AI 追击攻击、胶囊 Hurtbox / AttackHitbox / 头顶血条）
  Prop.tscn                       通用道具场景（建筑 / 树木 / 石头 / 杂物）
scripts/
  Player.cs                       角色控制器（移动 / 跳跃 / 攻击，血量无限）
  Enemy.cs                        敌人 AI（追击 / 攻击 / 受伤）
  EnemySpawner.cs                 敌人生成器（每秒在玩家周围生成一个敌人）
  HealthBar.cs                    人物头顶血条
  BlobShadow.cs                   角色脚下椭圆阴影（跳起时缩小变淡）
  FollowCamera.cs                 -45° 跟随相机
  Prop.cs                         道具自动配置（对齐 / 碰撞）
shaders/
  tiled_ground.gdshader           地面图块平铺 shader
assets/                           自定义素材目录（当前为占位图，可直接覆盖）
  characters/                     角色图集
  buildings/                      建筑
  nature/                         树木 / 灌木 / 石头
  props/                          小杂物
  ground/                         地面图集
The Fan-tasy Tileset (Free) 1.5.11/   原始美术素材（仅作备份，游戏已不再引用）
```

---

## 三、素材替换规范（自定义 PNG）

场景里所有贴图都指向 `assets/`，**文件名和尺寸是接口**：把你的图改成下表的名字、覆盖同名文件即可生效，不需要改场景。

### 1. 角色（`assets/characters/`）

玩家（新素材 `Character/Gamer`，30 帧长动画）：

| 文件名 | 画布尺寸 | 帧布局 | 单帧尺寸 | 源素材 |
| --- | --- | --- | --- | --- |
| `player_idle.png` | 3840 × 512 | 30 列 × 4 行 | 128 × 128 | `Character/Gamer/preview_idle.png` |
| `player_walk.png` | 3840 × 512 | 30 列 × 4 行 | 128 × 128 | `Character/Gamer/preview_walk.png` |
| `player_attack.png` | 3840 × 512 | 30 列 × 4 行 | 128 × 128 | `Character/Gamer/preview_punch.png` |

敌人（老素材，保持原样）：

| 文件名 | 画布尺寸 | 帧布局 | 单帧尺寸 |
| --- | --- | --- | --- |
| `enemy_idle.png` | 160 × 192 | 4 列 × 4 行 | 40 × 48 |
| `enemy_walk.png` | 160 × 192 | 4 列 × 4 行 | 40 × 48 |
| `enemy_attack.png` | 240 × 192 | 6 列 × 4 行 | 40 × 48 |

- 帧与帧之间**不能留空隙、不能加边框**，整张图被均匀切成对应列数 × 4 行。
- 行 = 朝向，两套素材的行顺序不同：
  - 玩家新素材（`Player.tscn` / `Player.cs`）：第 1 行下（正面）、第 2 行上（背面）、第 3 行左、第 4 行右；
  - 敌人老素材（`Enemy.tscn` / `Enemy.cs`）：第 1 行左、第 2 行右、第 3 行上（背面）、第 4 行下（正面）。
- 列 = 动画帧：
  - 玩家：待机 / 行走各 30 列，从左到右 0→29 循环播放（行走 24 帧/秒，待机呼吸 12 帧/秒）；攻击（Punch）30 列，0→29 顺序播放一遍，36 帧/秒，其中第 11~15 帧（帧号 10~14）拳头完全伸出，为伤害判定生效帧。
  - 敌人：待机 / 行走 4 列循环，行走 9 帧/秒，待机固定用第 1 帧；攻击（Slash）6 列，14 帧/秒，第 2~4 帧（帧号 1~3）为伤害判定生效帧。
- 每个单帧里角色**脚底对齐本格底边、水平居中**，四周留出透明余量：老素材 40 × 48 里角色本体约占 17 × 35 像素；新素材 128 × 128 里角色本体约占 36 × 108 像素（底部约 10 像素透明留白）。
- 单帧尺寸可以换，但**行数固定 4 行**；换尺寸后角色在画面里的大小会跟着变，需要同步改对应场景的 `Sprite → pixel_size` 和胶囊尺寸。帧的左右居中偏移已由脚本按 `贴图宽度 / 列数` 自动计算，无需手改 `offset`。
- 缩放基准：敌人老素材 `16 像素 = 1 世界单位`（`pixel_size = 1/16`）；玩家新素材用 `48 像素 = 1 世界单位`（`pixel_size = 1/48 ≈ 0.020833334`），屏幕上角色身高与敌人一致（约 2.2 世界单位）。
- 玩家素材由 `Character/Gamer/preview_idle.png`、`preview_walk.png`、`preview_punch.png` 原样复制覆盖而来（同目录 `preview_knockdown.png` 为击倒动画，当前玩法玩家血量无限、暂未使用）；敌人素材为老素材，默认复用旧图集并通过 `SpriteTint` 染成偏红色。

### 2. 建筑 / 植物 / 杂物（`assets/buildings|nature|props/`）

单帧静态图，透明背景，**底边中点是脚底**（会被摆在原点），水平居中即可。

| 文件 | 建议尺寸 | 文件 | 建议尺寸 |
| --- | --- | --- | --- |
| `buildings/house_1.png` | 88 × 103 | `nature/tree_1.png` | 64 × 63 |
| `buildings/house_2.png` | 157 × 112 | `nature/tree_2.png` | 46 × 63 |
| `buildings/house_3.png` | 180 × 128 | `nature/tree_3.png` | 52 × 92 |
| `buildings/gate.png` | 80 × 96 | `nature/bush_1.png` | 40 × 29 |
| `buildings/well.png` | 56 × 75 | `nature/bush_2.png` | 48 × 16 |
| `props/barrel.png` | 16 × 20 | `nature/rock_1.png` | 28 × 13 |
| `props/crate.png` | 16 × 21 | `nature/rock_2.png` | 15 × 29 |
| `props/lamp_post.png` | 46 × 62 | `props/sign.png` | 24 × 22 |
| `props/bench.png` | 14 × 30 | `props/haystack.png` | 29 × 32 |
| `props/plant.png` | 15 × 11 | `props/basket.png` | 22 × 17 |

- 尺寸不必完全一致，但请**保持相近的画幅比例**：`Prop.cs` 固定 16 像素 = 1 世界单位，图越大物体在世界里就越大；脚底对齐永远是底边中点，不会浮空或入地。
- 改动明显的体积后，记得在 `Main.tscn` 对应道具节点上调 `CollisionSize`（否则碰撞还是旧大小）。

### 3. 地面（`assets/ground/`）

| 文件 | 画布尺寸 | 图集布局 | 使用参数 |
| --- | --- | --- | --- |
| `grass_tileset.png` | 192 × 224 | 12 列 × 14 行，16 × 16 一格 | `atlas_tiles=(12,14)`、`base_tile=(0,8)`、`variant_count=6` |
| `road_tileset.png` | 96 × 224 | 6 列 × 14 行，16 × 16 一格 | `atlas_tiles=(6,14)`、`base_tile=(0,8)`、`variant_count=1` |

- shader 只读取 `base_tile` 那一行往右的若干格，所以草地需要准备 6 个同风格的 16 × 16 变体，土路 1 个即可。
- 如果不想做图集：把整张 `grass_tileset.png` 画成 **单个 16 × 16 草地格**，然后把 `Ground` 材质的 `atlas_tiles` 改成 `(1,1)`、`base_tile` 改成 `(0,0)`、`variant_count` 改成 `1`（`road_tileset.png` 同理）。注意文件尺寸也要跟着变成 16 × 16，否则画面会被裁切。

### 4. 替换步骤

1. 导出 PNG：透明背景、不要抗锯齿/羽化，缩放用「最近邻」保持像素锐利。
2. 按上表改成同名文件（**区分大小写，不要加后缀**）。
3. 直接覆盖 `assets/` 下对应文件。
4. 回到 Godot 会自动重新导入（必要时菜单「项目 → 重新导入」），直接运行即可。

> 像素风相关设置已经写在场景里：`Sprite3D` 的 `texture_filter = Nearest`、`alpha_cut = Discard`、无 mipmap 依赖，替换素材后不用再调。

---

## 四、脚本说明

### 1. `scripts/Player.cs`（挂在 Player 根节点）

角色控制器，继承 `CharacterBody3D`。

**导出参数（可在检查器里调）**

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `Speed` | 6 | 水平移动速度（格/秒） |
| `Acceleration` | 45 | 地面加速度，越大起步越干脆 |
| `AirAcceleration` | 45 | 空中加速度，默认与地面一致，起跳后可自由移动 |
| `JumpVelocity` | 7.5 | 起跳初速度，决定跳跃高度 |
| `Gravity` | 22 | 重力加速度，越大下落越快 |
| `AnimationFps` | 24 | 行走帧动画播放速度（30 帧一循环） |
| `IdleFps` | 12 | 待机呼吸动画播放速度（30 帧一循环） |
| `AttackFps` | 36 | 攻击（Punch）帧动画播放速度（30 帧一次） |
| `JumpBufferTime` | 0.12 | 跳跃输入缓冲时间 |
| `AttackBufferTime` | 0.15 | 攻击输入缓冲时间 |
| `AttackDamage` | 25 | 每次出拳伤害 |
| `AttackActiveStartFrame` / `AttackActiveEndFrame` | 10 / 14 | 判定盒生效的帧区间（30 帧里的第 11~15 帧） |
| `IdleTexture` | 待机图集 | 30×4 四方向待机图 |
| `WalkTexture` | 行走图集 | 30×4 四方向行走图 |
| `AttackTexture` | 攻击图集 | 30×4 四方向 Punch 图 |

**主要逻辑**

- `_Ready()`：取到 `Sprite`、`AttackHitbox`、`AttackHitbox/Shape`、`HealthBar` 子节点，初始化贴图、血量和判定盒（默认关闭）。
- `ApplyTexture()`：换图集时设置 `Hframes`（待机 / 行走 / 攻击均为 30 列）与 `Vframes = 4`，并按 `贴图宽度 / 列数` 自动重算 `offset`，让单帧的水平中心对齐节点原点，所以替换不同帧宽的素材也不用改场景。
- `_Input()`：用输入事件缓冲 `jump` 与 `attack`（`J` 键）按键，避免物理帧与渲染帧错位、或多键同时按下时丢按键。
- `_PhysicsProcess()`：
  1. `Input.GetVector("move_left", "move_right", "move_forward", "move_back")` 取输入，转成世界方向 `(x, 0, z)`（屏幕上方 = 世界 -Z）；攻击期间（地面和空中）仍可按方向键正常移动，朝向锁定为出招方向；
  2. 水平速度用 `MoveToward` 做平滑加减速（地面 / 空中加速度默认相同，空中也能自由移动）；
  3. 垂直方向：落地时可在按下跳跃键的瞬间获得 `JumpVelocity`（攻击中不响应跳跃）；空中持续受 `Gravity`；松开跳跃键且仍在上升时速度乘 0.45，实现“长按跳得高、轻点跳得矮”；
  4. `MoveAndSlide()` 执行移动，然后更新动画或推进攻击。
- `UpdateDirection()`：按 X/Z 轴哪个分量更大，决定使用哪一行图集（右 / 左 / 背面 / 正面）。
- `StartAttack() / UpdateAttack()`：切换到攻击图集（Punch），把 `AttackHitbox` 摆到面朝方向前方 1 格处；逐帧推进，仅在生效帧（默认帧 10~14）打开判定盒并检查重叠的 `Area`。命中敌人的胶囊 `Hurtbox` 时调用 `Enemy.TakeDamage(AttackDamage)`，同一拳对同一敌人只结算一次。
- `UpdateAnimation()`：有移动输入时（地面或空中）按 `AnimationFps` 循环播放行走帧，否则按 `IdleFps` 循环播放待机呼吸帧。
- `TakeDamage()`：由敌人攻击调用；玩家血量无限，不扣血、不会死亡，头顶血条始终保持满格。
- `UpdateSpriteFrame()`：把 `FrameCoords` 设为 `(当前帧, 当前朝向行)`。

**玩家角色图集朝向约定**（`Character/Gamer` 新素材的排布）：

| 行号 | 0 | 1 | 2 | 3 |
| --- | --- | --- | --- | --- |
| 朝向 | 下（正面） | 上（背面） | 左 | 右 |

---

### 2. `scripts/Enemy.cs`（挂在 Enemy 根节点）

敌人控制器，继承 `CharacterBody3D`，逻辑与玩家对称：AI 只负责追击与出招，伤害靠 `AttackHitbox` 命中玩家 `Hurtbox` 结算。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `Speed` / `Acceleration` / `Gravity` | 3.2 / 30 / 22 | 移动速度、加速度、重力 |
| `AnimationFps` / `AttackFps` | 9 / 14 | 行走 / 攻击动画速度 |
| `ChaseRange` | 20 | 发现并追击玩家的水平距离 |
| `AttackRange` | 1.7 | 进入该距离后停止移动并出招 |
| `AttackCooldown` | 1.0 | 一次攻击结束后的冷却时间 |
| `AttackDamage` | 10 | 每次挥砍伤害 |
| `MaxHealth` | 30 | 最大生命值 |
| `AttackActiveStartFrame` / `AttackActiveEndFrame` | 1 / 3 | 判定生效帧区间 |
| `SpriteTint` | (1, 0.55, 0.5) | 精灵着色，默认偏红以区分玩家 |
| `IdleTexture` / `WalkTexture` / `AttackTexture` | 敌人图集 | 4×4 / 4×4 / 6×4 图集 |

- 每物理帧通过分组 `player` 查找存活的玩家：在 `ChaseRange` 内朝玩家移动并播放行走动画；进入 `AttackRange` 且冷却结束后转向玩家播放 Slash 攻击动画。
- 攻击生效帧打开 `AttackHitbox`，命中玩家 `Hurtbox` 时调用 `Player.TakeDamage(AttackDamage)`（同一刀只结算一次）。
- `TakeDamage()`：被玩家攻击调用，扣血并刷新血条；血量归零调用 `Die()`，`QueueFree()` 从场景中消失。
- 玩家死亡消失后 `FindPlayer()` 返回 null，敌人回到待机。

---

### 3. `scripts/HealthBar.cs`（挂在人物头顶的 HealthBar 节点）

在空中用两块无光照 `QuadMesh`（深色背景 + 彩色填充）绘制血条，节点自身旋转 `-45°` 与角色精灵保持同一倾角，始终面向俯视相机。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `Width` / `Height` | 1.3 / 0.16 | 填充条宽高（世界单位） |
| `FillColor` | 玩家绿色 / 敌人红色 | 填充条颜色（在各自场景里设置） |

- `SetRatio(ratio)`：按血量比例缩放填充条，并从左端开始缩短；玩家与敌人受伤时各自调用。

---

### 4. `scripts/BlobShadow.cs`（挂在角色脚下的 Shadow 节点）

在角色脚下生成一块径向渐变的椭圆阴影，平铺在地面上（y=0.03，高于地面和土路），节点设为 `TopLevel` 不随角色升降。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `Width` / `Depth` | 1.3 / 0.8 | 贴地时阴影的椭圆尺寸 |
| `GroundY` | 0 | 地面高度 |
| `GroundOffset` | (0, 0, -0.62) | 阴影中心相对角色节点的偏移；用来抵消角色帧底部约 7 像素透明留白，让阴影紧贴可见脚底 |
| `MaxFadeHeight` | 3.0 | 角色跳到该高度时阴影达到最小、最淡 |
| `MinScale` | 0.5 | 最高处的缩放比例 |
| `MaxOpacity` / `MinOpacity` | 0.5 / 0.18 | 贴地与最高处的不透明度 |

- 每帧把阴影的 `GlobalPosition` 设为角色水平位置 + 地面高度；按角色离地高度在 `MinScale ~ 1` 间缩放、在 `MaxOpacity ~ MinOpacity` 间淡出，跳跃越高阴影越小越淡。

---

### 5. `scripts/EnemySpawner.cs`（挂在 Main 的 Enemies 节点上）

每隔 `SpawnInterval` 秒在玩家周围的环形范围内随机生成一个 `Enemy.tscn` 实例，敌人数量持续增长。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `EnemyScene` | Enemy.tscn | 要生成的敌人场景 |
| `SpawnInterval` | 1.0 | 生成间隔（秒），默认每秒生成一个 |
| `MinSpawnRadius` / `MaxSpawnRadius` | 6 / 10 | 相对玩家的生成半径范围 |

- 落点会用球形查询检测是否与建筑或角色重叠，重叠则重新随机选点（最多 8 次）。

---

### 6. `scripts/FollowCamera.cs`（挂在 Main 的 Camera3D 上）

固定 -45° 俯视的透视跟随相机。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `PitchDegrees` | 45 | 俯视角度，固定不变 |
| `Distance` | 25.5 | 相机与玩家的距离；透视投影下越小画面越近、取景越窄 |
| `Smoothing` | 7 | 跟随时平滑系数，越大越贴近玩家 |
| `PixelSnap` | true | 把相机位置吸附到整屏幕像素；关闭后移动时像素画边缘会出现闪烁/锯齿抖动 |

- `_Ready()`：通过分组 `player` 找到角色（`Player.tscn` 根节点已加入该组），按 `PitchDegrees` 与 `Distance` 算出相机在玩家后上方的固定偏移，并把相机旋转固定为 -45°。
- `_Process()`：用指数平滑 `1 - exp(-Smoothing * dt)` 让相机追随玩家位置，帧率无关，只跟随位置不改变角度；玩家死亡被移除后自动停止跟随。
- `SnapToPixel()`：用 `渲染高度 / (2 × Distance × tan(fov/2))` 求出玩家深度处每世界单位对应的像素数，再沿相机的右 / 上方向把位置取整到 1 像素的整数倍（深度方向不吸附），保证画面每帧只做整像素平移，避免 Nearest 采样的像素画在亚像素移动时边缘反复跳变。

> 视角本身由脚本控制（角度 `PitchDegrees`、距离 `Distance`），`Camera3D` 节点上的 `rotation_degrees` 不再参与计算；画面远近由 `Distance` 与 `fov` 共同决定，`near / far` 只需覆盖场景即可（当前 0.1 / 300）。

---

### 7. `scripts/Prop.cs`（挂在 Prop 根节点）

所有建筑、树木、石头、杂物的通用脚本，负责把一张 PNG 正确“立”在地面上。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `SpriteTexture` | 无 | 该道具使用的贴图 |
| `CollisionSize` | (0,0,0) | 碰撞盒尺寸；为 0 表示这个道具不挡路 |
| `CollisionOffset` | (0,0,0) | 碰撞盒相对道具原点的水平偏移 |

- `_Ready()`：
  1. 把 `SpriteTexture` 赋给 `Sprite`；
  2. 按贴图尺寸设置 `Offset = (-宽/2, 0)` 与 `Centered = false`（注意 Sprite3D 的 offset 以像素为单位、Y 轴向上），使**贴图底边中点**落在节点原点，也就是“脚踩地面”；
  3. 统一 `PixelSize = 1/16`，保证所有道具与角色比例一致；
  4. 若 `CollisionSize` 不为零，则生成对应大小的 `BoxShape3D`，并把碰撞盒抬到 `高度/2` 处（贴地摆放在道具脚下）；为零则禁用碰撞形状。

**新增道具只需要**：在 `Main.tscn` 的 `Props` 节点下实例化 `Prop.tscn`，填写 `SpriteTexture`、摆好位置；需要挡路就填 `CollisionSize`。

---

### 8. `shaders/tiled_ground.gdshader`

地面平铺 shader，`render_mode unshaded`（不受光照影响，保持像素画原色）。

| uniform | 说明 |
| --- | --- |
| `atlas` | 图块图集贴图 |
| `atlas_tiles` | 图集内格子数量（列, 行），如草地 `(12, 14)` |
| `base_tile` | 纯色地块的起始格（列, 行），如草地 `(0, 8)` |
| `variant_count` | 从起始格向右可用的变体数量，随机挑选以打散重复感 |
| `tiles_per_unit` | 每世界单位对应几格，`1.0` 即 1 格 = 1 单位 |
| `tint` | 整体着色 |

原理：顶点阶段把顶点世界坐标的 XZ 传给片元，片元里 `floor(uv)` 得到格子坐标、`fract(uv)` 得到格内坐标，再用 `hash` 随机选变体并做轻微明暗扰动，因此地面缩放、位移都不会拉伸图块。

---

## 五、场景与节点说明

### 1. `Main.tscn`（主场景）

```
Main (Node3D)                      场景根节点
├─ WorldEnvironment      设置背景色
├─ Ground (MeshInstance3D)        400×400 的草地平面（使用 tiled_ground.gdshader）
├─ Road (MeshInstance3D)          5×70 的土路平面，抬高 0.02 避免与草地闪烁
├─ GroundCollision (StaticBody3D)
│   └─ CollisionShape3D           400×2×400 的地面碰撞盒，顶面在 y=0
├─ Player (Player.tscn 实例)      出生点 (0, 0, 10)
├─ Enemies (Node3D + EnemySpawner) 所有敌人实例的父节点，每秒在玩家周围生成一个新敌人
│   └─ Enemy1 / Enemy2 / Enemy3 / Enemy4   初始四个敌人（Enemy.tscn 实例）
├─ Camera3D                       -45° 透视相机 + FollowCamera.cs
└─ Props (Node3D)                 所有道具实例的父节点
    ├─ HouseHay1 / HouseHay2 / HouseHay3   三栋房屋（带碰撞）
    ├─ CityGate                            城门（带碰撞）
    ├─ Well                                水井（带碰撞）
    ├─ Tree1a / Tree1b / Tree2a / Tree2b / Tree3a / Tree3b   六棵树（树干碰撞）
    ├─ Bush1a / Bush1b / Bush2              灌木
    ├─ Rock1 / Rock2                        石头（带碰撞）
    ├─ LampPost1 / LampPost2                路灯
    ├─ Barrel / Crate / Bench / Sign / HayStack / Plant / Basket   小杂物
```

各节点作用：

| 节点 | 类型 | 作用 |
| --- | --- | --- |
| `Main` | Node3D | 场景根节点，承载整个关卡 |
| `WorldEnvironment` | WorldEnvironment | 天空/背景颜色，避免边缘露黑 |
| `Ground` | MeshInstance3D | 草地地面，材质为 ShaderMaterial |
| `Road` | MeshInstance3D | 村庄主路，与草地使用同一个 shader，只换图集与参数 |
| `GroundCollision` | StaticBody3D | 角色站立的物理地面 |
| `Player` | CharacterBody3D（实例） | 玩家角色 |
| `Enemies` | Node3D | 纯容器，统一管理所有敌人 |
| 各敌人 | CharacterBody3D（Enemy.tscn 实例） | 会主动追击并挥砍玩家的敌人 |
| `Camera3D` | Camera3D | 主摄像机，脚本控制跟随 |
| `Props` | Node3D | 纯容器，方便统一移动/隐藏所有装饰 |
| 各道具 | Node3D（Prop.tscn 实例） | 建筑/树木/杂物，脚本自动处理对齐与碰撞 |

### 2. `scenes/Player.tscn`

```
Player (CharacterBody3D)   分组 player，挂 Player.cs，导出 IdleTexture / WalkTexture / AttackTexture
├─ Shadow (Node3D)         脚下椭圆阴影，挂 BlobShadow.cs，Width 0.95 / Depth 0.6 / GroundOffset (0, 0, -0.295) 适配新素材脚底留白
├─ Sprite (Sprite3D)       角色贴图，固定 -45° 倾角
├─ CollisionShape3D        CapsuleShape3D，半径 0.42、高 2.1，中心在 y=1.05（脚底在 y=0）
├─ Hurtbox (Area3D)        受伤判定：layer 4（值 8），不主动监测、可被监测
│   └─ CollisionShape3D    CapsuleShape3D，半径 0.42、高 2.1，中心在 y=1.05
├─ AttackHitbox (Area3D)   攻击判定：mask 16（第 5 层，检测敌人 Hurtbox），运行时摆到面朝方向前方 1 格
│   └─ Shape (CollisionShape3D)   BoxShape3D 1.6 × 1.8 × 1.6，由脚本在生效帧开关
└─ HealthBar (Node3D)      头顶血条，挂 HealthBar.cs，绿色填充，位于 y=2.75
```

`Sprite` 的关键属性：

| 属性 | 值 | 说明 |
| --- | --- | --- |
| `pixel_size` | 0.020833334 | 48 像素 = 1 世界单位（新素材 128 × 128 单帧） |
| `hframes / vframes` | 30 / 4 | 四方向 × 30 帧（待机 / 行走 / 攻击均为 30 列） |
| `frame_coords` | (0, 0) | 初始为正面待机 |
| `centered` / `offset` | false / (-64, 0) | 底边中点对齐节点原点（脚踩地面）；偏移按单帧宽度自动设为 `(-帧宽/2, 0)` |
| `alpha_cut` | Discard | 像素图使用 Alpha 裁剪，避免半透明排序问题 |
| `texture_filter` | Nearest | 关闭线性过滤，保持像素锐利 |
| `billboard` | Disabled | 关闭广告牌，精灵角度固定 |
| `transform` | 绕 X 轴 -45° | 向后倾 45°，在画面中心与视线垂直 |

### 3. `scenes/Enemy.tscn`

结构与 `Player.tscn` 相同，根节点为 `CharacterBody3D`、分组 `enemies`、挂 `Enemy.cs`，导出 `IdleTexture / WalkTexture / AttackTexture` 与 AI 参数。敌人仍使用老素材（`enemy_*.png`，16 像素 = 1 世界单位，4 列待机/行走、6 列攻击，朝向行顺序为左、右、上、下），与玩家新素材互不影响。

```
Enemy (CharacterBody3D)    分组 enemies，挂 Enemy.cs
├─ Shadow (Node3D)         脚下椭圆阴影，挂 BlobShadow.cs，贴地跟随、跳起缩小变淡
├─ Sprite (Sprite3D)       敌人贴图，固定 -45° 倾角，Modulate = SpriteTint（偏红）
├─ CollisionShape3D        CapsuleShape3D，半径 0.42、高 2.1，中心在 y=1.05
├─ Hurtbox (Area3D)        受伤判定：layer 5（值 16），可被玩家 AttackHitbox 检测
│   └─ CollisionShape3D    CapsuleShape3D，半径 0.42、高 2.1，中心在 y=1.05
├─ AttackHitbox (Area3D)   攻击判定：mask 8（第 4 层，检测玩家 Hurtbox）
│   └─ Shape (CollisionShape3D)   BoxShape3D 1.6 × 1.8 × 1.6，由脚本在生效帧开关
└─ HealthBar (Node3D)      头顶血条，挂 HealthBar.cs，红色填充，位于 y=2.75
```

> 物理层约定：第 1 层是世界与角色身体；第 4 层（值 8）= 玩家 Hurtbox；第 5 层（值 16）= 敌人 Hurtbox。玩家 `AttackHitbox` 只 mask 16，敌人 `AttackHitbox` 只 mask 8，双方互不误伤。
>
> 角色身体碰撞与受伤判定使用 `CapsuleShape3D`（身体胶囊 r=0.42 / 高 2.1，Hurtbox 胶囊 r=0.42 / 高 2.1）；攻击判定 AttackHitbox 使用 `BoxShape3D`（1.6 × 1.8 × 1.6）。攻击命中由攻击判定盒与对方胶囊 Hurtbox 重叠来结算。

### 4. `scenes/Prop.tscn`

```
Prop (Node3D)             挂 Prop.cs
├─ Sprite (Sprite3D)      道具贴图，固定 -45° 倾角
└─ Body (StaticBody3D)
    └─ Shape (CollisionShape3D)   BoxShape3D，由 CollisionSize 决定大小，可为空
```

> 道具的 `Sprite` 不预设贴图，由 `Prop.cs` 在运行时按 `SpriteTexture` 赋值并计算偏移。

---

## 六、操作方式

| 输入 | 动作 |
| --- | --- |
| `W` `A` `S` `D` 或方向键 | 四方向移动 |
| `Space` | 跳跃（长按跳得更高，轻点跳得更矮） |
| `J` | 挥砍攻击（按当前朝向出刀，命中前方敌人扣血） |

输入映射在 `project.godot` 的 `[input]` 中：`move_left` / `move_right` / `move_forward` / `move_back` / `jump` / `attack`。

---

## 七、常用调整

- **画面远近**：`Camera3D → FollowCamera → Distance`（越小越近），配合 `Camera3D → fov` 调整透视强弱（fov 越大透视越夸张）。
- **相机倾斜角度**：`Camera3D → FollowCamera → PitchDegrees`（默认 45°）。
- **手感**：`Player → Speed / JumpVelocity / Gravity / Acceleration`。
- **角色大小**：`Player.tscn → Sprite → pixel_size`，同时要调整 `CollisionShape3D` / `Hurtbox` 的胶囊尺寸。
- **战斗数值**：`Player` 的 `AttackDamage`，`Enemy` 的 `MaxHealth / AttackDamage / AttackCooldown / Speed / ChaseRange / AttackRange`。
- **敌人生成**：`Main.tscn → Enemies → EnemySpawner` 的 `SpawnInterval / MinSpawnRadius / MaxSpawnRadius`；初始敌人也可在 `Enemies` 下直接增删 `Enemy.tscn` 实例。
- **地面风格**：修改 `Ground / Road` 的 ShaderMaterial 参数（换图集、换 `base_tile`、改 `variant_count`）。
- **帧率**：帧率上限写在 `project.godot` 的 `application/run/max_fps = 60`。
