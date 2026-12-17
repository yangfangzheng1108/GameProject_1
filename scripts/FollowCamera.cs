using Godot;

/// <summary>
/// 2.5D 跟随相机：保持 -45° 俯视角和固定距离，只平滑跟随玩家在地面上的位置。
/// </summary>
public partial class FollowCamera : Camera3D
{
	// 相机相对玩家的偏移（正交投影下距离只影响裁剪，不影响大小）
	[Export] public Vector3 Offset { get; set; } = new Vector3(0.0f, 18.0f, 18.0f);
	// 平滑系数，越大跟得越紧
	[Export] public float Smoothing { get; set; } = 7.0f;

	private Node3D _target;

	public override void _Ready()
	{
		_target = GetTree().GetFirstNodeInGroup("player") as Node3D;
		if (_target != null)
		{
			GlobalPosition = _target.GlobalPosition + Offset;
		}
	}

	public override void _Process(double delta)
	{
		if (_target == null)
		{
			return;
		}

		Vector3 desired = _target.GlobalPosition + Offset;
		// 指数平滑，帧率无关
		float weight = 1.0f - Mathf.Exp(-Smoothing * (float)delta);
		GlobalPosition = GlobalPosition.Lerp(desired, weight);
	}
}
