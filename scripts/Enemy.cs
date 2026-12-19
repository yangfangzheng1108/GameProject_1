using Godot;
using System.Collections.Generic;

/// <summary>
/// 敌人控制器：发现玩家后主动追击，进入攻击距离后用 Slash 动画挥砍，
/// 判定命中玩家的 Hurtbox 造成伤害；自身 Hurtbox 可被玩家攻击，血量归零后消失。
/// </summary>
public partial class Enemy : CharacterBody3D
{
	// 追击移动速度（格/秒）
	[Export] public float Speed { get; set; } = 3.2f;
	// 地面加速度
	[Export] public float Acceleration { get; set; } = 30.0f;
	// 重力加速度
	[Export] public float Gravity { get; set; } = 22.0f;
	// 行走帧动画播放速度
	[Export] public float AnimationFps { get; set; } = 9.0f;
	// 攻击帧动画播放速度
	[Export] public float AttackFps { get; set; } = 14.0f;
	// 发现并开始追击玩家的水平距离
	[Export] public float ChaseRange { get; set; } = 20.0f;
	// 进入该水平距离后出招攻击
	[Export] public float AttackRange { get; set; } = 1.7f;
	// 一次攻击结束后的冷却时间（秒）
	[Export] public float AttackCooldown { get; set; } = 1.0f;
	// 每次攻击造成的伤害
	[Export] public int AttackDamage { get; set; } = 10;
	// 最大生命值
	[Export] public int MaxHealth { get; set; } = 30;
	// 挥砍判定生效的帧区间（含首尾，帧号从 0 开始）
	[Export] public int AttackActiveStartFrame { get; set; } = 1;
	[Export] public int AttackActiveEndFrame { get; set; } = 3;
	// 精灵着色，用来和玩家区分
	[Export] public Color SpriteTint { get; set; } = new Color(1.0f, 0.55f, 0.5f, 1.0f);

	[Export] public Texture2D IdleTexture { get; set; }
	[Export] public Texture2D WalkTexture { get; set; }
	[Export] public Texture2D AttackTexture { get; set; }

	private const int FrameRows = 4;
	private const int IdleWalkColumns = 4;
	private const int AttackColumns = 6;
	private const int DirectionLeft = 0;
	private const int DirectionRight = 1;
	private const int DirectionUp = 2;
	private const int DirectionDown = 3;

	private Sprite3D _sprite;
	private Area3D _attackHitbox;
	private CollisionShape3D _attackShape;
	private HealthBar _healthBar;

	private int _direction = DirectionDown;
	private int _frame;
	private float _frameTimer;
	private int _columns = IdleWalkColumns;
	private int _health;
	private bool _dead;
	private bool _attacking;
	private float _attackTimer;
	private float _attackCooldown;
	// 本次挥砍已经命中过的目标，避免同一刀重复扣血
	private readonly HashSet<ulong> _attackHits = new();

	public bool IsDead => _dead;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite3D>("Sprite");
		_attackHitbox = GetNode<Area3D>("AttackHitbox");
		_attackShape = GetNode<CollisionShape3D>("AttackHitbox/Shape");
		_healthBar = GetNode<HealthBar>("HealthBar");

		_sprite.Modulate = SpriteTint;
		if (IdleTexture != null)
		{
			ApplyTexture(IdleTexture, IdleWalkColumns);
		}

		_health = MaxHealth;
		_healthBar.SetRatio(1.0f);
		_attackShape.SetDeferred("disabled", true);
		_attackHitbox.AreaEntered += OnAttackAreaEntered;

		UpdateSpriteFrame();
	}

	// 换图集时按单帧宽度重算偏移，保证底边中点始终对齐节点原点（脚踩地面）
	private void ApplyTexture(Texture2D texture, int columns)
	{
		_sprite.Texture = texture;
		Vector2 size = texture.GetSize();
		_columns = columns;
		_sprite.Hframes = columns;
		_sprite.Vframes = FrameRows;
		_sprite.Centered = false;
		_sprite.Offset = new Vector2(-size.X / columns * 0.5f, 0.0f);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_dead)
		{
			return;
		}

		float dt = (float)delta;
		_attackCooldown = Mathf.Max(0.0f, _attackCooldown - dt);

		Player target = FindPlayer();

		Vector3 moveDirection = Vector3.Zero;
		bool moving = false;
		if (!_attacking && target != null)
		{
			Vector3 toTarget = target.GlobalPosition - GlobalPosition;
			toTarget.Y = 0.0f;
			float distance = toTarget.Length();
			if (distance <= AttackRange && _attackCooldown <= 0.0f)
			{
				StartAttack(toTarget);
			}
			else if (distance > AttackRange && distance <= ChaseRange && distance > 0.0001f)
			{
				moveDirection = toTarget / distance;
				moving = true;
				UpdateDirection(moveDirection);
			}
		}

		if (_attacking)
		{
			moveDirection = Vector3.Zero;
			moving = false;
		}

		// 水平速度平滑加减速
		Vector3 horizontal = new Vector3(Velocity.X, 0.0f, Velocity.Z);
		horizontal = horizontal.MoveToward(moveDirection * Speed, Acceleration * dt);

		// 垂直方向：贴地与重力
		float vertical = Velocity.Y;
		if (IsOnFloor())
		{
			if (vertical < 0.0f)
			{
				vertical = -0.1f;
			}
		}
		else
		{
			vertical -= Gravity * dt;
		}

		Velocity = new Vector3(horizontal.X, vertical, horizontal.Z);
		MoveAndSlide();

		if (_attacking)
		{
			UpdateAttack(dt);
		}
		else
		{
			UpdateAnimation(moving && IsOnFloor(), dt);
		}
	}

	// 找到仍然存活的玩家；玩家死亡消失后返回 null
	private Player FindPlayer()
	{
		Node node = GetTree().GetFirstNodeInGroup("player");
		if (node is Player player && IsInstanceValid(player) && !player.IsDead)
		{
			return player;
		}
		return null;
	}

	// 按方向选择朝向（与角色图集行一致：左、右、上、下）
	private void UpdateDirection(Vector3 direction)
	{
		if (Mathf.Abs(direction.X) > Mathf.Abs(direction.Z))
		{
			_direction = direction.X > 0.0f ? DirectionRight : DirectionLeft;
		}
		else
		{
			_direction = direction.Z > 0.0f ? DirectionDown : DirectionUp;
		}
	}

	// 朝向对应的世界前方向量
	private Vector3 DirectionVector()
	{
		switch (_direction)
		{
			case DirectionRight:
				return Vector3.Right;
			case DirectionLeft:
				return Vector3.Left;
			case DirectionUp:
				return Vector3.Forward; // 屏幕上方 = 世界 -Z
			default:
				return Vector3.Back; // 屏幕下方 = 世界 +Z
		}
	}

	private void StartAttack(Vector3 toTarget)
	{
		_attacking = true;
		_attackTimer = 0.0f;
		_attackCooldown = 0.0f;
		_attackHits.Clear();
		_frame = 0;
		_frameTimer = 0.0f;

		// 出招前转向玩家
		UpdateDirection(toTarget);
		// 判定盒摆在敌人前方，高度与身体中心对齐
		_attackHitbox.Position = DirectionVector() * 1.0f + new Vector3(0.0f, 1.05f, 0.0f);
		_attackShape.SetDeferred("disabled", true);

		if (AttackTexture != null)
		{
			ApplyTexture(AttackTexture, AttackColumns);
		}
		UpdateSpriteFrame();
	}

	private void UpdateAttack(float dt)
	{
		_attackTimer += dt;
		int frame = Mathf.FloorToInt(_attackTimer * AttackFps);
		if (frame >= _columns)
		{
			EndAttack();
			return;
		}

		_frame = frame;
		UpdateSpriteFrame();

		// 只在挥砍的生效帧打开判定盒
		bool active = frame >= AttackActiveStartFrame && frame <= AttackActiveEndFrame;
		_attackShape.SetDeferred("disabled", !active);
		if (active)
		{
			foreach (Area3D area in _attackHitbox.GetOverlappingAreas())
			{
				TryHitArea(area);
			}
		}
	}

	private void EndAttack()
	{
		_attacking = false;
		_attackShape.SetDeferred("disabled", true);
		_attackCooldown = AttackCooldown;
		_attackHits.Clear();
		_frame = 0;
		_frameTimer = 0.0f;
	}

	// 判定盒刚碰到玩家 Hurtbox 时的回调
	private void OnAttackAreaEntered(Area3D area)
	{
		if (!_attacking || _dead)
		{
			return;
		}
		int frame = Mathf.FloorToInt(_attackTimer * AttackFps);
		if (frame >= AttackActiveStartFrame && frame <= AttackActiveEndFrame)
		{
			TryHitArea(area);
		}
	}

	private void TryHitArea(Area3D area)
	{
		if (area == null)
		{
			return;
		}
		if (area.GetParent() is not Player player || player.IsDead)
		{
			return;
		}
		if (!_attackHits.Add(player.GetInstanceId()))
		{
			return;
		}
		player.TakeDamage(AttackDamage);
	}

	// 被玩家攻击命中时调用
	public void TakeDamage(int amount)
	{
		if (_dead || amount <= 0)
		{
			return;
		}
		_health = Mathf.Max(0, _health - amount);
		_healthBar.SetRatio((float)_health / MaxHealth);
		if (_health <= 0)
		{
			Die();
		}
	}

	// 死亡后从场景中消失
	private void Die()
	{
		_dead = true;
		_attacking = false;
		_attackShape.SetDeferred("disabled", true);
		QueueFree();
	}

	private void UpdateAnimation(bool walking, float dt)
	{
		Texture2D texture = walking ? WalkTexture : IdleTexture;
		if (texture != null && _sprite.Texture != texture)
		{
			ApplyTexture(texture, IdleWalkColumns);
		}

		if (walking)
		{
			_frameTimer += dt;
			float frameDuration = 1.0f / AnimationFps;
			while (_frameTimer >= frameDuration)
			{
				_frameTimer -= frameDuration;
				_frame = (_frame + 1) % _columns;
			}
		}
		else
		{
			_frame = 0;
			_frameTimer = 0.0f;
		}

		UpdateSpriteFrame();
	}

	private void UpdateSpriteFrame()
	{
		_sprite.FrameCoords = new Vector2I(_frame, _direction);
	}
}
