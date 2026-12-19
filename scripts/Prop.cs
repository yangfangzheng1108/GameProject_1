using Godot;

/// <summary>
/// 场景装饰物（建筑、树木、石头、杂物）：固定 45° 倾角的 Sprite3D + 可选碰撞。
/// 以图片底边中点为锚点，物体正好站在地面上。
/// 标记为 [Tool]：编辑器里同样会刷新贴图，摆位时可以直接看到效果。
/// </summary>
[Tool]
public partial class Prop : Node3D
{
	[Export]
	public Texture2D SpriteTexture
	{
		get => _spriteTexture;
		set
		{
			_spriteTexture = value;
			// 关卡里改贴图时立即可见；场景加载阶段节点还没就绪，留给 _Ready 处理
			if (IsNodeReady())
			{
				UpdateVisual();
			}
		}
	}

	// 为零表示不参与碰撞
	[Export] public Vector3 CollisionSize { get; set; } = Vector3.Zero;
	[Export] public Vector3 CollisionOffset { get; set; } = Vector3.Zero;

	// 素材统一 16 像素 = 1 格 = 1 世界单位
	private const float PixelsPerTile = 16.0f;

	private Texture2D _spriteTexture;

	public override void _Ready()
	{
		UpdateVisual();

		// 碰撞体只在运行时生成，避免在编辑器里改写场景内的共享形状资源
		if (!Engine.IsEditorHint())
		{
			UpdateCollision();
		}
	}

	// 贴图与锚点：编辑器和运行时都要，保证所见即所得
	private void UpdateVisual()
	{
		Sprite3D sprite = GetNode<Sprite3D>("Sprite");
		sprite.Texture = _spriteTexture;

		Vector2 size = sprite.Texture?.GetSize() ?? Vector2.Zero;
		// Sprite3D 的 offset 以像素为单位且 Y 轴向上，把左上角右移半个宽度即可让底边中点落在原点
		sprite.Centered = false;
		sprite.Offset = new Vector2(-size.X * 0.5f, 0);
		sprite.PixelSize = 1.0f / PixelsPerTile;
	}

	private void UpdateCollision()
	{
		CollisionShape3D shape = GetNode<CollisionShape3D>("Body/Shape");

		if (CollisionSize == Vector3.Zero)
		{
			shape.Disabled = true;
			return;
		}

		shape.Shape = new BoxShape3D { Size = CollisionSize };
		shape.Position = CollisionOffset + new Vector3(0.0f, CollisionSize.Y * 0.5f, 0.0f);
	}
}
