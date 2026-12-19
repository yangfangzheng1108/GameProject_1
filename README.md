1232312321321# GameProject_1 — 2.5D 像素风游戏工程说明

## 一、2.5D 的实现思路

工程使用「3D 世界 + 2D 精灵」的方式实现 2.5D：

| 元素 | 做法 |
| --- | --- |
| 相机 | `Camera3D` 透视投影，绕 X 轴 `-45°` 俯视 |
| 地面 | 水平放置的 `PlaneMesh`，用 shader 按世界坐标平铺图块 |
| 角色 / 建筑 / 植物 | `Sprite3D` 固定 `-45°` 倾角，不随相机转动 |
| 缩放基准 | 素材 16 像素 = 1 格 = 1 世界单位（`pixel_size = 1/16`） |
| 遮挡关系 | 由 3D 深度缓冲自动处理，无需手写 Y 排序 |

因为相机在 -45° 俯视，地面图块在画面上会被纵向压缩，形成“地面向远处延伸”的立体感；精灵统一向后倾 45°，在画面中心与视线垂直，像素画不会被压扁，离开中心时则通过透视自然产生角度变化，保留立体感。

---

## 二、目录结构

```
Main.tscn                         主场景（关卡）
scenes/
  Player.tscn                     玩家角色场景
  Prop.tscn                       通用道具场景（建筑 / 树木 / 石头 / 杂物）
scripts/
  Player.cs                       角色控制器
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

| 文件名 | 画布尺寸 | 帧布局 | 单帧尺寸 |
| --- | --- | --- | --- |
| `player_idle.png` | 160 × 192 | 4 列 × 4 行 | 40 × 48 |
| `player_walk.png` | 160 × 192 | 4 列 × 4 行 | 40 × 48 |

- 帧与帧之间**不能留空隙、不能加边框**，整张图被均匀切成 4 × 4。
- 行 = 朝向，固定顺序：第 1 行右、第 2 行左、第 3 行上（背面）、第 4 行下（正面）。
- 列 = 动画帧：从左到右 0→3 循环播放，行走 9 帧/秒；待机固定用第 1 帧。
- 每个单帧里角色**脚底贴在本格底边**、水平居中，四周留出透明余量（40 × 48 里角色本体约占 20 × 40 像素，和现有碰撞胶囊 r=0.42、高 2.1 匹配）。
- 单帧尺寸可以换（比如 32 × 32 或 64 × 64），但 4 × 4 的排布和行顺序不能变；换尺寸后角色在画面里的大小会跟着变，需要同步改 `Player.tscn → Sprite → pixel_size`（16 像素 = 1 世界单位，即 `1/16`）和胶囊尺寸。帧的左右居中偏移已由 `Player.cs` 自动按帧宽计算，无需手改 `offset`。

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
| `AirAcceleration` | 20 | 空中加速度，控制空中微调能力 |
| `JumpVelocity` | 7.5 | 起跳初速度，决定跳跃高度 |
| `Gravity` | 22 | 重力加速度，越大下落越快 |
| `AnimationFps` | 9 | 行走帧动画播放速度 |
| `IdleTexture` | 待机图集 | 4×4 四方向待机图 |
| `WalkTexture` | 行走图集 | 4×4 四方向行走图 |

**主要逻辑**

- `_Ready()`：取到 `Sprite` 子节点，设置 `Hframes = 4 / Vframes = 4`，初始化贴图与帧。
- `ApplyTexture()`：换图集时按 `贴图宽度 / 4` 自动重算 `offset`，让单帧的水平中心对齐节点原点，所以替换不同帧宽的素材也不用改场景。
- `_PhysicsProcess()`：
  1. `Input.GetVector("move_left", "move_right", "move_forward", "move_back")` 取输入，转成世界方向 `(x, 0, z)`（屏幕上方 = 世界 -Z）；
  2. 水平速度用 `MoveToward` 做平滑加减速（地面/空中加速度不同）；
  3. 垂直方向：落地时可在按下跳跃键的瞬间获得 `JumpVelocity`；空中持续受 `Gravity`；松开跳跃键且仍在上升时速度乘 0.45，实现“长按跳得高、轻点跳得矮”；
  4. `MoveAndSlide()` 执行移动，然后更新动画。
- `UpdateDirection()`：按 X/Z 轴哪个分量更大，决定使用哪一行图集（右 / 左 / 背面 / 正面）。
- `UpdateAnimation()`：在地面且有输入时循环播放行走帧（4 帧循环），否则回到待机第 0 帧。
- `UpdateSpriteFrame()`：把 `FrameCoords` 设为 `(当前帧, 当前朝向行)`。

**角色图集朝向约定**（`The Fan-tasy Tileset` 的排布）：

| 行号 | 0 | 1 | 2 | 3 |
| --- | --- | --- | --- | --- |
| 朝向 | 右 | 左 | 上（背面） | 下（正面） |

---

### 2. `scripts/FollowCamera.cs`（挂在 Main 的 Camera3D 上）

固定 -45° 俯视的透视跟随相机。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `PitchDegrees` | 45 | 俯视角度，固定不变 |
| `Distance` | 25.5 | 相机与玩家的距离；透视投影下越小画面越近、取景越窄 |
| `Smoothing` | 7 | 跟随时平滑系数，越大越贴近玩家 |
| `PixelSnap` | true | 把相机位置吸附到整屏幕像素；关闭后移动时像素画边缘会出现闪烁/锯齿抖动 |

- `_Ready()`：通过分组 `player` 找到角色（`Player.tscn` 根节点已加入该组），按 `PitchDegrees` 与 `Distance` 算出相机在玩家后上方的固定偏移，并把相机旋转固定为 -45°。
- `_Process()`：用指数平滑 `1 - exp(-Smoothing * dt)` 让相机追随玩家位置，帧率无关，只跟随位置不改变角度。
- `SnapToPixel()`：用 `渲染高度 / (2 × Distance × tan(fov/2))` 求出玩家深度处每世界单位对应的像素数，再沿相机的右 / 上方向把位置取整到 1 像素的整数倍（深度方向不吸附），保证画面每帧只做整像素平移，避免 Nearest 采样的像素画在亚像素移动时边缘反复跳变。

> 视角本身由脚本控制（角度 `PitchDegrees`、距离 `Distance`），`Camera3D` 节点上的 `rotation_degrees` 不再参与计算；画面远近由 `Distance` 与 `fov` 共同决定，`near / far` 只需覆盖场景即可（当前 0.1 / 300）。

---

### 3. `scripts/Prop.cs`（挂在 Prop 根节点）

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

### 4. `shaders/tiled_ground.gdshader`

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
| `Camera3D` | Camera3D | 主摄像机，脚本控制跟随 |
| `Props` | Node3D | 纯容器，方便统一移动/隐藏所有装饰 |
| 各道具 | Node3D（Prop.tscn 实例） | 建筑/树木/杂物，脚本自动处理对齐与碰撞 |

### 2. `scenes/Player.tscn`

```
Player (CharacterBody3D)   分组 player，挂 Player.cs，导出 IdleTexture / WalkTexture
├─ Sprite (Sprite3D)       角色贴图，固定 -45° 倾角
└─ CollisionShape3D        CapsuleShape3D，半径 0.42、高 2.1，中心在 y=1.05（脚底在 y=0）
```

`Sprite` 的关键属性：

| 属性 | 值 | 说明 |
| --- | --- | --- |
| `pixel_size` | 0.0625 | 16 像素 = 1 世界单位 |
| `hframes / vframes` | 4 / 4 | 四方向 × 四帧 |
| `frame_coords` | (0, 3) | 初始为正面待机 |
| `centered` / `offset` | false / 由脚本计算 | 底边中点对齐节点原点（脚踩地面）；偏移按单帧宽度自动设为 `(-帧宽/2, 0)` |
| `alpha_cut` | Discard | 像素图使用 Alpha 裁剪，避免半透明排序问题 |
| `texture_filter` | Nearest | 关闭线性过滤，保持像素锐利 |
| `billboard` | Disabled | 关闭广告牌，精灵角度固定 |
| `transform` | 绕 X 轴 -45° | 向后倾 45°，在画面中心与视线垂直 |

### 3. `scenes/Prop.tscn`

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

输入映射在 `project.godot` 的 `[input]` 中：`move_left` / `move_right` / `move_forward` / `move_back` / `jump`。

---

## 七、常用调整

- **画面远近**：`Camera3D → FollowCamera → Distance`（越小越近），配合 `Camera3D → fov` 调整透视强弱（fov 越大透视越夸张）。
- **相机倾斜角度**：`Camera3D → FollowCamera → PitchDegrees`（默认 45°）。
- **手感**：`Player → Speed / JumpVelocity / Gravity / Acceleration`。
- **角色大小**：`Player.tscn → Sprite → pixel_size`，同时要调整 `CollisionShape3D` 的胶囊尺寸。
- **地面风格**：修改 `Ground / Road` 的 ShaderMaterial 参数（换图集、换 `base_tile`、改 `variant_count`）。
- **帧率**：帧率上限写在 `project.godot` 的 `application/run/max_fps = 60`。
