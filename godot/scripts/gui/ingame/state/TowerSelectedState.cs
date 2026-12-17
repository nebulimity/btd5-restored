using System.Collections.Generic;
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

	private readonly (TextureButton Button, Label Label, Priority Priority)[] _priorityButtons;

	public TowerSelectedState(InGameMenu menu) : base(menu)
	{
		_selectedRange = Menu.SelectedRange;
		_panel = Menu.TowerSelectedPanel;
		_level = Main.Instance.Level;

		_priorityButtons =
		[
			(_panel.First, _panel.FirstLabel, Priority.First),
			(_panel.Last, _panel.LastLabel, Priority.Last),
			(_panel.Close, _panel.CloseLabel, Priority.Close),
			(_panel.Strong, _panel.StrongLabel, Priority.Strong),
		];

		foreach (var entry in _priorityButtons)
		{
			entry.Button.Pressed += () => SetTargetPriority(entry.Priority);
			entry.Button.MouseEntered += () => SetTextColor(entry.Label, entry.Priority, true);
			entry.Button.MouseExited += () => SetTextColor(entry.Label, entry.Priority, false);
		}

		_panel.Sell.Pressed += Sell;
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

		foreach (var entry in _priorityButtons)
		{
			entry.Button.Visible = canTarget;
			entry.Button.Disabled = Tower.TargetPriority == entry.Priority;
			entry.Button.MouseDefaultCursorShape = entry.Button.Disabled ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand;

			SetTextColor(entry.Label, entry.Priority);
		}
	}

	private void SetTextColor(Label label, Priority priority, bool hovered = false)
	{
		label.LabelSettings = hovered || priority == Tower.TargetPriority ? _panel.TargetLabelSelected : _panel.TargetLabelDefault;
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
