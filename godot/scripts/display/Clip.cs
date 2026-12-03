using System.Collections.Generic;
using Godot;

public enum LabelCommand
{
	None = 0,
	GotoAndStop = 1,
	GotoAndPlay = 2,
	Stop = 3,
	Play = 4
}

public class LabelOverCommand
{
	public LabelCommand Command;
	public int FrameNoTo = -1;
	public string FrameLabelTo = null;
}

public class Clip
{
	public int FrameIndex;
	private string[] _labels;

	private bool _playing = true;

	public Dictionary<string, LabelOverCommand> LabelOver = new Dictionary<string, LabelOverCommand>();
	public string SourceDisplay;

	public bool Looping;

	public void Initialize(string display)
	{
		SourceDisplay = display;
		FrameIndex = 0;
		_labels = Main.Instance.FrameFactory.GetTowerLabels(display);
	}

	public void Process()
	{
		string label = _labels[FrameIndex];

		if (label != null && LabelOver.TryGetValue(label, out var overCommand) && (FrameIndex + 1 >= _labels.Length || label != _labels[FrameIndex + 1]))
		{
			switch (overCommand.Command)
			{
				case LabelCommand.GotoAndPlay:
					if (!string.IsNullOrEmpty(overCommand.FrameLabelTo))
					{
						GotoLabel(overCommand.FrameLabelTo);
					}
					else
					{
						FrameIndex = overCommand.FrameNoTo;
					}

					_playing = true;
					break;
				case LabelCommand.GotoAndStop:
					if (!string.IsNullOrEmpty(overCommand.FrameLabelTo))
					{
						GotoLabel(overCommand.FrameLabelTo);
					}
					else
					{
						FrameIndex = overCommand.FrameNoTo;
					}

					_playing = false;
					break;
			}
		}
		else if (_playing)
		{
			++FrameIndex;
			if (FrameIndex >= _labels.Length)
			{
				if (!Looping)
				{
					--FrameIndex;
					_playing = false;
				}
				else
				{
					FrameIndex = 0;
				}
			}
		}
	}

	public void GotoAndStop(int frame)
	{
		FrameIndex = frame;
		_playing = false;
	}

	public void GotoAndPlay(int frame)
	{
		FrameIndex = frame;
		_playing = true;
	}

	public void Stop()
	{
		_playing = false;
	}

	public void Play()
	{
		_playing = true;
	}

	public int FrameCount
	{
		get { return _labels.Length; }
	}

	public string CurrentLabel
	{
		get { return _labels[FrameIndex]; }
	}

	public int GetLabelIndex(string label)
	{
		for (int i = 0; i < _labels.Length; i++)
		{
			if (_labels[i] == label)
			{
				return i;
			}
		}

		return -1;
	}

	public void GotoLabel(string label)
	{
		for (int i = 0; i < _labels.Length; i++)
		{
			if (_labels[i] == label)
			{
				FrameIndex = i;
				break;
			}
		}
	}

	public bool HasLabel(string label)
	{
		foreach (var l in _labels)
		{
			if (l == label)
			{
				return true;
			}
		}

		return false;
	}
}
