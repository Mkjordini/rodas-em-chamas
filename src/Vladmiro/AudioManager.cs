using Microsoft.Xna.Framework.Audio;

namespace Vladmiro;

public sealed class AudioManager : IDisposable
{
    private readonly Dictionary<string, SoundEffect> sounds = new();
    private readonly Dictionary<string, SoundEffectInstance> instances = new();
    private bool muted;
    private bool musicEnabled = true;
    private float masterVolume = 1f;
    private float sfxVolume = 0.45f;
    private float musicVolume = 0.18f;

    public bool Muted
    {
        get => muted;
        set
        {
            muted = value;
            ApplyVolumes();
        }
    }

    public bool MusicEnabled
    {
        get => musicEnabled;
        set
        {
            musicEnabled = value;
            ApplyVolumes();
        }
    }

    public float MasterVolume
    {
        get => masterVolume;
        set
        {
            masterVolume = Math.Clamp(value, 0f, 1f);
            ApplyVolumes();
        }
    }

    public float SfxVolume
    {
        get => sfxVolume;
        set
        {
            sfxVolume = Math.Clamp(value, 0f, 1f);
            ApplyVolumes();
        }
    }

    public float MusicVolume
    {
        get => musicVolume;
        set
        {
            musicVolume = Math.Clamp(value, 0f, 1f);
            ApplyVolumes();
        }
    }

    public void Register(string name, SoundEffect sound)
    {
        if (sounds.ContainsKey(name)) return;
        sounds[name] = sound;
    }

    public SoundEffectInstance? CreateInstance(string name, bool loop = false)
    {
        if (!sounds.TryGetValue(name, out var sound)) return null;
        var instance = sound.CreateInstance();
        instance.IsLooped = loop;
        instances[name] = instance;
        ApplyVolumes();
        return instance;
    }

    public SoundEffectInstance? GetInstance(string name) =>
        instances.TryGetValue(name, out var inst) ? inst : null;

    public void Play(string name, float volumeScale = 1f, float pitch = 0f, float pan = 0f)
    {
        if (muted) return;
        if (!sounds.TryGetValue(name, out var sound)) return;
        sound.Play(sfxVolume * masterVolume * volumeScale, pitch, pan);
    }

    public void Stop(string name)
    {
        if (instances.TryGetValue(name, out var inst))
        {
            inst.Stop();
            inst.Dispose();
            instances.Remove(name);
        }
    }

    private void ApplyVolumes()
    {
        foreach (var inst in instances.Values)
        {
            if (inst.IsLooped)
                inst.Volume = muted || !musicEnabled ? 0 : musicVolume * masterVolume;
        }
    }

    public void Dispose()
    {
        foreach (var inst in instances.Values) inst.Dispose();
        instances.Clear();
        foreach (var sound in sounds.Values) sound.Dispose();
        sounds.Clear();
    }
}
