using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

public class FrameFactory
{
	private class DisplayFramesFile
	{
		public Dictionary<string, DisplayFrames> Towers { get; set; }
		public Dictionary<string, DisplayFrames> Projectiles { get; set; }
	}

	public class DisplayFrames
	{
		public int FrameCount { get; set; }
		public Dictionary<string, int> Labels { get; set; }
		public double[] Offset { get; set; }
	}

	private readonly Dictionary<string, string[]> _towerLabels = new Dictionary<string, string[]>();
	private readonly Dictionary<string, DisplayFrames> _towerFrames = new Dictionary<string, DisplayFrames>();
	private readonly Dictionary<string, string[]> _projectileLabels = new Dictionary<string, string[]>();
	private readonly Dictionary<string, DisplayFrames> _projectileFrames = new Dictionary<string, DisplayFrames>();


	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		Converters = { new JsonStringEnumConverter() },
	};

	private static string[] BuildLabels(DisplayFrames frames)
	{
		string[] result = new string[frames.FrameCount];
		foreach (var label in frames.Labels)
		{
			result[label.Value] = label.Key;
		}

		string current = null;
		for (int i = 0; i < result.Length; i++)
		{
			if (result[i] != null)
			{
				current = result[i];
			}
			else
			{
				result[i] = current;
			}
		}

		return result;
	}

	public string[] GetTowerLabels(string display)
	{
		if (_towerLabels.TryGetValue(display, out string[] labels))
		{
			return labels;
		}

		return null;
	}

	public DisplayFrames GetTowerFrameInfo(string display)
	{
		if (_towerFrames.TryGetValue(display, out DisplayFrames frames))
		{
			return frames;
		}

		return null;
	}

	public string[] GetProjectileLabels(string display)
	{
		if (_projectileLabels.TryGetValue(display, out string[] labels))
		{
			return labels;
		}

		return null;
	}

	public DisplayFrames GetProjectileFrameInfo(string display)
	{
		if (_projectileFrames.TryGetValue(display, out DisplayFrames frames))
		{
			return frames;
		}

		return null;
	}

	public static FrameFactory Load()
	{
		string json = Godot.FileAccess.GetFileAsString($"res://data/towers/display_frames.json");
		DisplayFramesFile file = JsonSerializer.Deserialize<DisplayFramesFile>(json, JsonOptions);

		FrameFactory factory = new FrameFactory();

		foreach (var entry in file.Towers)
		{
			factory._towerLabels[entry.Key] = BuildLabels(entry.Value);
			factory._towerFrames[entry.Key] = entry.Value;
		}
		foreach (var entry in file.Projectiles)
		{
			factory._projectileLabels[entry.Key] = BuildLabels(entry.Value);
			factory._projectileFrames[entry.Key] = entry.Value;
		}

		return factory;
	}
}
