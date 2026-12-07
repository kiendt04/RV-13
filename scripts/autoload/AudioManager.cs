using Godot;
using System.Collections.Generic;

/// <summary>
/// Autoload quản lý nhạc nền (BGM) và hiệu ứng âm thanh (SFX) dùng chung toàn game.
/// Tự bỏ qua an toàn nếu file âm thanh placeholder chưa được thêm vào assets/audio/.
/// </summary>
public partial class AudioManager : Node
{
	public static AudioManager Instance { get; private set; }

	private AudioStreamPlayer _bgmPlayer;
	private readonly List<AudioStreamPlayer> _sfxPool = new();
	private int _sfxIndex;
	private string _currentBgmPath = string.Empty;
	private bool _loopBgm = true;

	private const int SfxPoolSize = 4;

	public override void _Ready()
	{
		Instance = this;

		_bgmPlayer = new AudioStreamPlayer { Name = "BgmPlayer" };
		_bgmPlayer.Finished += OnBgmFinished;
		AddChild(_bgmPlayer);

		for (int i = 0; i < SfxPoolSize; i++)
		{
			AudioStreamPlayer sfx = new() { Name = $"SfxPlayer_{i}" };
			AddChild(sfx);
			_sfxPool.Add(sfx);
		}
	}

	private void OnBgmFinished()
	{
		if (_loopBgm && !string.IsNullOrEmpty(_currentBgmPath) && _bgmPlayer.Stream != null)
		{
			_bgmPlayer.Play();
		}
	}

	public void PlayBgm(string resourcePath, float volumeDb = -4.0f, bool loop = true)
	{
		_loopBgm = loop;
		if (string.IsNullOrEmpty(resourcePath) || resourcePath == _currentBgmPath) return;

		if (!ResourceLoader.Exists(resourcePath))
		{
			GD.Print($"[AudioManager] Bỏ qua BGM chưa có file: {resourcePath}");
			return;
		}

		AudioStream stream = ResourceLoader.Load<AudioStream>(resourcePath);
		if (stream == null) return;

		_currentBgmPath = resourcePath;
		_bgmPlayer.Stream = stream;
		_bgmPlayer.VolumeDb = volumeDb;
		_bgmPlayer.Play();
	}

	public void StopBgm()
	{
		_currentBgmPath = string.Empty;
		_bgmPlayer.Stop();
	}

	public void PlaySfx(string resourcePath, float volumeDb = 0.0f)
	{
		if (string.IsNullOrEmpty(resourcePath)) return;

		if (!ResourceLoader.Exists(resourcePath))
		{
			GD.Print($"[AudioManager] Bỏ qua SFX chưa có file: {resourcePath}");
			return;
		}

		AudioStream stream = ResourceLoader.Load<AudioStream>(resourcePath);
		if (stream == null) return;

		AudioStreamPlayer player = _sfxPool[_sfxIndex];
		_sfxIndex = (_sfxIndex + 1) % _sfxPool.Count;

		player.Stream = stream;
		player.VolumeDb = volumeDb;
		player.Play();
	}
}
