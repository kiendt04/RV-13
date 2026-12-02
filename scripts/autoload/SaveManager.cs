using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Dữ liệu lưu xuống file JSON tại user://save.json.
/// </summary>
public class SaveData
{
	public string ScenePath { get; set; } = string.Empty;
	public int CurrentChapter { get; set; }
	public int CurrentDay { get; set; } = 1;
	public int CurrentShift { get; set; }
	public int Strength { get; set; } = 1;
	public int Wits { get; set; } = 1;
	public int Influence { get; set; }
	public int StealthSkill { get; set; }
	public bool HasRing { get; set; } = true;
	public bool KnowsTruthAboutNgan { get; set; }
	public bool LearnedCombatTip { get; set; }
	public int PrologueChoice { get; set; }
	public List<string> UnlockedAreas { get; set; } = new();
	public List<string> CluesViewed { get; set; } = new();
	public List<string> DailyActionsDone { get; set; } = new();
	public Dictionary<string, int> Inventory { get; set; } = new();
	public string SavedAtUtc { get; set; } = string.Empty;
}

/// <summary>
/// Autoload lưu / tải tiến độ game ra file JSON.
/// </summary>
public partial class SaveManager : Node
{
	public static SaveManager Instance { get; private set; }
	public const string SaveFilePath = "user://save.json";

	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		WriteIndented = true
	};

	public override void _Ready()
	{
		Instance = this;
	}

	public bool HasSaveFile() => FileAccess.FileExists(SaveFilePath);

	public bool SaveGame(string overrideScenePath = null)
	{
		GameState gs = GameState.Instance;
		if (gs == null) return false;

		string scenePath = overrideScenePath ?? GetTree().CurrentScene?.SceneFilePath ?? string.Empty;

		SaveData data = new()
		{
			ScenePath = scenePath,
			CurrentChapter = gs.CurrentChapter,
			CurrentDay = gs.CurrentDay,
			CurrentShift = (int)gs.CurrentShift,
			Strength = gs.Strength,
			Wits = gs.Wits,
			Influence = gs.Influence,
			StealthSkill = gs.StealthSkill,
			HasRing = gs.HasRing,
			KnowsTruthAboutNgan = gs.KnowsTruthAboutNgan,
			LearnedCombatTip = gs.LearnedCombatTip,
			PrologueChoice = gs.PrologueChoice,
			UnlockedAreas = new List<string>(gs.UnlockedAreas),
			CluesViewed = new List<string>(gs.CluesViewed),
			DailyActionsDone = new List<string>(gs.DailyActionsDone),
			Inventory = new Dictionary<string, int>(gs.Inventory),
			SavedAtUtc = DateTime.UtcNow.ToString("O")
		};

		using FileAccess file = FileAccess.Open(SaveFilePath, FileAccess.ModeFlags.Write);
		if (file == null)
		{
			GD.PushError($"Không thể ghi file save: {FileAccess.GetOpenError()}");
			return false;
		}

		file.StoreString(JsonSerializer.Serialize(data, JsonOptions));
		return true;
	}

	public SaveData ReadSaveData()
	{
		if (!HasSaveFile()) return null;

		using FileAccess file = FileAccess.Open(SaveFilePath, FileAccess.ModeFlags.Read);
		string json = file.GetAsText();
		return JsonSerializer.Deserialize<SaveData>(json);
	}

	public async Task<bool> LoadAndContinueAsync()
	{
		SaveData data = ReadSaveData();
		if (data == null || !RestoreState(data)) return false;

		string targetScene = data.ScenePath;
		if (string.IsNullOrEmpty(targetScene) || targetScene == "res://scenes/ui/main_menu.tscn")
		{
			if (data.CurrentChapter == 3 && ResourceLoader.Exists("res://scenes/chapter3/chapter3_prison.tscn"))
			{
				targetScene = "res://scenes/chapter3/chapter3_prison.tscn";
			}
			else if (data.CurrentChapter == 4 && ResourceLoader.Exists("res://scenes/chapter4/chapter4_outbreak.tscn"))
			{
				targetScene = "res://scenes/chapter4/chapter4_outbreak.tscn";
			}
		}

		if (!string.IsNullOrEmpty(targetScene)
			&& targetScene != "res://scenes/ui/main_menu.tscn"
			&& ResourceLoader.Exists(targetScene))
		{
			await SceneTransition.Instance.FadeToSceneAsync(targetScene);
			return true;
		}

		return false;
	}

	public bool RestoreState(SaveData data)
	{
		GameState gs = GameState.Instance;
		if (data == null || gs == null) return false;

		gs.CurrentChapter = data.CurrentChapter;
		gs.CurrentDay = data.CurrentDay;
		gs.CurrentShift = (GameState.Shift)data.CurrentShift;
		gs.Strength = data.Strength;
		gs.Wits = data.Wits;
		gs.Influence = data.Influence;
		gs.StealthSkill = data.StealthSkill;
		gs.HasRing = data.HasRing;
		gs.KnowsTruthAboutNgan = data.KnowsTruthAboutNgan;
		gs.LearnedCombatTip = data.LearnedCombatTip;
		gs.PrologueChoice = data.PrologueChoice;

		gs.UnlockedAreas.Clear();
		foreach (string area in data.UnlockedAreas) gs.UnlockedAreas.Add(area);

		gs.CluesViewed.Clear();
		foreach (string clue in data.CluesViewed) gs.CluesViewed.Add(clue);

		gs.DailyActionsDone.Clear();
		if (data.DailyActionsDone != null)
		{
			foreach (string act in data.DailyActionsDone) gs.DailyActionsDone.Add(act);
		}

		gs.Inventory.Clear();
		foreach (KeyValuePair<string, int> kv in data.Inventory) gs.Inventory[kv.Key] = kv.Value;

		return true;
	}
}
