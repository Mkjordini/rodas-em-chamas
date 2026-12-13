using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Vladmiro.Core;

namespace Vladmiro.Systems;

public sealed class AudioSystem : ISystem
{
    public int Priority => 20;

    private readonly Dictionary<string, SoundEffect> _soundEffects = new();
    private readonly Dictionary<string, SoundEffectInstance> _musicInstances = new();
    private SoundEffectInstance? _currentMusic;
    private float _musicFadeTimer;
    private string _targetMusic = "";
    private readonly Random _rng = new();

    public void Update(GameContext context, float dt)
    {
        // Update music crossfade
        if (_musicFadeTimer > 0)
        {
            _musicFadeTimer -= dt;
            if (_currentMusic != null && !string.IsNullOrEmpty(_targetMusic))
            {
                float t = 1f - _musicFadeTimer / 1f;
                _currentMusic.Volume = _currentMusic.Volume + (0f - _currentMusic.Volume) * t;
                if (_musicFadeTimer <= 0)
                {
                    _currentMusic.Stop();
                    PlayMusic(_targetMusic, context);
                    _targetMusic = "";
                }
            }
        }

        // Clean up finished sound instances
        var toRemove = _musicInstances.Where(kvp => kvp.Value.State == SoundState.Stopped).Select(kvp => kvp.Key).ToList();
        foreach (var key in toRemove)
        {
            _musicInstances[key].Dispose();
            _musicInstances.Remove(key);
        }
    }

    public void Initialize(GameContext context)
    {
        // Generate procedural sound effects
        // No external audio assets in this build; PlaySFX/PlayMusic are safe no-ops when missing.
    }

    public void PlaySFX(string name, GameContext context, float volume = 1f, float pitch = 0f, float pan = 0f)
    {
        if (context.SoundMuted) return;
        if (!_soundEffects.TryGetValue(name, out var sfx)) return;

        var instance = sfx.CreateInstance();
        instance.Volume = Math.Clamp(volume * context.SfxVolume * context.MasterVolume, 0f, 1f);
        instance.Pitch = Math.Clamp(pitch, -1f, 1f);
        instance.Pan = Math.Clamp(pan, -1f, 1f);
        instance.Play();
    }

    public void PlayMusic(string name, GameContext context, bool loop = true, float fadeDuration = 1f)
    {
        if (context.SoundMuted) return;
        if (_soundEffects.TryGetValue(name, out var sfx))
        {
            if (_currentMusic != null && _currentMusic.State == SoundState.Playing)
            {
                _targetMusic = name;
                _musicFadeTimer = fadeDuration;
                return;
            }

            _currentMusic = sfx.CreateInstance();
            _currentMusic.IsLooped = loop;
            _currentMusic.Volume = context.MusicVolume * context.MasterVolume;
            _currentMusic.Play();
        }
    }

    public void StopMusic(float fadeDuration = 1f)
    {
        if (_currentMusic != null)
        {
            _musicFadeTimer = fadeDuration;
            _targetMusic = "";
        }
    }

    public void SetMusicVolume(float volume, GameContext context)
    {
        if (_currentMusic != null)
        {
            _currentMusic.Volume = Math.Clamp(volume * context.MasterVolume, 0f, 1f);
        }
    }

    public void OnPlayerDash(GameContext context)
    {
        PlaySFX("dash", context, 0.7f, 0.2f);
    }

    public void OnPlayerHit(GameContext context)
    {
        PlaySFX("hit", context, 0.8f, -0.1f);
        context.TriggerScreenShake(8f, 0.2f);
    }

    public void OnPlayerHeal(GameContext context)
    {
        PlaySFX("heal", context, 0.6f, 0.3f);
    }

    public void OnPartCollect(GameContext context)
    {
        PlaySFX("collect", context, 0.7f, _rng.NextSingle() * 0.4f - 0.2f);
    }

    public void OnReward(GameContext context)
    {
        PlaySFX("reward", context, 0.8f, 0.2f);
    }

    public void OnBossPhaseChange(GameContext context)
    {
        PlaySFX("boss_phase", context, 1f, -0.2f);
        context.TriggerScreenShake(15f, 0.5f);
    }

    public void OnBossDefeated(GameContext context)
    {
        PlaySFX("victory", context, 1f, 0f);
        PlayMusic("victory_music", context, false);
    }

    public void OnGameOver(GameContext context)
    {
        StopMusic();
        PlaySFX("gameover", context, 1f, -0.3f);
    }

    public void OnMenuNavigate(GameContext context)
    {
        PlaySFX("menu_nav", context, 0.4f, 0f);
    }

    public void OnMenuSelect(GameContext context)
    {
        PlaySFX("menu_select", context, 0.6f, 0.1f);
    }

    public void OnDrift(GameContext context)
    {
        // Subtle continuous drift sound
        if (_rng.NextSingle() < 0.05f)
        {
            PlaySFX("drift", context, 0.3f, _rng.NextSingle() * 0.2f - 0.1f);
        }
    }

    private void GenerateProceduralSFX()
    {
        // Note: MonoGame doesn't support procedural SoundEffect generation easily
        // In a real game, you'd load .wav/.ogg files from Content
        // This is a placeholder structure - actual audio files should be added to Content pipeline
    }

    public void LoadContent(GameContext context)
    {
        // Load from Content pipeline when available
        // Example:
        // _soundEffects["dash"] = context.Content.Load<SoundEffect>("Audio/SFX/dash");
        // _soundEffects["hit"] = context.Content.Load<SoundEffect>("Audio/SFX/hit");
        // etc.
    }
}