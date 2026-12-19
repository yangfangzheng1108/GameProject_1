using Godot;

/// <summary>
/// 人物头顶的血条：与精灵保持同样的固定 -45° 倾角，由深色背景条和彩色填充条两块 Quad 组成。
/// 填充条从左端开始缩短，随血量比例更新。
/// </summary>
public partial class HealthBar : Node3D
{
	[Export] public float Width { get; set; } = 1.3f;
	[Export] public float Height { get; set; } = 0.16f;
	[Export] public Color FillColor { get; set; } = new Color(0.3f, 0.85f, 0.35f);

	private MeshInstance3D _fill;
	private float _ratio = 1.0f;

	public override void _Ready()
	{
		// 与角色精灵一致的固定倾角，面向 -45° 俯视的相机
		RotationDegrees = new Vector3(-45.0f, 0.0f, 0.0f);
		Build();
		Apply();
	}

	// 设置血量比例（0~1）
	public void SetRatio(float ratio)
	{
		_ratio = Mathf.Clamp(ratio, 0.0f, 1.0f);
		if (_fill != null)
		{
			Apply();
		}
	}

	private void Build()
	{
		// 背景比填充条四周各宽出一点，形成描边效果
		MeshInstance3D background = CreateQuad(new Color(0.06f, 0.06f, 0.08f), Width + 0.1f, Height + 0.1f);
		background.Position = new Vector3(0.0f, 0.0f, -0.01f);
		AddChild(background);

		_fill = CreateQuad(FillColor, Width, Height);
		AddChild(_fill);
	}

	private static MeshInstance3D CreateQuad(Color color, float width, float height)
	{
		StandardMaterial3D material = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			AlbedoColor = color,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled,
		};
		QuadMesh quad = new QuadMesh
		{
			Size = new Vector2(width, height),
			Material = material,
		};
		return new MeshInstance3D
		{
			Mesh = quad,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
		};
	}

	private void Apply()
	{
		float visible = Mathf.Max(_ratio, 0.0001f);
		_fill.Scale = new Vector3(visible, 1.0f, 1.0f);
		// Quad 居中对齐，缩放后左移半个缺失宽度，让血条从左端开始减少
		_fill.Position = new Vector3(-Width * (1.0f - _ratio) * 0.5f, 0.0f, 0.0f);
	}
}
