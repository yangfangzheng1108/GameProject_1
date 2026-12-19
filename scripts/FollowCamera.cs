using Godot;

/// <summary>
/// 2.5D 跟随相机：透视投影下角度固定（默认绕 X 轴 -45° 俯视）、距离固定，只平滑跟随玩家的位置。
/// </summary>
public partial class FollowCamera : Camera3D
{
	// 俯视角度（度）。45° 时固定倾角的精灵与视线垂直，像素画不会被压扁
	[Export] public float PitchDegrees { get; set; } = 45.0f;
	// 相机与玩家的距离。透视投影下距离直接影响画面大小（越大越远、视野越宽）
	[Export] public float Distance { get; set; } = 25.5f;
	// 平滑系数，越大跟得越紧
	[Export] public float Smoothing { get; set; } = 7.0f;
	// 把相机吸附到整屏幕像素：Nearest 采样的像素画移动时不会因亚像素位置抖动出锯齿
	[Export] public bool PixelSnap { get; set; } = true;

	private Node3D _target;
	private Vector3 _offset;
	// 未吸附的平滑位置，吸附只作用于最终写入相机的坐标
	private Vector3 _smoothedPosition;

	public override void _Ready()
	{
		_target = GetTree().GetFirstNodeInGroup("player") as Node3D;

		// 由俯视角和距离算出相机相对玩家的固定偏移（位于玩家后上方）
		float pitch = Mathf.DegToRad(PitchDegrees);
		_offset = new Vector3(0.0f, Mathf.Sin(pitch), Mathf.Cos(pitch)) * Distance;

		// 角度固定，不随玩家移动改变
		RotationDegrees = new Vector3(-PitchDegrees, 0.0f, 0.0f);

		if (_target != null)
		{
			_smoothedPosition = _target.GlobalPosition + _offset;
			GlobalPosition = PixelSnap ? SnapToPixel(_smoothedPosition) : _smoothedPosition;
		}
		else
		{
			_smoothedPosition = GlobalPosition;
		}
	}

	public override void _Process(double delta)
	{
		// 玩家死亡后会从场景中移除，此时停止跟随
		if (_target == null || !IsInstanceValid(_target))
		{
			return;
		}

		Vector3 desired = _target.GlobalPosition + _offset;
		// 指数平滑，帧率无关
		float weight = 1.0f - Mathf.Exp(-Smoothing * (float)delta);
		_smoothedPosition = _smoothedPosition.Lerp(desired, weight);
		GlobalPosition = PixelSnap ? SnapToPixel(_smoothedPosition) : _smoothedPosition;
	}

	// 沿相机的右 / 上方向把相机位置量化到 1 个渲染像素的整数倍，
	// 让画面每帧只做整像素平移，避免像素纹理边缘在移动时反复抽样闪烁（锯齿感）
	private Vector3 SnapToPixel(Vector3 position)
	{
		// 当前视口的渲染高度（像素）
		float renderHeight = GetViewport().GetVisibleRect().Size.Y;
		// 玩家所在深度处，1 个世界单位对应的屏幕像素数
		float pixelsPerUnit = renderHeight / (2.0f * Distance * Mathf.Tan(Mathf.DegToRad(Fov * 0.5f)));
		if (pixelsPerUnit <= 0.0f)
		{
			return position;
		}

		Basis basis = GlobalBasis;
		Vector3 right = basis.X;
		Vector3 up = basis.Y;
		Vector3 forward = -basis.Z;
		float unit = 1.0f / pixelsPerUnit;

		float rightCoord = Mathf.Round(position.Dot(right) / unit) * unit;
		float upCoord = Mathf.Round(position.Dot(up) / unit) * unit;
		// 深度方向不吸附，保持与玩家的距离不变
		float forwardCoord = position.Dot(forward);

		return right * rightCoord + up * upCoord + forward * forwardCoord;
	}
}
