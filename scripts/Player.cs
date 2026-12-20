using Godot;
using System.Collections.Generic;

/// <summary>
/// 2.5D 角色控制器：在地面（XZ 平面）上移动、跳跃并可以出拳攻击。
/// 角色本体是固定 -45° 倾角的 Sprite3D（不随相机转动），按移动方向切换四方向帧动画；攻击使用 30 帧 Punch 动画。
/// 通过 AttackHitbox 命中敌人的 Hurtbox 造成伤害，自身通过 Hurtbox 承受敌人攻击，血量归零后消失。
/// </summary>
public partial class Player : CharacterBody3D
{
	// 每秒移动的格数（1 格 = 1 世界单位）
	[Export] public float Speed { get; set; } = 6.0f;
	// 地面上的加速度
	[Export] public float Acceleration { get; set; } = 45.0f;
	// 空中的加速度，与地面保持一致，保证起跳后仍能自由移动
	[Export] public float AirAcceleration { get; set; } = 45.0f;
	// 起跳初速度
	[Export] public float JumpVelocity { get; set; } = 7.5f;
	// 重力加速度
	[Export] public float Gravity { get; set; } = 22.0f;
	// 行走帧动画播放速度
	[Export] public float AnimationFps { get; set; } = 24.0f;
	// 待机帧动画播放速度
	[Export] public float IdleFps { get; set; } = 12.0f;
	// 攻击帧动画播放速度
	[Export] public float AttackFps { get; set; } = 36.0f;
	// 跳跃输入缓冲时间（秒）：按键落在两个物理帧之间时也不会丢
	[Export] public float JumpBufferTime { get; set; } = 0.12f;
	// 攻击输入缓冲时间（秒）
	[Export] public float AttackBufferTime { get; set; } = 0.15f;
	// 每次攻击造成的伤害
	[Export] public int AttackDamage { get; set; } = 25;
	// 出拳判定生效的帧区间（含首尾，帧号从 0 开始）
	[Export] public int AttackActiveStartFrame { get; set; } = 10;
	[Export] public int AttackActiveEndFrame { get; set; } = 14;

	[Export] public Texture2D IdleTexture { get; set; }
	[Export] public Texture2D WalkTexture { get; set; }
	[Export] public Texture2D AttackTexture { get; set; }

	// Gamer 角色素材图为 4 行，每行一个朝向，顺序为：下（正面）、上（背面）、左、右
	// 待机 / 行走 / 攻击（Punch）均为 30 列，列数由贴图宽度 / 单帧宽度得出
	private const int FrameRows = 4;
	private const int IdleWalkColumns = 30;
	private const int AttackColumns = 30;
	private const int DirectionDown = 0;
	private const int DirectionUp = 1;
	private const int DirectionLeft = 2;
	private const int DirectionRight = 3;

	private Sprite3D _sprite;
	private Area3D _attackHitbox;
	private CollisionShape3D _attackShape;
	private HealthBar _healthBar;

	private int _direction = DirectionDown;
	private int _frame;
	private float _frameTimer;
	private int _columns = IdleWalkColumns;
	// 跳跃请求的剩余缓冲时间
	private float _jumpBuffer;
	// 本次跳跃是否已做过松键截断，保证长短跳只截断一次
	private bool _jumpCut;
	// 攻击请求的剩余缓冲时间
	private float _attackBuffer;
	// 是否正在播放攻击动画
	private bool _attacking;
	private float _attackTimer;
	// 本次挥砍已经命中过的敌人，避免同一刀重复扣血
	private readonly HashSet<ulong> _attackHits = new();

	// 玩家血量无限，始终保持存活
	public bool IsDead => false;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite3D>("Sprite");
		_attackHitbox = GetNode<Area3D>("AttackHitbox");
		_attackShape = GetNode<CollisionShape3D>("AttackHitbox/Shape");
		_healthBar = GetNode<HealthBar>("HealthBar");

		if (IdleTexture != null)
		{
			ApplyTexture(IdleTexture, IdleWalkColumns);
		}

		// 血量条始终保持满格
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

	// 用输入事件捕获跳跃 / 攻击按键：IsActionJustPressed 的边沿标记只在一个物理帧有效，
	// 物理步与渲染帧错位或多键同时按下时会丢按键，事件驱动则不会丢
	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("jump"))
		{
			_jumpBuffer = JumpBufferTime;
		}
		if (@event.IsActionPressed("attack"))
		{
			_attackBuffer = AttackBufferTime;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_jumpBuffer = Mathf.Max(0.0f, _jumpBuffer - dt);
		_attackBuffer = Mathf.Max(0.0f, _attackBuffer - dt);

		// 缓冲期内按下过攻击键就开始挥砍
		if (!_attacking && _attackBuffer > 0.0f)
		{
			StartAttack();
		}

		// 输入转成世界方向。相机是 -45° 俯视，屏幕上方对应世界 -Z
		Vector2 input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
		Vector3 direction = new Vector3(input.X, 0.0f, input.Y);
		bool isMoving = direction.LengthSquared() > 0.0001f;
		if (isMoving)
		{
			direction = direction.Normalized();
			// 攻击期间朝向锁定为出招方向，但地面和空中都可以正常移动
			if (!_attacking)
			{
				UpdateDirection(direction);
			}
		}

		// 水平速度平滑加减速（攻击期间不受影响，可以边走边砍）
		Vector3 horizontal = new Vector3(Velocity.X, 0.0f, Velocity.Z);
		float acceleration = IsOnFloor() ? Acceleration : AirAcceleration;
		horizontal = horizontal.MoveToward(direction * Speed, acceleration * dt);

		// 垂直速度：重力 + 跳跃
		float vertical = Velocity.Y;
		if (IsOnFloor())
		{
			if (vertical < 0.0f)
			{
				vertical = -0.1f; // 轻微下压，保证稳定贴地
			}
			// 缓冲期内按下过跳跃就起跳，不再依赖当前帧的边沿状态
			if (_jumpBuffer > 0.0f && !_attacking)
			{
				vertical = JumpVelocity;
				_jumpBuffer = 0.0f;
				_jumpCut = false;
			}
		}
		else
		{
			vertical -= Gravity * dt;
			// 松开跳跃键时提前下落，实现长短跳（每次跳跃只截断一次）
			if (!_jumpCut && vertical > 0.0f && !Input.IsActionPressed("jump"))
			{
				vertical *= 0.45f;
				_jumpCut = true;
			}
		}

		Velocity = new Vector3(horizontal.X, vertical, horizontal.Z);
		MoveAndSlide();

		if (_attacking)
		{
			UpdateAttack(dt);
		}
		else
		{
			// 空中按方向键时同样播放行走帧，移动反馈更直观
			UpdateAnimation(isMoving, dt);
		}
	}

	// 按移动方向选择朝向（以屏幕方向为准：右、左、上、下）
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

	// 朝向对应的世界前方向量（与动画行一致）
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

	private void StartAttack()
	{
		_attacking = true;
		_attackTimer = 0.0f;
		_attackBuffer = 0.0f;
		_attackHits.Clear();
		_frame = 0;
		_frameTimer = 0.0f;

		// 判定盒摆在角色前方，高度与身体中心对齐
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
		_attackHits.Clear();
		_frame = 0;
		_frameTimer = 0.0f;
	}

	// 判定盒刚碰到敌人 Hurtbox 时的回调（进入生效帧的瞬间就重叠也能命中）
	private void OnAttackAreaEntered(Area3D area)
	{
		if (!_attacking)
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
		if (area.GetParent() is not Enemy enemy || enemy.IsDead)
		{
			return;
		}
		if (!_attackHits.Add(enemy.GetInstanceId()))
		{
			return;
		}
		enemy.TakeDamage(AttackDamage);
	}

	// 被敌人攻击命中时由敌人调用；玩家血量无限，不扣血也不会死亡
	public void TakeDamage(int amount)
	{
	}

	private void UpdateAnimation(bool walking, float dt)
	{
		Texture2D texture = walking ? WalkTexture : IdleTexture;
		if (texture != null && _sprite.Texture != texture)
		{
			ApplyTexture(texture, IdleWalkColumns);
		}

		// 行走循环播放 Walk 图集，待机循环播放 Idle 图集（呼吸动画），两者帧数相同
		float fps = walking ? AnimationFps : IdleFps;
		if (texture != null && fps > 0.0f)
		{
			_frameTimer += dt;
			float frameDuration = 1.0f / fps;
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
