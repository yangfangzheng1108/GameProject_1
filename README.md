1232312321321# GameProject_1 — 2.5D 像素风游戏工程说明

## 一、2.5D 的实现思路

工程使用「3D 世界 + 2D 精灵」的方式实现 2.5D：

| 元素 | 做法 |
| --- | --- |
| 相机 | `Camera3D` 透视投影，绕 X 轴 `-45°` 俯视 |
| 地面 | 水平放置的 `PlaneMesh`，用 shader 按世界坐标平铺图块 |
| 角色 / 建筑 / 植物 | `Sprite3D` 并开启 `billboard`，永远正对相机 |
| 缩放基准 | 素材 16 像素 = 1 格 = 1 世界单位（`pixel_size = 1/16`） |
| 遮挡关系 | 由 3D 深度缓冲自动处理，无需手写 Y 排序 |

因为相机在 -45° 俯视，地面图块在画面上会被纵向压缩，形成“地面向远处延伸”的立体感；而广告牌精灵始终完整正对相机，所以像素画不会被压扁。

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
The Fan-tasy Tileset (Free) 1.5.11/   原始美术素材
```

---

## 三、脚本说明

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

固定 -45° 俯视的正交跟随相机。

| 参数 | 默认值 | 作用 |
| --- | --- | --- |
| `Offset` | (0, 18, 18) | 相机相对玩家的位置偏移（正交投影下距离不影响画面大小，只影响裁剪） |
| `Smoothing` | 7 | 跟随时平滑系数，越大越贴近玩家 |

- `_Ready()`：通过分组 `player` 找到角色（`Player.tscn` 根节点已加入该组）。
- `_Process()`：用指数平滑 `1 - exp(-Smoothing * dt)` 让相机追随玩家的水平位置，帧率无关，只跟随位置不改变角度。

> 视角参数本身在 `Camera3D` 节点上：`rotation_degrees = (-45, 0, 0)`、`projection = Orthogonal`、`size = 16`。想让画面更近/更远直接改 `size`（数值越小越近）。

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

## 四、场景与节点说明

### 1. `Main.tscn`（主场景）

```
Main (Node3D)
├─ WorldEnvironment      设置背景色
├─ Ground (MeshInstance3D)        400×400 的草地平面（使用 tiled_ground.gdshader）
├─ Road (MeshInstance3D)          5×70 的土路平面，抬高 0.02 避免与草地闪烁
├─ GroundCollision (StaticBody3D)
│   └─ CollisionShape3D           400×2×400 的地面碰撞盒，顶面在 y=0
├─ Player (Player.tscn 实例)      出生点 (0, 0, 10)
├─ Camera3D                       -45° 正交相机 + FollowCamera.cs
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
| `Main` | Node3D | 场景根节点，只做容器 |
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
├─ Sprite (Sprite3D)       角色贴图，billboard=1 正对相机
└─ CollisionShape3D        CapsuleShape3D，半径 0.42、高 2.1，中心在 y=1.05（脚底在 y=0）
```

`Sprite` 的关键属性：

| 属性 | 值 | 说明 |
| --- | --- | --- |
| `pixel_size` | 0.0625 | 16 像素 = 1 世界单位 |
| `hframes / vframes` | 4 / 4 | 四方向 × 四帧 |
| `frame_coords` | (0, 3) | 初始为正面待机 |
| `centered` / `offset` | false / (-20, 0) | 让底边中点对齐节点原点（脚踩地面） |
| `alpha_cut` | Discard | 像素图使用 Alpha 裁剪，避免半透明排序问题 |
| `texture_filter` | Nearest | 关闭线性过滤，保持像素锐利 |
| `billboard` | Enabled | 永远正对相机 |

### 3. `scenes/Prop.tscn`

```
Prop (Node3D)             挂 Prop.cs
├─ Sprite (Sprite3D)      道具贴图，billboard=1
└─ Body (StaticBody3D)
    └─ Shape (CollisionShape3D)   BoxShape3D，由 CollisionSize 决定大小，可为空
```

> 道具的 `Sprite` 不预设贴图，由 `Prop.cs` 在运行时按 `SpriteTexture` 赋值并计算偏移。

---

## 五、操作方式

| 输入 | 动作 |
| --- | --- |
| `W` `A` `S` `D` 或方向键 | 四方向移动 |
| `Space` | 跳跃（长按跳得更高，轻点跳得更矮） |

输入映射在 `project.godot` 的 `[input]` 中：`move_left` / `move_right` / `move_forward` / `move_back` / `jump`。

---

## 六、常用调整

- **画面远近**：`Main.tscn → Camera3D → size`（越小越近，16 约为当前取景）。
- **相机倾斜角度**：`Camera3D → rotation_degrees.x`（当前 -45°）。
- **手感**：`Player → Speed / JumpVelocity / Gravity / Acceleration`。
- **角色大小**：`Player.tscn → Sprite → pixel_size`，同时要调整 `CollisionShape3D` 的胶囊尺寸。
- **地面风格**：修改 `Ground / Road` 的 ShaderMaterial 参数（换图集、换 `base_tile`、改 `variant_count`）。
