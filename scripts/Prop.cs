using Godot;

/// <summary>
/// 场景装饰物（建筑、树木、石头、杂物）：Sprite3D 广告牌 + 可选碰撞。
/// 以图片底边中点为锚点，物体正好站在地面上。
/// </summary>
public partial class Prop : Node3D
{
	[Export] public Texture2D SpriteTexture { get; set; }
	// 为零表示不参与碰撞
	[Export] public Vector3 CollisionSize { get; set; } = Vector3.Zero;
	[Export] public Vector3 CollisionOffset { get; set; } = Vector3.Zero;

	// 素材统一 16 像素 = 1 格 = 1 世界单位
	private const float PixelsPerTile = 16.0f;

	public override void _Ready()
	{
		Sprite3D sprite = GetNode<Sprite3D>("Sprite");
		CollisionShape3D shape = GetNode<CollisionShape3D>("Body/Shape");

		if (SpriteTexture != null)
		{
			sprite.Texture = SpriteTexture;
		}

		Vector2 size = sprite.Texture?.GetSize() ?? Vector2.Zero;
		// Sprite3D 的 offset 以像素为单位且 Y 轴向上，把左上角右移半个宽度即可让底边中点落在原点
		sprite.Centered = false;
		sprite.Offset = new Vector2(-size.X * 0.5f, 0);
		sprite.PixelSize = 1.0f / PixelsPerTile;

		if (CollisionSize == Vector3.Zero)
		{
			shape.Disabled = true;
			return;
		}

		shape.Shape = new BoxShape3D { Size = CollisionSize };
		shape.Position = CollisionOffset + new Vector3(0.0f, CollisionSize.Y * 0.5f, 0.0f);
	}
}
