using Godot;

public partial class BurstLayer : Node2D
{
    private Level _level;

    public void Initialize(Level level)
    {
        _level = level;
        _level.BurstSpawned += OnBurstSpawned;
    }

    private void OnBurstSpawned(double x, double y, double rotation)
    {
        BurstView view = new BurstView();
        AddChild(view);
        view.Initialize(x, y, rotation);
    }

    public override void _ExitTree()
    {
        _level.BurstSpawned -= OnBurstSpawned;
    }
}
