using Godot;

public class TowerSelectedState : InGameMenuState
{
	public Tower Tower;

	private RangeCombo _selectedRange;
	private readonly TowerSelectedPanel _panel;
	private readonly Level _level;

	private string _shownDetail;
	private bool _dirty;

	private Message _msg;

	public TowerSelectedState(InGameMenu menu) : base(menu)
	{
		_selectedRange = Menu.SelectedRange;
		_panel = Menu.TowerSelectedPanel;
		_level = Main.Instance.Level;

		_panel.First.Pressed += () => SetTargetPriority(Priority.First);
		_panel.Last.Pressed += () => SetTargetPriority(Priority.Last);
		_panel.Close.Pressed += () => SetTargetPriority(Priority.Close);
		_panel.Strong.Pressed += () => SetTargetPriority(Priority.Strong);
		_panel.Sell.Pressed += () => Sell();
	}

	public override void Enter(Message message)
	{
		MaxSound.Instance.Play(SoundId.Select);
		Tower = ((GameStateMessage)message).Tower;

		UpdateTowerOptionButtons();
		Menu.DefaultPanel.Visible = false;
		_panel.Visible = true;

		_shownDetail = null;
		RefreshInfo();

		_msg = message;

		Tower.Modified += OnTowerModified;
		_level.RoundEnded += OnTowerModified;

		_selectedRange.Position = new Vector2((float)Tower.X, (float)Tower.Y);
		_selectedRange.SetRange(Tower.Def.RangeOfVisibility, true);
		_selectedRange.ShowRange();
	}

	public override void Exit()
	{
		Tower.Modified -= OnTowerModified;
		_level.RoundEnded -= OnTowerModified;

		_panel.Visible = false;
		Menu.DefaultPanel.Visible = true;
		_selectedRange.HideRange();
	}

	private void Sell()
	{
		if (!Tower.CanSell)
		{
			return;
		}

		_level.AddCashWithoutMultiply(Tower.SpentOn * _level.SellScale);
		_level.SellTower(Tower);

		Machine.ChangeState(Menu.TowerNotSelectedState, _msg);
	}

	private void OnTowerModified()
	{
		_dirty = true;
	}

	private void UpdateTower()
	{
		if (Tower.Def == null)
		{
			Machine.ChangeState(Menu.TowerNotSelectedState, null);
			return;
		}

		RefreshInfo();
	}

	private void RefreshInfo()
	{
		if (_shownDetail != Tower.Def.DetailSmall)
		{
			_shownDetail = Tower.Def.DetailSmall;
			_panel.Detail.Texture = _shownDetail != null ? GD.Load<Texture2D>($"res://assets/play_ui/{_shownDetail}.svg") : null;
		}

		_panel.PopCount.Text = Tower.PopCount.ToString();
		_panel.SellText.Text = "SELL FOR $" + (int)(Tower.SpentOn * _level.SellScale);
		_panel.TowerName.Text = Tower.Def.Label;

		_selectedRange.Position = new Vector2((float)Tower.X, (float)Tower.Y);
		_selectedRange.SetRange(Tower.Def.RangeOfVisibility, true);
	}

	private void UpdateTowerOptionButtons()
	{
		if (Tower == null || Tower.Def == null)
		{
			return;
		}

		bool canTarget = Tower.Def.CanPriorityTarget;
		_panel.First.Visible = canTarget;
		_panel.Last.Visible = canTarget;
		_panel.Close.Visible = canTarget;
		_panel.Strong.Visible = canTarget;

		_panel.First.Disabled = Tower.TargetPriority == Priority.First;
		_panel.Last.Disabled = Tower.TargetPriority == Priority.Last;
		_panel.Close.Disabled = Tower.TargetPriority == Priority.Close;
		_panel.Strong.Disabled = Tower.TargetPriority == Priority.Strong;

		_panel.First.MouseDefaultCursorShape = _panel.First.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
		_panel.Last.MouseDefaultCursorShape = _panel.Last.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
		_panel.Close.MouseDefaultCursorShape = _panel.Close.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;
		_panel.Strong.MouseDefaultCursorShape = _panel.Strong.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;

		_panel.FirstLabel.LabelSettings = _panel.First.Disabled ? _panel.TargetLabelSelected : _panel.TargetLabelDefault;
		_panel.LastLabel.LabelSettings = _panel.Last.Disabled ? _panel.TargetLabelSelected : _panel.TargetLabelDefault;
		_panel.CloseLabel.LabelSettings = _panel.Close.Disabled ? _panel.TargetLabelSelected : _panel.TargetLabelDefault;
		_panel.StrongLabel.LabelSettings = _panel.Strong.Disabled ? _panel.TargetLabelSelected : _panel.TargetLabelDefault;
	}

	private void SetTargetPriority(Priority priority)
	{
		_level.SetTargetPriority(Tower, priority);
		UpdateTowerOptionButtons();
	}

	public override void Process(double delta)
	{
		if (_dirty)
		{
			_dirty = false;
			UpdateTower();
		}
	}

	public override State HandleMessage(Message message)
	{
		switch (((GameStateMessage)message).Type)
		{
			case GameStateMessageType.TowerSelected:
				return Menu.TowerSelectedState;
			case GameStateMessageType.TowerNotSelected:
				return Menu.TowerNotSelectedState;
			case GameStateMessageType.Cancel:
				return Menu.TowerNotSelectedState;
			default:
				return null;
		}
	}
}
