using Godot;

/// <summary>
/// 角色脚下的椭圆投影：始终贴在地面并跟随角色水平位置；角色跳起越高，阴影越小、越淡。
/// </summary>
public partial class BlobShadow : Node3D
{
	[Export] public float Width { get; set; } = 1.3f;
	[Export] public float Depth { get; set; } = 0.8f;
	// 地面高度
	[Export] public float GroundY { get; set; } = 0.0f;
	// 阴影中心的偏移：角色图集帧底部有约 7 像素透明留白，脚底实际在节点原点后方，
	// 沿世界 -Z 偏移（7 × 0.0625 / sin45° ≈ 0.62）让阴影正好落在角色脚底正下方
	[Export] public Vector3 GroundOffset { get; set; } = new Vector3(0.0f, 0.0f, -0.62f);
	// 角色跳到该高度时阴影缩到最小、最淡
	[Export] public float MaxFadeHeight { get; set; } = 3.0f;
	// 最高处的缩放比例
	[Export] public float MinScale { get; set; } = 0.5f;
	// 贴地时的阴影不透明度
	[Export] public float MaxOpacity { get; set; } = 0.5f;
	// 腾空到最高处时的不透明度
	[Export] public float MinOpacity { get; set; } = 0.18f;

	private Node3D _owner;
	private StandardMaterial3D _material;

	public override void _Ready()
	{
		// 不跟随父节点一起升降，位置由脚本按地面高度单独控制
		TopLevel = true;
		_owner = GetParent() as Node3D;

		BuildMesh();
		UpdateShadow();
	}

	public override void _Process(double delta)
	{
		UpdateShadow();
	}

	private void BuildMesh()
	{
		// 径向渐变：中心不透明黑，边缘渐隐成透明
		Gradient gradient = new Gradient();
		gradient.SetColor(0, new Color(0.0f, 0.0f, 0.0f));
		gradient.SetColor(1, new Color(0.0f, 0.0f, 0.0f, 0.0f));
		GradientTexture2D texture = new GradientTexture2D
		{
			Gradient = gradient,
			Width = 64,
			Height = 64,
			Fill = GradientTexture2D.FillEnum.Radial,
			FillFrom = new Vector2(0.5f, 0.5f),
			FillTo = new Vector2(1.0f, 0.5f),
		};

		_material = new StandardMaterial3D
		{
			ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			AlbedoTexture = texture,
			AlbedoColor = new Color(0.0f, 0.0f, 0.0f, MaxOpacity),
			Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
			CullMode = BaseMaterial3D.CullModeEnum.Disabled,
		};

		QuadMesh quad = new QuadMesh
		{
			Size = new Vector2(Width, Depth),
			Material = _material,
		};
		MeshInstance3D mesh = new MeshInstance3D
		{
			Mesh = quad,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
		};
		// 平铺在地面上
		mesh.RotationDegrees = new Vector3(-90.0f, 0.0f, 0.0f);
		AddChild(mesh);
	}

	private void UpdateShadow()
	{
		if (_owner == null || _material == null)
		{
			return;
		}

		Vector3 ownerPosition = _owner.GlobalPosition;
		// 阴影固定在地面，只跟随角色的水平坐标，并偏移到角色可见脚底正下方
		GlobalPosition = new Vector3(
			ownerPosition.X + GroundOffset.X,
			GroundY + 0.03f + GroundOffset.Y,
			ownerPosition.Z + GroundOffset.Z
		);

		// 按离地高度计算缩放与淡出程度
		float height = Mathf.Max(0.0f, ownerPosition.Y - GroundY);
		float t = Mathf.Clamp(height / Mathf.Max(MaxFadeHeight, 0.01f), 0.0f, 1.0f);
		float scale = Mathf.Lerp(1.0f, MinScale, t);
		Scale = new Vector3(scale, scale, scale);
		_material.AlbedoColor = new Color(0.0f, 0.0f, 0.0f, Mathf.Lerp(MaxOpacity, MinOpacity, t));
	}
}
