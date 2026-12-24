namespace DeadOpsArcade3D.Services.Audio;

using static Raylib_cs.Raylib;

/// <summary>A sound that can be heard several times at once: without this, playing it again would cut it</summary>
public class SoundVoices
{
    private const string FOLDER = "./ressources/sound/";

    private readonly string _file;
    private readonly float _volume, _pitchChange;
    private readonly Sound[] _voices;
    private int _next;

    /// <summary>Describes the sound. It must be loaded before it is played</summary>
    /// <param name="file">Name of the file</param>
    /// <param name="voices">How many times it can be heard at once</param>
    /// <param name="volume">Volume of the sound when it is close, between 0 and 1</param>
    /// <param name="pitchChange">How much the pitch changes at random, so it does not always sound the same</param>
    public SoundVoices(string file, int voices, float volume, float pitchChange)
    {
        _file = file;
        _volume = volume;
        _pitchChange = pitchChange;
        _voices = new Sound[voices];
    }

    /// <summary>Loads the file</summary>
    public void Load()
    {
        _voices[0] = LoadSound(FOLDER + _file);
        for (int i = 1; i < _voices.Length; i++) _voices[i] = LoadSoundAlias(_voices[0]);
    }

    /// <summary>Frees the sound</summary>
    public void Unload()
    {
        for (int i = 1; i < _voices.Length; i++) UnloadSoundAlias(_voices[i]);
        UnloadSound(_voices[0]);
    }

    /// <summary>Plays the sound</summary>
    /// <param name="volume">Between 0 and 1</param>
    /// <param name="pan">From -1 on the left to 1 on the right</param>
    public void Play(float volume = 1, float pan = 0)
    {
        Sound voice = _voices[_next];
        _next = (_next + 1) % _voices.Length;
        SetSoundVolume(voice, _volume * volume);
        SetSoundPan(voice, pan);
        SetSoundPitch(voice, 1 + (Random.Shared.NextSingle() * 2 - 1) * _pitchChange);
        PlaySound(voice);
    }
}
