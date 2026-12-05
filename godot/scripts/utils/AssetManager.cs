using System.Collections.Generic;
using Godot;

public class AssetManager
{
	public class ClipFrames
	{
		public Texture2D[] Frames;
		public Vector2 Offset;
	}

	private readonly FrameFactory _frameFactory;

	private readonly Dictionary<string, ClipFrames> _towerDisplayCache = new Dictionary<string, ClipFrames>();
	private readonly Dictionary<string, ClipFrames> _projectileDisplayCache = new Dictionary<string, ClipFrames>();

	public readonly ClipFrames NormalBloons;
	public readonly ClipFrames RegenBloons;

	public readonly ClipFrames Burst;

	public AssetManager(FrameFactory frameFactory)
	{
		_frameFactory = frameFactory;

		NormalBloons = new ClipFrames()
		{
			Frames = LoadFolder("res://assets/bloons/normal", Bloon.BloonCount),
			Offset = Vector2.Zero
		};
		RegenBloons = new ClipFrames()
		{
			Frames = LoadFolder("res://assets/bloons/regen", (int)BloonType.MOAB), // load everything UNDER moabs (no such thing as a regen moab)
			Offset = Vector2.Zero
		};

		Burst = new ClipFrames
		{
			Frames = [GD.Load<Texture2D>("res://assets/bloons/burst.svg")],
			Offset = new Vector2(2.3f, -0.725f) // burst.svg's registration point
		};
	}

	private Texture2D[] LoadFolder(string path, int count)
	{
		Texture2D[] frames = new Texture2D[count];

		if (!ResourceLoader.Exists($"{path}/1.svg"))
		{
			GD.PushWarning($"Resource at {path} does not exist.");
			return frames;
		}

		for (int i = 0; i < count; i++)
		{
			frames[i] = GD.Load<Texture2D>($"{path}/{i + 1}.svg");
		}

		return frames;
	}

	private ClipFrames BuildClipFrames(Dictionary<string, ClipFrames> cache, string section, string display, FrameFactory.DisplayFrames info)
	{
		int frameCount = 1;

		if (info == null)
		{
			GD.PushWarning($"No {section} entry in display_frames.json exists for {display}.");
		}
		else
		{
			frameCount = info.FrameCount;
		}

		Texture2D[] loadedFrames = LoadFolder($"res://assets/{section}/{display}", frameCount);

		ClipFrames frames = new ClipFrames()
		{
			Frames = loadedFrames,
			Offset = info?.Offset == null ? Vector2.Zero : new Vector2((float)info.Offset[0], (float)info.Offset[1])
		};

		cache.Add(display, frames);

		return frames;
	}

	public ClipFrames GetTowerFrames(string display)
	{
		if (_towerDisplayCache.TryGetValue(display, out ClipFrames cachedFrames))
		{
			return cachedFrames;
		}

		return BuildClipFrames(_towerDisplayCache, "towers", display, _frameFactory.GetTowerFrameInfo(display));
	}

	public ClipFrames GetProjectileFrames(string display)
	{
		if (_projectileDisplayCache.TryGetValue(display, out ClipFrames cachedFrames))
		{
			return cachedFrames;
		}

		return BuildClipFrames(_projectileDisplayCache, "projectiles", display, _frameFactory.GetProjectileFrameInfo(display));
	}
}
