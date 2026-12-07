using Godot;

/// <summary>
/// Lính gác / Drone tuần tra Stealth cho Chương 3:
/// - Hỗ trợ lộ trình nhiều điểm (Waypoints) dạng vòng chữ nhật / chữ L, hoặc quét góc tại chỗ.
/// - Dừng lại quét tầm nhìn (ScanSweep) ở các góc cua.
/// - Kiểm tra tia nhìn (Line-of-Sight Raycast): nấp sau Tủ/Vách cản sẽ che khuất tầm nhìn thật sự!
/// </summary>
public partial class GuardPatrol : Node2D
{
	[Signal]
	public delegate void PlayerDetectedEventHandler();

	[Export] public Vector2[] PatrolWaypoints { get; set; } = System.Array.Empty<Vector2>();
	[Export] public Vector2 PatrolOffset { get; set; } = new Vector2(180, 0);
	[Export] public float PatrolSpeed { get; set; } = 52.0f;
	[Export] public float CornerPauseSeconds { get; set; } = 0.45f;
	[Export] public float BaseSweepAngleDeg { get; set; } = 0.0f;
	[Export] public float SweepRangeDeg { get; set; } = 0.0f;
	[Export] public float SweepSpeed { get; set; } = 1.6f;
	[Export] public string GuardLabel { get; set; } = "Lính gác";
	[Export] public Texture2D SpriteSheet { get; set; }

	private Vector2[] _worldWaypoints;
	private int _wpIndex = 1;
	private float _pauseTimer;
	private float _sweepTime;

	private Node2D _visionPivot;
	private Area2D _visionArea;
	private Sprite2D _sprite;
	private PlayerController _playerInCone;
	private bool _triggered;

	public override void _Ready()
	{
		_visionPivot = GetNode<Node2D>("VisionPivot");
		_visionArea = GetNode<Area2D>("VisionPivot/VisionArea");
		_sprite = GetNode<Sprite2D>("Body");
		GetNode<Label>("Tag").Text = GuardLabel;

		ApplySpriteSheet();

		if (PatrolWaypoints != null && PatrolWaypoints.Length >= 2)
		{
			_worldWaypoints = new Vector2[PatrolWaypoints.Length];
			for (int i = 0; i < PatrolWaypoints.Length; i++)
			{
				_worldWaypoints[i] = Position + PatrolWaypoints[i];
			}
		}
		else if (PatrolOffset != Vector2.Zero)
		{
			_worldWaypoints = new[] { Position, Position + PatrolOffset };
		}
		else
		{
			_worldWaypoints = new[] { Position };
		}

		_visionPivot.Rotation = Mathf.DegToRad(BaseSweepAngleDeg);
		UpdateSpriteFacing();
		_visionArea.BodyEntered += OnVisionBodyEntered;
		_visionArea.BodyExited += OnVisionBodyExited;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!Visible || _triggered) return;
		if (DialogueBox.Instance?.IsOpen == true || InspectOverlay.Instance?.IsOpen == true) return;

		float dt = (float)delta;
		_sweepTime += dt;

		if (_worldWaypoints.Length == 1)
		{
			// Lính gác / Camera đứng tại chỗ quét qua lại
			float sweep = Mathf.Sin(_sweepTime * SweepSpeed) * Mathf.DegToRad(SweepRangeDeg);
			_visionPivot.Rotation = Mathf.DegToRad(BaseSweepAngleDeg) + sweep;
		}
		else if (_pauseTimer > 0f)
		{
			_pauseTimer -= dt;
			if (SweepRangeDeg > 0f)
			{
				float sweep = Mathf.Sin(_sweepTime * SweepSpeed * 2.0f) * Mathf.DegToRad(SweepRangeDeg * 0.5f);
				_visionPivot.Rotation += sweep * dt * 2.0f;
			}
		}
		else
		{
			Vector2 target = _worldWaypoints[_wpIndex];
			Vector2 diff = target - Position;

			if (diff.Length() < 3.5f)
			{
				Position = target;
				_wpIndex = (_wpIndex + 1) % _worldWaypoints.Length;
				_pauseTimer = CornerPauseSeconds;
			}
			else
			{
				Vector2 dir = diff.Normalized();
				Position += dir * PatrolSpeed * dt;
				float targetAngle = dir.Angle();
				_visionPivot.Rotation = Mathf.LerpAngle(_visionPivot.Rotation, targetAngle, dt * 8.0f);
			}
		}

		// Cập nhật hướng nhìn của sprite (0:Xuống, 1:Lên, 2:Trái, 3:Phải)
		UpdateSpriteFacing();

		// Kiểm tra tia nhìn xem có bị Tủ/Vách nấp che khuất không
		if (_playerInCone != null && IsInstanceValid(_playerInCone) && HasLineOfSight(_playerInCone))
		{
			_triggered = true;
			EmitSignal(SignalName.PlayerDetected);
		}
	}

	public void ResetPatrol()
	{
		_triggered = false;
		_playerInCone = null;
		_pauseTimer = 0f;
		_sweepTime = 0f;
		if (_worldWaypoints != null && _worldWaypoints.Length > 0)
		{
			Position = _worldWaypoints[0];
			_wpIndex = _worldWaypoints.Length > 1 ? 1 : 0;
		}
		_visionPivot.Rotation = Mathf.DegToRad(BaseSweepAngleDeg);
		UpdateSpriteFacing();
	}

	private void ApplySpriteSheet()
	{
		if (_sprite == null) return;
		if (SpriteSheet != null)
		{
			_sprite.Texture = SpriteSheet;
			return;
		}
		string label = GuardLabel ?? string.Empty;
		string path = "res://assets/sprites/guard_sheet.png";
		if (label.Contains("Drone", System.StringComparison.OrdinalIgnoreCase))
		{
			path = "res://assets/sprites/drone_sheet.png";
			_sprite.Position = new Vector2(0, -10);
		}
		else if (label.Contains("Nhiễm", System.StringComparison.OrdinalIgnoreCase)
			|| label.Contains("Xác", System.StringComparison.OrdinalIgnoreCase))
		{
			path = "res://assets/sprites/infected_sheet.png";
		}
		if (ResourceLoader.Exists(path))
		{
			_sprite.Texture = GD.Load<Texture2D>(path);
		}
	}

	private void UpdateSpriteFacing()
	{
		if (_sprite == null) return;
		Vector2 dir = Vector2.Right.Rotated(_visionPivot.Rotation);
		int frame = Mathf.Abs(dir.X) >= Mathf.Abs(dir.Y)
			? (dir.X >= 0 ? 3 : 2)
			: (dir.Y >= 0 ? 0 : 1);
		_sprite.Frame = frame;
	}

	private bool HasLineOfSight(PlayerController player)
	{
		PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;
		PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(
			GlobalPosition,
			player.GlobalPosition + new Vector2(0, -6)
		);
		query.CollideWithAreas = false;
		query.CollideWithBodies = true;

		Godot.Collections.Dictionary hit = space.IntersectRay(query);
		if (hit.Count == 0) return true;

		Variant collider = hit["collider"];
		return collider.Obj == player;
	}

	private void OnVisionBodyEntered(Node2D body)
	{
		if (body is PlayerController player)
		{
			_playerInCone = player;
		}
	}

	private void OnVisionBodyExited(Node2D body)
	{
		if (body == _playerInCone)
		{
			_playerInCone = null;
		}
	}
}
