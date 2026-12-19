using Godot;

/// <summary>
/// 敌人生成器：挂在 Main 的 Enemies 节点上，每隔 SpawnInterval 秒在玩家周围随机位置生成一个敌人。
/// </summary>
public partial class EnemySpawner : Node3D
{
	[Export] public PackedScene EnemyScene { get; set; }
	// 生成间隔（秒）
	[Export] public float SpawnInterval { get; set; } = 4f;
	// 在玩家周围该半径范围内随机选点生成，避免直接刷在玩家脚下
	[Export] public float MinSpawnRadius { get; set; } = 6.0f;
	[Export] public float MaxSpawnRadius { get; set; } = 10.0f;

	private float _timer;

	public override void _Ready()
	{
		// 第一次生成在 SpawnInterval 秒之后
		_timer = SpawnInterval;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (EnemyScene == null)
		{
			return;
		}
		_timer -= (float)delta;
		while (_timer <= 0.0f)
		{
			_timer += SpawnInterval;
			SpawnEnemy();
		}
	}

	private void SpawnEnemy()
	{
		Node3D player = GetTree().GetFirstNodeInGroup("player") as Node3D;
		Vector3 origin = player != null ? player.GlobalPosition : GlobalPosition;

		// 最多尝试若干次，找一个没有和建筑 / 角色重叠的落点
		Vector3 spawnPosition = origin;
		for (int attempt = 0; attempt < 8; attempt++)
		{
			float angle = (float)GD.RandRange(0.0, Mathf.Tau);
			float radius = (float)GD.RandRange(MinSpawnRadius, MaxSpawnRadius);
			Vector3 candidate = origin + new Vector3(Mathf.Cos(angle) * radius, 0.0f, Mathf.Sin(angle) * radius);
			candidate.Y = 0.0f;
			spawnPosition = candidate;
			if (IsPositionFree(candidate))
			{
				break;
			}
		}

		Node3D enemy = EnemyScene.Instantiate<Node3D>();
		AddChild(enemy);
		enemy.GlobalPosition = spawnPosition;
	}

	// 用球形查询判断落点是否被地面以上的碰撞体（建筑、角色）占用
	private bool IsPositionFree(Vector3 position)
	{
		PhysicsDirectSpaceState3D space = GetWorld3D().DirectSpaceState;
		SphereShape3D sphere = new SphereShape3D { Radius = 0.7f };
		PhysicsShapeQueryParameters3D query = new PhysicsShapeQueryParameters3D
		{
			Shape = sphere,
			Transform = new Transform3D(Basis.Identity, position + new Vector3(0.0f, 1.0f, 0.0f)),
			CollisionMask = 1,
			CollideWithBodies = true,
			CollideWithAreas = false,
		};
		return space.IntersectShape(query, 1).Count == 0;
	}
}
