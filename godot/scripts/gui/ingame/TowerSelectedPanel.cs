using Godot;

public partial class TowerSelectedPanel : Control
{
	[Export] public Label TowerName { get; private set; }
	[Export] public Label PopCount { get; private set; }
	[Export] public Sprite2D Detail { get; private set; }
	[Export] public LabelSettings TargetLabelDefault { get; private set; }
	[Export] public LabelSettings TargetLabelSelected { get; private set; }
	[Export] public TextureButton First { get; private set; }
	[Export] public TextureButton Last { get; private set; }
	[Export] public TextureButton Close { get; private set; }
	[Export] public TextureButton Strong { get; private set; }
	[Export] public Label FirstLabel { get; private set; }
	[Export] public Label LastLabel { get; private set; }
	[Export] public Label CloseLabel { get; private set; }
	[Export] public Label StrongLabel { get; private set; }
	[Export] public TextureButton Sell { get; private set; }
	[Export] public Label SellText { get; private set; }
}
