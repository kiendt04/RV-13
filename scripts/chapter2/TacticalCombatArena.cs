using Godot;
using System.Threading.Tasks;

/// <summary>
/// Đấu trường cận chiến chiến thuật cho Chương 2 (dùng cho cả Tutorial với Ông Bảo và trận đánh Đại):
/// - Đánh trực diện khi địch đang thủ không hiệu quả (bị đẩy lùi).
/// - Né [Shift] khỏi đòn lao để địch húc vào vật cản/tường hoặc mất đà -> đánh vào chân trụ/điểm mất thăng bằng [J / Chuột trái].
/// </summary>
public partial class TacticalCombatArena : Node2D
{
	private const string CellFightPath = "res://scenes/chapter2/chapter2_cell_fight.tscn";
	private const string Chapter3Path = "res://scenes/chapter3/chapter3_prison.tscn";
	private const string MainMenuPath = "res://scenes/ui/main_menu.tscn";

	[Export] public bool IsTutorial { get; set; } = true;
	[Export] public string EnemyDisplayName { get; set; } = "Đối thủ tập";
	[Export] public int EnemyMaxHp { get; set; } = 65;
	[Export] public float EnemyChaseSpeed { get; set; } = 48.0f;
	[Export] public float TelegraphDuration { get; set; } = 0.78f;

	private enum EnemyState
	{
		Stalking,
		Telegraph,
		Charging,
		Staggered
	}

	private CharacterBody2D _playerBody;
	private Sprite2D _playerVisual;
	private CharacterBody2D _enemyBody;
	private Sprite2D _enemyVisual;
	private Line2D _chargeLine;
	private Node2D _baoObserver;
	private int _playerFacingRow = 3;
	private int _playerWalkStep = 1;
	private float _playerWalkTimer;
	private static readonly int[] WalkCycle = { 0, 1, 2, 1 };

	private ProgressBar _playerHpBar;
	private ProgressBar _enemyHpBar;
	private Label _enemyNameLabel;
	private Label _tacticLabel;
	private Label _floatingFeedback;
	private PanelContainer _defeatPanel;
	private Button _btnRetry;

	private int _playerHp = 100;
	private int _enemyHp;
	private bool _combatRunning;
	private bool _isDodging;
	private float _dodgeTimer;
	private float _dodgeCooldown;
	private Vector2 _dodgeDir = Vector2.Right;
	private float _attackCooldown;
	private float _invulnTimer;

	private EnemyState _enemyState = EnemyState.Stalking;
	private float _enemyStateTimer;
	private Vector2 _chargeDir = Vector2.Left;
	private float _feedbackTimer;
	private bool _showedDirectHitTip;

	public override async void _Ready()
	{
		_playerBody = GetNode<CharacterBody2D>("PlayerFighter");
		_playerVisual = GetNode<Sprite2D>("PlayerFighter/Body");
		_enemyBody = GetNode<CharacterBody2D>("EnemyFighter");
		_enemyVisual = GetNode<Sprite2D>("EnemyFighter/Body");
		_chargeLine = GetNode<Line2D>("ChargeLine");
		_baoObserver = GetNodeOrNull<Node2D>("BaoObserver");

		_playerHpBar = GetNode<ProgressBar>("HudLayer/TopBar/PlayerHpBar");
		_enemyHpBar = GetNode<ProgressBar>("HudLayer/TopBar/EnemyHpBar");
		_enemyNameLabel = GetNode<Label>("HudLayer/TopBar/EnemyNameLabel");
		_tacticLabel = GetNode<Label>("HudLayer/TacticLabel");
		_floatingFeedback = GetNode<Label>("HudLayer/FloatingFeedback");
		_defeatPanel = GetNode<PanelContainer>("HudLayer/DefeatPanel");
		_btnRetry = GetNode<Button>("HudLayer/DefeatPanel/Margin/VBox/BtnRetry");

		_btnRetry.Pressed += ResetMatch;
		_defeatPanel.Visible = false;
		_chargeLine.Visible = false;
		_floatingFeedback.Visible = false;

		_enemyNameLabel.Text = EnemyDisplayName;
		ApplyHpBarStyle(_playerHpBar, new Color(0.24f, 0.76f, 0.42f));
		ApplyHpBarStyle(_enemyHpBar, new Color(0.86f, 0.32f, 0.26f));
		ResetStatsOnly();

		await StartIntroDialogueAsync();
	}

	private static void ApplyHpBarStyle(ProgressBar bar, Color fillColor)
	{
		StyleBoxFlat bg = new() { BgColor = new Color(0.14f, 0.16f, 0.2f) };
		StyleBoxFlat fill = new() { BgColor = fillColor };
		bar.AddThemeStyleboxOverride("background", bg);
		bar.AddThemeStyleboxOverride("fill", fill);
	}

	private async Task StartIntroDialogueAsync()
	{
		if (IsTutorial)
		{
			await DialogueBox.Instance.ShowLinesAsync(new[]
			{
				new DialogueLine
				{
					Speaker = "ÔNG BẢO",
					Text = "Nhớ kỹ nguyên tắc: cậu nhẹ cân hơn đối thủ, tuyệt đối không đấu sức trực diện."
				},
				new DialogueLine
				{
					Speaker = "ÔNG BẢO",
					Text = "Di chuyển bằng [ WASD ]. Chờ địch gồng người chuẩn bị lao tới thì bấm [ Shift ] để né, dụ nó húc vào bàn/tường hoặc mất đà, rồi bấm [ phím J / Chuột trái ] đánh vào chân trụ!"
				}
			});
		}
		else
		{
			await DialogueBox.Instance.ShowLinesAsync(new[]
			{
				new DialogueLine
				{
					Speaker = "ĐẠI",
					Text = "Mày tưởng nằm phòng bệnh vài ngày là thành người à? Chiếc nhẫn của con nhỏ đó tao giữ rồi, làm gì được tao?"
				},
				new DialogueLine
				{
					Speaker = "LONG",
					Text = "Trả lại đây!"
				}
			});
		}

		if (!IsInsideTree()) return;
		_combatRunning = true;
		_tacticLabel.Text = "Di chuyển [ WASD ] • Né [ Shift ] • Đánh [ phím J / Chuột trái ] | Chờ địch lao rồi né!";
	}

	private void ResetStatsOnly()
	{
		_playerHp = 100;
		_enemyHp = EnemyMaxHp;
		_playerHpBar.MaxValue = 100;
		_playerHpBar.Value = _playerHp;
		_enemyHpBar.MaxValue = EnemyMaxHp;
		_enemyHpBar.Value = _enemyHp;

		_playerBody.Position = new Vector2(180, 200);
		_enemyBody.Position = new Vector2(460, 200);
		_enemyState = EnemyState.Stalking;
		_enemyStateTimer = 1.1f;
		_isDodging = false;
		_dodgeCooldown = 0f;
		_attackCooldown = 0f;
		_invulnTimer = 0f;
		_chargeLine.Visible = false;
		_enemyVisual.Modulate = Colors.White;
		_playerVisual.Modulate = Colors.White;
		_playerVisual.FrameCoords = new Vector2I(1, 3);
		_enemyVisual.Frame = 2;
	}

	private void ResetMatch()
	{
		_defeatPanel.Visible = false;
		ResetStatsOnly();
		_combatRunning = true;
		_tacticLabel.Text = "Thử lại! Né đòn lao bằng [Shift] rồi phản công vào lúc địch mất thăng bằng!";
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;

		if (_feedbackTimer > 0f)
		{
			_feedbackTimer -= dt;
			if (_feedbackTimer <= 0f) _floatingFeedback.Visible = false;
		}

		if (!_combatRunning || DialogueBox.Instance?.IsOpen == true || InspectOverlay.Instance?.IsOpen == true)
		{
			return;
		}

		UpdatePlayer(dt);
		UpdateEnemy(dt);
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (!_combatRunning || DialogueBox.Instance?.IsOpen == true || InspectOverlay.Instance?.IsOpen == true) return;
		if (PauseMenu.Instance?.IsPaused == true) return;

		if (@event is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			if (_attackCooldown <= 0f && !_isDodging)
			{
				GetViewport().SetInputAsHandled();
				PerformPlayerAttack();
			}
		}
	}

	private void UpdatePlayer(float dt)
	{
		if (_dodgeCooldown > 0f) _dodgeCooldown -= dt;
		if (_attackCooldown > 0f) _attackCooldown -= dt;
		if (_invulnTimer > 0f) _invulnTimer -= dt;

		if (Input.IsActionJustPressed("attack") && _attackCooldown <= 0f && !_isDodging)
		{
			PerformPlayerAttack();
		}

		Vector2 moveInput = Input.GetVector("move_left", "move_right", "move_up", "move_down");

		if (Input.IsActionJustPressed("dodge") && !_isDodging && _dodgeCooldown <= 0f)
		{
			_isDodging = true;
			_dodgeTimer = 0.22f;
			_dodgeCooldown = 0.65f;
			_invulnTimer = 0.26f;
			_dodgeDir = moveInput != Vector2.Zero ? moveInput.Normalized() : (_playerBody.Position - _enemyBody.Position).Normalized();
			AudioManager.Instance?.PlaySfx("res://assets/audio/dodge_whoosh.wav", -4.0f);
		}

		if (_isDodging)
		{
			_dodgeTimer -= dt;
			_playerVisual.Modulate = new Color(0.55f, 0.90f, 1.0f, 0.75f);
			_playerBody.Velocity = _dodgeDir * 265.0f;
			_playerBody.MoveAndSlide();
			if (_dodgeTimer <= 0f)
			{
				_isDodging = false;
				_playerVisual.Modulate = Colors.White;
			}
			return;
		}

		_playerVisual.Modulate = _invulnTimer > 0f
			? new Color(1.0f, 0.45f, 0.45f)
			: Colors.White;

		if (moveInput != Vector2.Zero)
		{
			_playerFacingRow = Mathf.Abs(moveInput.X) >= Mathf.Abs(moveInput.Y)
				? (moveInput.X < 0 ? 2 : 3)
				: (moveInput.Y < 0 ? 1 : 0);
			_playerWalkTimer += dt;
			if (_playerWalkTimer >= 0.12f)
			{
				_playerWalkTimer = 0f;
				_playerWalkStep = (_playerWalkStep + 1) % WalkCycle.Length;
			}
			_playerVisual.FrameCoords = new Vector2I(WalkCycle[_playerWalkStep], _playerFacingRow);
		}
		else
		{
			_playerVisual.FrameCoords = new Vector2I(1, _playerFacingRow);
		}

		_playerBody.Velocity = moveInput * 108.0f;
		_playerBody.MoveAndSlide();
	}

	private static int DirToFourFrame(Vector2 dir)
	{
		if (dir == Vector2.Zero) return 0;
		return Mathf.Abs(dir.X) >= Mathf.Abs(dir.Y)
			? (dir.X >= 0 ? 3 : 2)
			: (dir.Y >= 0 ? 0 : 1);
	}

	private void UpdateEnemy(float dt)
	{
		_enemyStateTimer -= dt;
		Vector2 toPlayer = _playerBody.Position - _enemyBody.Position;

		switch (_enemyState)
		{
			case EnemyState.Stalking:
				_enemyVisual.Modulate = Colors.White;
				_enemyVisual.Frame = DirToFourFrame(toPlayer);
				_enemyBody.Velocity = toPlayer.Length() > 26f ? toPlayer.Normalized() * EnemyChaseSpeed : Vector2.Zero;
				_enemyBody.MoveAndSlide();

				if (_enemyStateTimer <= 0f || toPlayer.Length() < 95f && _enemyStateTimer < 0.7f)
				{
					_enemyState = EnemyState.Telegraph;
					_enemyStateTimer = TelegraphDuration;
					_chargeDir = toPlayer == Vector2.Zero ? Vector2.Left : toPlayer.Normalized();
					_chargeLine.Points = new[] { _enemyBody.Position, _enemyBody.Position + _chargeDir * 145.0f };
					_chargeLine.Visible = true;
					_tacticLabel.Text = "! ĐỊCH CHUẨN BỊ LAO TỚI — BẤM [SHIFT] NÉ SANG BÊN !";
				}
				break;

			case EnemyState.Telegraph:
				_enemyBody.Velocity = Vector2.Zero;
				_enemyVisual.Frame = DirToFourFrame(_chargeDir);
				_enemyVisual.Modulate = Mathf.Sin(_enemyStateTimer * 28f) > 0 ? new Color(1.0f, 0.45f, 0.4f) : new Color(1.0f, 0.85f, 0.4f);
				if (_enemyStateTimer <= 0f)
				{
					_enemyState = EnemyState.Charging;
					_enemyStateTimer = 0.42f;
					_chargeLine.Visible = false;
				}
				break;

			case EnemyState.Charging:
				_enemyVisual.Modulate = new Color(1.0f, 0.52f, 0.45f);
				_enemyVisual.Frame = DirToFourFrame(_chargeDir);
				_enemyBody.Velocity = _chargeDir * 245.0f;
				_enemyBody.MoveAndSlide();

				// Kiểm tra trúng Player
				if (_playerBody.Position.DistanceTo(_enemyBody.Position) < 26.0f && _invulnTimer <= 0f)
				{
					DamagePlayer(20, (_playerBody.Position - _enemyBody.Position).Normalized());
					_enemyState = EnemyState.Stalking;
					_enemyStateTimer = 1.15f;
					_tacticLabel.Text = "Bị húc trúng! Hãy giữ khoảng cách và né sớm hơn bằng [Shift].";
					return;
				}

				// Đâm vào tường hoặc vật cản môi trường (bàn/giường) -> Choáng nặng!
				if (_enemyBody.GetSlideCollisionCount() > 0)
				{
					_enemyState = EnemyState.Staggered;
					_enemyStateTimer = 2.6f;
					AudioManager.Instance?.PlaySfx("res://assets/audio/door_slam.wav", -3.0f);
					ShowFeedback("HÚC VÀO VẬT CẢN — MẤT THĂNG BẰNG!", new Color(1.0f, 0.92f, 0.35f));
					_tacticLabel.Text = "ĐỊCH ĐANG CHOÁNG! Áp sát bấm [ phím J / Chuột trái ] đánh vào chân trụ!";
					return;
				}

				// Hết đà lao mà không trúng ai -> mất đà ngắn
				if (_enemyStateTimer <= 0f)
				{
					_enemyState = EnemyState.Staggered;
					_enemyStateTimer = 1.65f;
					ShowFeedback("MẤT ĐÀ — HỞ CHÂN TRỤ!", new Color(1.0f, 0.88f, 0.45f));
					_tacticLabel.Text = "ĐỊCH MẤT ĐÀ! Nhanh tay áp sát bấm [ phím J / Chuột trái ] phản công!";
				}
				break;

			case EnemyState.Staggered:
				_enemyBody.Velocity = Vector2.Zero;
				_enemyVisual.Modulate = new Color(1.0f, 0.88f, 0.42f);
				if (_enemyStateTimer <= 0f)
				{
					_enemyState = EnemyState.Stalking;
					_enemyStateTimer = 1.25f;
					_tacticLabel.Text = "Địch đã lấy lại thế thủ. Tiếp tục dụ nó lao vào vật cản!";
				}
				break;
		}
	}

	private async void PerformPlayerAttack()
	{
		_attackCooldown = 0.36f;
		AudioManager.Instance?.PlaySfx("res://assets/audio/dodge_whoosh.wav", -8.0f);

		// Nháy sáng thể hiện vung tay đánh
		_playerVisual.Modulate = new Color(1.4f, 1.4f, 1.4f);

		float dist = _playerBody.Position.DistanceTo(_enemyBody.Position);
		if (dist > 46.0f) return;

		if (_enemyState == EnemyState.Staggered)
		{
			AudioManager.Instance?.PlaySfx("res://assets/audio/punch_hit.wav", 0.0f);
			_enemyHp = Mathf.Max(0, _enemyHp - 34);
			_enemyHpBar.Value = _enemyHp;
			ShowFeedback("ĐÁNH TRÚNG CHÂN TRỤ! -34 HP", new Color(0.45f, 0.98f, 0.55f));

			if (_enemyHp <= 0)
			{
				await HandleVictoryAsync();
			}
		}
		else
		{
			// Đánh trực diện khi địch đang thủ: sát thương rất thấp & bị đẩy lùi
			AudioManager.Instance?.PlaySfx("res://assets/audio/punch_hit.wav", -9.0f);
			_enemyHp = Mathf.Max(1, _enemyHp - 2);
			_enemyHpBar.Value = _enemyHp;
			Vector2 pushBack = (_playerBody.Position - _enemyBody.Position).Normalized() * 24f;
			_playerBody.Position += pushBack;
			ShowFeedback("ĐỐI THỦ QUÁ KHỎE! ĐỪNG ĐẤU SỨC TRỰC DIỆN!", new Color(1.0f, 0.55f, 0.35f));

			if (IsTutorial && !_showedDirectHitTip)
			{
				_showedDirectHitTip = true;
				_combatRunning = false;
				await DialogueBox.Instance.ShowSingleAsync(
					"ÔNG BẢO",
					"Thấy chưa? Đánh thẳng mặt nó không ăn thua đâu! Hãy chờ nó lao hụt vào bàn hoặc tường cho mất thăng bằng rồi mới đánh!"
				);
				if (IsInsideTree()) _combatRunning = true;
			}
		}
	}

	private void DamagePlayer(int amount, Vector2 knockDir)
	{
		_playerHp = Mathf.Max(0, _playerHp - amount);
		_playerHpBar.Value = _playerHp;
		_invulnTimer = 0.7f;
		_playerBody.Position += knockDir * 22f;
		AudioManager.Instance?.PlaySfx("res://assets/audio/punch_hit.wav", -2.0f);
		ShowFeedback($"-{amount} HP!", new Color(1.0f, 0.32f, 0.32f));

		if (_playerHp <= 0)
		{
			_combatRunning = false;
			_defeatPanel.Visible = true;
			_btnRetry.GrabFocus();
		}
	}

	private void ShowFeedback(string text, Color color)
	{
		_floatingFeedback.Text = text;
		_floatingFeedback.AddThemeColorOverride("font_color", color);
		_floatingFeedback.Visible = true;
		_feedbackTimer = 1.25f;
	}

	private async Task HandleVictoryAsync()
	{
		_combatRunning = false;

		if (IsTutorial)
		{
			GameState.Instance.LearnedCombatTip = true;
			await DialogueBox.Instance.ShowLinesAsync(new[]
			{
				new DialogueLine
				{
					Speaker = "ÔNG BẢO",
					Text = "Khá lắm! Đánh vào điểm mất thăng bằng mới là cách kẻ yếu thắng kẻ mạnh."
				},
				new DialogueLine
				{
					Speaker = "ÔNG BẢO",
					Text = "Bây giờ quay về phòng giam đi — lấy lại chiếc nhẫn thuộc về cậu từ tay thằng Đại."
				}
			});
			if (!IsInsideTree()) return;
			await SceneTransition.Instance.FadeToSceneAsync(CellFightPath, 0.45f);
			return;
		}

		// Thắng Đại ở phòng giam -> lấy lại nhẫn -> nhận sách luyện võ -> kết Chương 2
		GameState.Instance.HasRing = true;
		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "ĐẠI",
				Text = "Hự... Mày... từ bao giờ mày đánh kiểu quái quỷ gì thế này?! Thôi... lấy lại đi!"
			},
			new DialogueLine
			{
				Speaker = "LONG",
				Text = "Đừng bao giờ đụng vào đồ của tao nữa."
			}
		});
		if (!IsInsideTree()) return;

		await InspectOverlay.Instance.ShowInspectAsync(
			"LẤY LẠI CHIẾC NHẪN ĐÍNH HÔN",
			"Long nhặt lại chiếc nhẫn từ tay Đại.\n\n" +
			"Mặt trong vòng nhẫn vẫn khắc rõ cái tên: NGÂN.\n" +
			"Lần đầu tiên sau ba tháng địa ngục, Long cảm thấy bản thân lấy lại được tự tin.",
			previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/ring.png"),
			placeholderColor: new Color(0.95f, 0.84f, 0.38f)
		);
		if (!IsInsideTree()) return;

		if (_baoObserver != null) _baoObserver.Visible = true;

		await DialogueBox.Instance.ShowLinesAsync(new[]
		{
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Làm tốt lắm. Giữ lấy quyển sách này — bên trong là cách rèn thân thể và kỹ thuật chiến đấu thực thụ."
			},
			new DialogueLine
			{
				Speaker = "ÔNG BẢO",
				Text = "Muốn thoát khỏi Trấn Thiên, từ ngày mai cậu phải tự rèn Thể lực, Mưu trí, Ảnh hưởng và Kỹ năng ngầm từng ca một."
			}
		});
		if (!IsInsideTree()) return;

		GameState.Instance.AddItem("martial_arts_book");
		await InspectOverlay.Instance.ShowInspectAsync(
			"QUYỂN SÁCH LUYỆN VÕ (MỞ KHÓA HỆ THỐNG CHỈ SỐ)",
			"Đã mở khóa 4 chỉ số cho Chương 3:\n" +
			"• Thể lực\n• Mưu trí\n• Ảnh hưởng\n• Kỹ năng ngầm\n\n" +
			"Long bắt đầu tập luyện theo hướng dẫn của ông Bảo để chuẩn bị cho kế hoạch vượt ngục.",
			previewTexture: GD.Load<Texture2D>("res://assets/sprites/items/martial_arts_book.png"),
			placeholderColor: new Color(0.78f, 0.35f, 0.28f)
		);
		if (!IsInsideTree()) return;

		GameState.Instance.CurrentChapter = 3;
		string nextScene = ResourceLoader.Exists(Chapter3Path) ? Chapter3Path : MainMenuPath;
		SaveManager.Instance?.SaveGame(nextScene);

		await SceneTransition.Instance.ShowTitleCardAsync(
			"CHƯƠNG 3 — CHINH PHỤC NHÀ TÙ",
			holdSeconds: 2.2f
		);
		if (!IsInsideTree()) return;

		if (ResourceLoader.Exists(Chapter3Path))
		{
			await SceneTransition.Instance.FadeToSceneAsync(Chapter3Path, 0.5f);
		}
		else
		{
			await DialogueBox.Instance.ShowSingleAsync(
				"HOÀN THÀNH CHƯƠNG 1 & CHƯƠNG 2",
				"Bạn đã hoàn thành toàn bộ Giai đoạn 3 (đánh bại Đại, lấy lại nhẫn và mở khóa sách luyện võ)! Giai đoạn 4 sẽ dựng Chương 3 (Vòng lặp 3 ca & 7 khu nhà tù)."
			);
			await SceneTransition.Instance.FadeToSceneAsync(MainMenuPath, 0.5f);
		}
	}
}
