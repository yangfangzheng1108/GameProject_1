using Godot;

/// <summary>
/// 2.5D 角色控制器：在地面（XZ 平面）上移动并可以跳跃。
/// 角色本体是固定 -45° 倾角的 Sprite3D（不随相机转动），按移动方向切换四方向帧动画。
/// </summary>
public partial class Player : CharacterBody3D
{
	// 每秒移动的格数（1 格 = 1 世界单位）
	[Export] public float Speed { get; set; } = 6.0f;
	// 地面上的加速度
	[Export] public float Acceleration { get; set; } = 45.0f;
	// 空中的加速度（操控稍微迟钝一点）
	[Export] public float AirAcceleration { get; set; } = 20.0f;
	// 起跳初速度
	[Export] public float JumpVelocity { get; set; } = 7.5f;
	// 重力加速度
	[Export] public float Gravity { get; set; } = 22.0f;
	// 帧动画播放速度
	[Export] public float AnimationFps { get; set; } = 9.0f;
	// 跳跃输入缓冲时间（秒）：按键落在两个物理帧之间时也不会丢
	[Export] public float JumpBufferTime { get; set; } = 0.12f;

	[Export] public Texture2D IdleTexture { get; set; }
	[Export] public Texture2D WalkTexture { get; set; }

	// 素材角色图为 4 列 x 4 行，每行一个朝向，顺序为：右、左、上（背面）、下（正面）
	private const int FrameColumns = 4;
	private const int FrameRows = 4;
	private const int DirectionRight = 0;
	private const int DirectionLeft = 1;
	private const int DirectionUp = 2;
	private const int DirectionDown = 3;

	private Sprite3D _sprite;
	private int _direction = DirectionDown;
	private int _frame;
	private float _frameTimer;
	// 跳跃请求的剩余缓冲时间
	private float _jumpBuffer;
	// 本次跳跃是否已做过松键截断，保证长短跳只截断一次
	private bool _jumpCut;

	public override void _Ready()
	{
		_sprite = GetNode<Sprite3D>("Sprite");

		_sprite.Hframes = FrameColumns;
		_sprite.Vframes = FrameRows;
		if (IdleTexture != null)
		{
			ApplyTexture(IdleTexture);
		}

		UpdateSpriteFrame();
	}

	// 换图集时按单帧宽度重算偏移，保证底边中点始终对齐节点原点（脚踩地面）
	private void ApplyTexture(Texture2D texture)
	{
		_sprite.Texture = texture;
		Vector2 size = texture.GetSize();
		_sprite.Centered = false;
		_sprite.Offset = new Vector2(-size.X / FrameColumns * 0.5f, 0.0f);
	}

	// 用输入事件捕获跳跃按键：IsActionJustPressed 的边沿标记只在一个物理帧有效，
	// 物理步与渲染帧错位时会被漏掉，事件驱动则不会丢按键
	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("jump"))
		{
			_jumpBuffer = JumpBufferTime;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		_jumpBuffer = Mathf.Max(0.0f, _jumpBuffer - dt);

		// 输入转成世界方向。相机是 -45° 俯视，屏幕上方对应世界 -Z
		Vector2 input = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
		Vector3 direction = new Vector3(input.X, 0.0f, input.Y);
		bool isMoving = direction.LengthSquared() > 0.0001f;
		if (isMoving)
		{
			direction = direction.Normalized();
			UpdateDirection(direction);
		}

		// 水平速度平滑加减速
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
			if (_jumpBuffer > 0.0f)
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

		UpdateAnimation(isMoving && IsOnFloor(), dt);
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

	private void UpdateAnimation(bool walking, float dt)
	{
		Texture2D texture = walking ? WalkTexture : IdleTexture;
		if (texture != null && _sprite.Texture != texture)
		{
			ApplyTexture(texture);
		}

		if (walking)
		{
			_frameTimer += dt;
			float frameDuration = 1.0f / AnimationFps;
			while (_frameTimer >= frameDuration)
			{
				_frameTimer -= frameDuration;
				_frame = (_frame + 1) % FrameColumns;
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
