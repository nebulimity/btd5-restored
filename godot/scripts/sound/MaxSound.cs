using Godot;

public enum SoundId
{
	Select,
	NonSelect,
	Place,
	Sell,
	Pop1,
	Pop2,
	Pop3,
	Pop4,

	Count // should always be last, used for arrays
}

public partial class MaxSound : Node
{
	public static MaxSound Instance { get; private set; }

	private const int ChannelCount = 32;
	private readonly int[] _counts = new int[(int)SoundId.Count];
	private readonly double[] _nextAllowed = new double[(int)SoundId.Count];

	private readonly AudioStreamPlayer[] _sfxPool = new AudioStreamPlayer[ChannelCount];
	private readonly SoundId[] _playerSounds = new SoundId[ChannelCount];
	private readonly AudioStream[] _streams = new AudioStream[(int)SoundId.Count];

	private bool _muted;
	private Level _level;

	public override void _Ready()
	{
		Instance = this;

		for (int i = 0; i < ChannelCount; i++)
		{
			int index = i;

			AudioStreamPlayer player = new AudioStreamPlayer() { Bus = "SFX" };
			_sfxPool[i] = player;
			AddChild(player);

			player.Finished += () => OnPlayerFinished(index);
		}

		_streams[(int)SoundId.Select] = GD.Load<AudioStream>("res://assets/audio/sfx/select.wav");
		_streams[(int)SoundId.NonSelect] = GD.Load<AudioStream>("res://assets/audio/sfx/non_select.wav");
		_streams[(int)SoundId.Place] = GD.Load<AudioStream>("res://assets/audio/sfx/place.wav");
		_streams[(int)SoundId.Sell] = GD.Load<AudioStream>("res://assets/audio/sfx/sell.wav");
		_streams[(int)SoundId.Pop1] = GD.Load<AudioStream>("res://assets/audio/sfx/pop_1.wav");
		_streams[(int)SoundId.Pop2] = GD.Load<AudioStream>("res://assets/audio/sfx/pop_2.wav");
		_streams[(int)SoundId.Pop3] = GD.Load<AudioStream>("res://assets/audio/sfx/pop_3.wav");
		_streams[(int)SoundId.Pop4] = GD.Load<AudioStream>("res://assets/audio/sfx/pop_4.wav");
	}

	public void Initialize(Level level)
	{
		_level = level;
		_level.SoundRequested += Play;
	}

	public void Detach()
	{
		_level.SoundRequested -= Play;
	}

	private void OnPlayerFinished(int index)
	{
		int soundIndex = (int)_playerSounds[index];

		if (_counts[soundIndex] > 0)
		{
			_counts[soundIndex]--;
		}
	}

	public void Play(SoundId id, double minInterval = 1, int loops = 0)
	{
		if (_muted)
		{
			return;
		}

		int sound = (int)id;
		double now = Time.GetTicksMsec() / 1000.0;

		if (_counts[sound] >= 5 || now < _nextAllowed[sound])
		{
			return;
		}

		int playerIndex = -1;
		for (int i = 0; i < _sfxPool.Length; i++)
		{
			if (!_sfxPool[i].Playing)
			{
				playerIndex = i;
				break;
			}
		}

		if (playerIndex == -1)
		{
			return;
		}

		AudioStreamPlayer player = _sfxPool[playerIndex];
		player.Stream = _streams[sound];
		_playerSounds[playerIndex] = id;
		player.Play();

		_counts[sound]++;
		_nextAllowed[sound] = now + minInterval * 0.01;

		if (loops > 0)
		{
			// todo
		}
	}
}
