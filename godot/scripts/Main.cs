using System.Collections.Generic;
using Godot;

public partial class Main : Node
{
	public static Main Instance { get; private set; }
	public Level Level;

	public RoundsDef DefaultRounds;
	public TowerFactory TowerFactory;
	public TowerMenuSet TowerMenu;
	public FrameFactory FrameFactory;
	public AssetManager AssetManager;

	public Dictionary<string, Footprint> Footprints;

	public int BufferWidth = 800;
	public int BufferHeight = 600;
	public static bool IsWeb = OS.HasFeature("web");

	public override void _Ready()
	{
		Instance = this;

		DefaultRounds = RoundsDef.Load("default");
		TowerFactory = TowerFactory.Load();
		TowerMenu = TowerMenuSet.Load(TowerFactory);

		Footprints = TerrainLoader.LoadFootprints();
		FrameFactory = FrameFactory.Load();
		AssetManager = new AssetManager(FrameFactory);
	}

	public override void _Input(InputEvent @event)
	{
		if (@event.IsActionPressed("fullscreen"))
		{
			DisplayServer.WindowMode mode = DisplayServer.WindowGetMode();
			bool isFullscreen = mode == DisplayServer.WindowMode.Fullscreen;

			if (isFullscreen)
			{
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);

				if (IsWeb)
				{
					JavaScriptBridge.Eval("if (window.top.navigator.keyboard?.unlock) { window.top.navigator.keyboard.unlock(); }");
				}
			}
			else
			{
				DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);

				if (IsWeb)
				{
					JavaScriptBridge.Eval("if (window.top.navigator.keyboard?.lock) { window.top.navigator.keyboard.lock(['Escape']).catch(() => {}); }");
				}
			}
		}
	}
}
