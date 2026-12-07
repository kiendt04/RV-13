using Godot;
using System.Collections.Generic;

/// <summary>
/// Điều khiển nhân vật chính Long (2D top-down):
/// - Di chuyển 4/8 hướng mượt mà, tự khóa khi mở DialogueBox hoặc InspectOverlay.
/// - Quét các Interactable xung quanh và kích hoạt đối tượng gần nhất khi bấm [E / Space].
/// </summary>
public partial class PlayerController : CharacterBody2D
{
	[Export] public float MoveSpeed { get; set; } = 95.0f;
	[Export] public bool CanMove { get; set; } = true;
	[Export] public bool UseLabCoat { get; set; } = false;
	[Export] public Texture2D OverrideTexture { get; set; }

	private static readonly int[] WalkCycle = { 0, 1, 2, 1 };

	private Area2D _interactionArea;
	private Label _promptLabel;
	private Sprite2D _sprite;
	private Camera2D _camera;
	private readonly List<Interactable> _nearbyInteractables = new();
	private Interactable _currentTarget;
	private int _facingRow;
	private int _walkStep;
	private float _walkTimer;

	public override void _Ready()
	{
		_interactionArea = GetNode<Area2D>("InteractionArea");
		_promptLabel = GetNode<Label>("PromptLabel");
		_sprite = GetNode<Sprite2D>("Visual/Sprite");
		_camera = GetNode<Camera2D>("Camera2D");

		ApplyCharacterTexture();
		_sprite.FrameCoords = new Vector2I(1, 0);

		_promptLabel.Visible = false;
		_interactionArea.AreaEntered += OnAreaEntered;
		_interactionArea.AreaExited += OnAreaExited;
	}

	private void ApplyCharacterTexture()
	{
		if (OverrideTexture != null)
		{
			_sprite.Texture = OverrideTexture;
			return;
		}
		string path = UseLabCoat
			? "res://assets/sprites/long_lab.png"
			: "res://assets/sprites/long_prison.png";
		if (ResourceLoader.Exists(path))
		{
			_sprite.Texture = GD.Load<Texture2D>(path);
		}
	}

	/// <summary>
	/// Giới hạn vùng nhìn của Camera2D theo kích thước bản đồ hiện tại.
	/// </summary>
	public void SetCameraLimits(int left, int top, int right, int bottom)
	{
		if (_camera == null) return;
		_camera.LimitLeft = left;
		_camera.LimitTop = top;
		_camera.LimitRight = right;
		_camera.LimitBottom = bottom;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (IsInputLocked())
		{
			Velocity = Vector2.Zero;
			_promptLabel.Visible = false;
			SetIdleFrame();
			return;
		}

		Vector2 input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
		Velocity = input * MoveSpeed;
		MoveAndSlide();

		if (input != Vector2.Zero)
		{
			UpdateSpriteAnimation(input, (float)delta);
		}
		else
		{
			SetIdleFrame();
		}

		RefreshNearestInteractable();

		if (Input.IsActionJustPressed("interact") && _currentTarget != null)
		{
			_currentTarget.TriggerInteraction();
			RefreshNearestInteractable();
		}
	}

	private bool IsInputLocked()
	{
		return !CanMove
			|| DialogueBox.Instance?.IsOpen == true
			|| InspectOverlay.Instance?.IsOpen == true;
	}

	private void UpdateSpriteAnimation(Vector2 dir, float dt)
	{
		if (Mathf.Abs(dir.X) >= Mathf.Abs(dir.Y))
		{
			_facingRow = dir.X < 0 ? 2 : 3;
		}
		else
		{
			_facingRow = dir.Y < 0 ? 1 : 0;
		}

		_walkTimer += dt;
		if (_walkTimer >= 0.14f)
		{
			_walkTimer = 0f;
			_walkStep = (_walkStep + 1) % WalkCycle.Length;
		}
		_sprite.FrameCoords = new Vector2I(WalkCycle[_walkStep], _facingRow);
	}

	private void SetIdleFrame()
	{
		_walkTimer = 0f;
		_walkStep = 1;
		_sprite.FrameCoords = new Vector2I(1, _facingRow);
	}

	private void OnAreaEntered(Area2D area)
	{
		if (area is Interactable interactable && !_nearbyInteractables.Contains(interactable))
		{
			_nearbyInteractables.Add(interactable);
		}
	}

	private void OnAreaExited(Area2D area)
	{
		if (area is Interactable interactable)
		{
			interactable.SetHighlighted(false);
			_nearbyInteractables.Remove(interactable);
			if (_currentTarget == interactable)
			{
				_currentTarget = null;
			}
		}
	}

	private void RefreshNearestInteractable()
	{
		_nearbyInteractables.RemoveAll(i => !IsInstanceValid(i) || i.IsConsumed);

		Interactable nearest = null;
		float bestDistSq = float.MaxValue;

		foreach (Interactable candidate in _nearbyInteractables)
		{
			float distSq = GlobalPosition.DistanceSquaredTo(candidate.GlobalPosition);
			if (distSq < bestDistSq)
			{
				bestDistSq = distSq;
				nearest = candidate;
			}
		}

		if (_currentTarget != null && _currentTarget != nearest && IsInstanceValid(_currentTarget))
		{
			_currentTarget.SetHighlighted(false);
		}

		_currentTarget = nearest;

		if (_currentTarget != null)
		{
			_currentTarget.SetHighlighted(true);
			_promptLabel.Text = _currentTarget.PromptText;
			_promptLabel.Visible = true;
		}
		else
		{
			_promptLabel.Visible = false;
		}
	}
}
