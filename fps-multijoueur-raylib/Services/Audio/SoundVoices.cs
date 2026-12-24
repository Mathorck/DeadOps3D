namespace DeadOpsArcade3D.Services.Audio;

using static Raylib_cs.Raylib;

/// <summary>A sound that can be heard several times at once: without this, playing it again would cut it</summary>
public class SoundVoices
{
    private const string FOLDER = "./ressources/sound/";

    private readonly string[] _files;
    private readonly float _volume, _pitchChange;
    private readonly Sound[] _voices;
    private int _next;

    /// <summary>Describes the sound. It must be loaded before it is played</summary>
    /// <param name="name">Name of the file. With several takes, their number follows it: step1, step2...</param>
    /// <param name="takes">Number of recordings of this sound, played one after the other</param>
    /// <param name="voices">How many times each one can be heard at once</param>
    /// <param name="volume">Volume of the sound when it is close, between 0 and 1</param>
    /// <param name="pitchChange">How much the pitch changes at random, so it does not always sound the same</param>
    public SoundVoices(string name, int takes, int voices, float volume, float pitchChange)
    {
        _files = takes == 1 ? new[] { name } : Enumerable.Range(1, takes).Select(take => name + take).ToArray();
        _volume = volume;
        _pitchChange = pitchChange;
        _voices = new Sound[takes * voices];
    }

    /// <summary>Loads the files</summary>
    public void Load()
    {
        int takes = _files.Length;
        for (int i = 0; i < takes; i++) _voices[i] = LoadSound($"{FOLDER}{_files[i]}.wav");

        // Without a sound card nothing can be loaded, and Raylib would crash on a voice of a missing sound
        for (int i = takes; i < _voices.Length; i++)
            if (IsSoundValid(_voices[i % takes])) _voices[i] = LoadSoundAlias(_voices[i % takes]);
    }

    /// <summary>Frees the sound</summary>
    public void Unload()
    {
        for (int i = _voices.Length - 1; i >= 0; i--)
            if (i < _files.Length) UnloadSound(_voices[i]);
            else UnloadSoundAlias(_voices[i]);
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
