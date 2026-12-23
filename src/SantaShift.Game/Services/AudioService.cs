using Raylib_cs;
using SantaShift.Core.Models;

namespace SantaShift.Game.Services;

/// <summary>
/// Sound IDs from GDD section 17. Each plays Content/audio/&lt;id&gt;.wav if that file exists. The shipped files are
/// synthesised by tools/audio/make_sfx.py; replace any of them with your own of the same name.
/// </summary>
public static class SoundIds
{
    public const string UiConfirm = "ui_confirm";
    public const string KitPickup = "kit_pickup";
    public const string AssemblyComplete = "assembly_complete";
    public const string RibbonComplete = "ribbon_complete";
    public const string DeliverySuccess = "delivery_success";
    public const string ActionRejected = "action_rejected";
    public const string PolicyChime = "policy_chime";
    public const string OrderExpired = "order_expired";
    public const string ShiftEnd = "shift_end";
    public const string HammerHit = "hammer_hit";
    public const string AssemblyBotched = "assembly_botched";
    public const string PunchClock = "punch_clock";
    public const string UiMove = "ui_move";
    public const string RibbonPick = "ribbon_pick";
    public const string CoalShovel = "coal_shovel";
    public const string CratePickup = "crate_pickup";
    public const string BinRestock = "bin_restock";
    public const string CoalDelivered = "coal_delivered";
    public const string Recycle = "recycle";
    public const string OrderNew = "order_new";
    public const string ClockTick = "clock_tick";
    public const string RoundClear = "round_clear";
    public const string RunOver = "run_over";
    public const string PerkPick = "perk_pick";
    public const string Unlock = "unlock";
    public const string JollyOn = "jolly_on";
    public const string SpiritLow = "spirit_low";

    // The winter update
    public const string HelperChirp = "helper_chirp", HelperUpset = "helper_upset", CoalBell = "coal_bell";
    public const string DoorsOpen = "doors_open", DoorCreak = "door_creak", YardBell = "yard_bell", TavernBell = "tavern_bell";
    public const string SnowThrow = "snow_throw", SnowHit = "snow_hit", SnowThud = "snow_thud", SnowRoll = "snow_roll";
    public const string SledJump = "sled_jump", SledBoost = "sled_boost", Gate = "gate", Token = "token";
    public const string Sip = "sip", Burp = "burp", Giggle = "giggle", Sparkle = "sparkle", Paper = "paper", Deer = "deer";
    public const string Knock = "knock", HoHo = "ho_ho", Yeti = "yeti_hum", SleighBells = "sleigh_bells", OvenBell = "oven_bell", Pipe = "pipe_icing";

    /// <summary>Footsteps in snow.</summary>
    public static readonly string[] SnowSteps = ["snow_step_1", "snow_step_2", "snow_step_3", "snow_step_4"];

    /// <summary>Footstep variants, picked at random so walking doesn't sound like a loop.</summary>
    public static readonly string[] Footsteps = ["footstep_1", "footstep_2", "footstep_3", "footstep_4"];

    public static readonly string[] All =
        [UiConfirm, KitPickup, AssemblyComplete, RibbonComplete, DeliverySuccess, ActionRejected, PolicyChime, OrderExpired, ShiftEnd,
         HammerHit, AssemblyBotched, PunchClock, UiMove, RibbonPick, CoalShovel, CratePickup, BinRestock, CoalDelivered, Recycle,
         OrderNew, ClockTick, RoundClear, RunOver, PerkPick, Unlock, JollyOn, SpiritLow, .. Footsteps,
         HelperChirp, HelperUpset, CoalBell, DoorsOpen, DoorCreak, YardBell, TavernBell, SnowThrow, SnowHit, SnowThud, SnowRoll,
         SledJump, SledBoost, Gate, Token, Sip, Burp, Giggle, Sparkle, Paper, Deer, Knock, HoHo, Yeti, SleighBells, OvenBell, Pipe, .. SnowSteps];
}

/// <summary>Music tracks. Each streams Content/audio/&lt;id&gt;.mp3 (or .ogg / .wav) if that file exists, looping.</summary>
public static class MusicIds
{
    /// <summary>Title, Santa's list and results: "Cozy Christmas Game Ambience" by blueeyedmonkey.</summary>
    public const string Menu = "music_menu";

    /// <summary>During a shift: "Toy Factory Jingle" by blueeyedmonkey.</summary>
    public const string Workshop = "music_workshop";

    /// <summary>Out in the yard: a music-box carol (tools/audio/make_music.py).</summary>
    public const string Yard = "music_yard";

    /// <summary>In the Tipsy Reindeer: a tavern jig on the same carols.</summary>
    public const string Tavern = "music_tavern";

    public static readonly string[] All = [Menu, Workshop, Yard, Tavern];

    /// <summary>The hearth's crackle (Content/audio/fire_loop.wav), streamed so it loops without a gap; an effect, not music.</summary>
    public const string FireLoop = "fire_loop";

    /// <summary>More loops under the music (see <see cref="Ambience"/>): winter wind, tavern voices, sled runners.</summary>
    public const string WindLoop = "wind_loop", CrowdLoop = "crowd_loop", SlideLoop = "slide_loop";
}

/// <summary>
/// How loud each background loop should be (0..1). Workshop is the shift's own tune heard from outside; Muffled (0..1) is how
/// much the walls take the treble off it and the fire, through a low-pass filter.
/// </summary>
public readonly record struct Ambience(float Fire = 0, float Wind = 0, float Crowd = 0, float Slide = 0, float Workshop = 0, float Muffled = 0);

/// <summary>Plays sound effects. Swappable; the game never depends on sound working (GDD section 14).</summary>
public interface IAudioService : IDisposable
{
    /// <param name="pitch">1 = as recorded; 1.1 plays 10% higher (and shorter).</param>
    /// <param name="pan">0 = left, 1 = right, 0.5 = the middle.</param>
    void Play(string soundId, float pitch = 1f, float pan = 0.5f);
    void ApplySettings(Settings settings);

    /// <summary>Call once per frame: fades towards <paramref name="musicId"/> (null = silence) and keeps the stream fed.</summary>
    void UpdateMusic(string? musicId, float dt);

    /// <summary>Call once per frame: eases every background loop towards its volume (of the effects volume), and the muffling.</summary>
    void UpdateAmbience(Ambience ambience, float dt);
}

/// <summary>Used when there is no audio device. Does nothing, safely.</summary>
public sealed class SilentAudioService : IAudioService
{
    public void Play(string soundId, float pitch = 1f, float pan = 0.5f) { }
    public void ApplySettings(Settings settings) { }
    public void UpdateMusic(string? musicId, float dt) { }
    public void UpdateAmbience(Ambience ambience, float dt) { }
    public void Dispose() { }
}

public sealed class RaylibAudioService : IAudioService
{
    private const double MinSecondsBetweenRepeats = 0.1; // stops rapid rejected-action spam (GDD section 17)

    private readonly Dictionary<string, Sound> _sounds = new();
    private readonly Dictionary<string, double> _lastPlayed = new();
    private float _effectsVolume = 0.7f;
    private float _musicVolume = 0.25f;

    /// <summary>Seconds for one track to fade out and the next to fade in.</summary>
    private const float FadeSeconds = 1.2f;

    private readonly Dictionary<string, Music> _music = new();
    private readonly Dictionary<string, float> _fade = new(); // 0..1 per loaded track
    private string? _wanted;

    /// <summary>The background loops that loaded, and how loud each is now (eased, so walking past or pausing never jumps).</summary>
    private readonly Dictionary<string, Music> _loops = new();
    private readonly Dictionary<string, float> _levels = new();
    private float _workshopLevel;
    private bool _workshopOutside; // the shift's tune is playing as something heard from the yard

    private RaylibAudioService() { }

    /// <summary>Opens the audio device, or returns a silent service if that fails.</summary>
    public static IAudioService Create(string audioDirectory)
    {
        try
        {
            Raylib.InitAudioDevice();
            if (!Raylib.IsAudioDeviceReady()) return new SilentAudioService();
        }
        catch (Exception) { return new SilentAudioService(); }

        var service = new RaylibAudioService();
        foreach (var id in SoundIds.All)
        {
            string path = Path.Combine(audioDirectory, id + ".wav");
            if (!File.Exists(path)) continue;
            var sound = Raylib.LoadSound(path);
            if (Raylib.IsSoundValid(sound)) service._sounds[id] = sound;
        }
        foreach (var id in MusicIds.All)
        {
            string? path = new[] { ".mp3", ".ogg", ".wav" }.Select(ext => Path.Combine(audioDirectory, id + ext)).FirstOrDefault(File.Exists);
            if (path == null) continue;
            var music = Raylib.LoadMusicStream(path);
            if (!Raylib.IsMusicValid(music)) continue;
            music.Looping = true;
            service._music[id] = music;
            service._fade[id] = 0f;
        }
        foreach (var id in new[] { MusicIds.FireLoop, MusicIds.WindLoop, MusicIds.CrowdLoop, MusicIds.SlideLoop })
        {
            string path = Path.Combine(audioDirectory, id + ".wav");
            if (!File.Exists(path)) continue;
            var loop = Raylib.LoadMusicStream(path);
            if (!Raylib.IsMusicValid(loop)) continue;
            loop.Looping = true;
            service._loops[id] = loop;
            service._levels[id] = 0;
        }
        LowPass.Attach([.. service._music.Where(m => m.Key == MusicIds.Workshop).Select(m => m.Value), .. service._loops.Where(l => l.Key == MusicIds.FireLoop).Select(l => l.Value)]);
        return service;
    }

    public void Play(string soundId, float pitch = 1f, float pan = 0.5f)
    {
        if (!_sounds.TryGetValue(soundId, out var sound)) return;
        double now = Raylib.GetTime();
        if (_lastPlayed.TryGetValue(soundId, out double last) && now - last < MinSecondsBetweenRepeats) return;
        _lastPlayed[soundId] = now;
        Raylib.SetSoundVolume(sound, _effectsVolume);
        Raylib.SetSoundPitch(sound, pitch);
        Raylib.SetSoundPan(sound, pan);
        Raylib.PlaySound(sound);
    }

    public void ApplySettings(Settings settings)
    {
        Raylib.SetMasterVolume(settings.Muted ? 0 : settings.MasterVolume);
        _effectsVolume = settings.EffectsVolume;
        _musicVolume = settings.MusicVolume;
    }

    /// <summary>
    /// Crossfades: the wanted track fades in (from the top if it had faded right out, else from where it was), the
    /// others fade out and pause. Streams are fed a little every frame, so music never loads all at once.
    /// </summary>
    public void UpdateMusic(string? musicId, float dt)
    {
        if (musicId != _wanted && musicId != null && _music.TryGetValue(musicId, out var next) && !Raylib.IsMusicStreamPlaying(next))
        {
            if (_fade[musicId] <= 0f) Raylib.PlayMusicStream(next); else Raylib.ResumeMusicStream(next);
        }
        _wanted = musicId;

        foreach (var (id, music) in _music)
        {
            if (id == MusicIds.Workshop && _workshopOutside && id != _wanted) continue; // UpdateAmbience has it
            float target = id == _wanted ? 1f : 0f;
            float f = _fade[id];
            f = target > f ? Math.Min(target, f + dt / FadeSeconds) : Math.Max(target, f - dt / FadeSeconds);
            _fade[id] = f;
            if (!Raylib.IsMusicStreamPlaying(music)) continue;
            if (f <= 0f && target == 0f) { Raylib.PauseMusicStream(music); continue; }
            Raylib.SetMusicVolume(music, _musicVolume * f * f); // eased, so the swap sounds even
            Raylib.UpdateMusicStream(music);
        }
    }

    public void UpdateAmbience(Ambience a, float dt)
    {
        Loop(MusicIds.FireLoop, a.Fire, dt);
        Loop(MusicIds.WindLoop, a.Wind, dt);
        Loop(MusicIds.CrowdLoop, a.Crowd, dt);
        Loop(MusicIds.SlideLoop, a.Slide, dt, 0.15f);
        LowPass.Ease(a.Muffled, dt);

        // The shift's tune, faintly, through the workshop doors. It carries on from where the shift left it.
        if (!_music.TryGetValue(MusicIds.Workshop, out var tune) || _wanted == MusicIds.Workshop) { _workshopOutside = false; _workshopLevel = 0; return; }
        if (a.Workshop <= 0 && _workshopLevel <= 0) { _workshopOutside = false; return; }
        if (!_workshopOutside) { _workshopOutside = true; _workshopLevel = _fade[MusicIds.Workshop]; _fade[MusicIds.Workshop] = 0; }
        _workshopLevel = Towards(_workshopLevel, a.Workshop, dt / 0.8f);
        if (!Raylib.IsMusicStreamPlaying(tune)) { if (_workshopLevel <= 0) return; Raylib.PlayMusicStream(tune); }
        if (_workshopLevel <= 0) { Raylib.PauseMusicStream(tune); return; }
        Raylib.SetMusicVolume(tune, _musicVolume * 0.75f * _workshopLevel);
        Raylib.UpdateMusicStream(tune);
    }

    private void Loop(string id, float volume, float dt, float seconds = 0.6f)
    {
        if (!_loops.TryGetValue(id, out var loop)) return;
        float level = _levels[id] = Towards(_levels[id], Math.Clamp(volume, 0f, 1f), dt / seconds);
        bool playing = Raylib.IsMusicStreamPlaying(loop);
        if (level <= 0f)
        {
            if (playing) Raylib.PauseMusicStream(loop);
            return;
        }
        if (!playing) Raylib.PlayMusicStream(loop);
        Raylib.SetMusicVolume(loop, _effectsVolume * level);
        Raylib.UpdateMusicStream(loop);
    }

    private static float Towards(float value, float target, float step) => target > value ? Math.Min(target, value + step) : Math.Max(target, value - step);

    public void Dispose()
    {
        foreach (var sound in _sounds.Values) Raylib.UnloadSound(sound);
        _sounds.Clear();
        LowPass.Detach();
        foreach (var music in _music.Values) Raylib.UnloadMusicStream(music);
        _music.Clear();
        foreach (var loop in _loops.Values) Raylib.UnloadMusicStream(loop);
        _loops.Clear();
        Raylib.CloseAudioDevice();
    }
}

/// <summary>
/// The sound of the workshop from the other side of its doors: a two-stage low-pass filter on the shift's music and the
/// fire, run by the audio thread. Wide open (no change at all) indoors; closing down to a dull thump outside.
/// </summary>
internal static unsafe class LowPass
{
    private const float OpenHz = 20000, ShutHz = 420, SampleRate = 48000;
    private const int MaxStreams = 4;

    // One pair of filter stages for each stream and ear. Only the audio thread touches these.
    private static readonly float[] State = new float[MaxStreams * 4];
    private static volatile float _amount;
    private static readonly List<AudioStream> Attached = [];

    public static void Attach(IReadOnlyList<Music> streams)
    {
        if (OperatingSystem.IsBrowser()) return; // no calls back from the sound code there: the tune is only quieter outside, not duller
        delegate* unmanaged[Cdecl]<void*, uint, void>[] slots = [&First, &Second, &Third, &Fourth];
        for (int i = 0; i < Math.Min(MaxStreams, streams.Count); i++)
        {
            Raylib.AttachAudioStreamProcessor(streams[i].Stream, slots[i]);
            Attached.Add(streams[i].Stream);
        }
    }

    public static void Detach()
    {
        delegate* unmanaged[Cdecl]<void*, uint, void>[] slots = [&First, &Second, &Third, &Fourth];
        for (int i = 0; i < Attached.Count; i++) Raylib.DetachAudioStreamProcessor(Attached[i], slots[i]);
        Attached.Clear();
    }

    /// <summary>Moves towards how muffled it should be (0..1) over about half a second.</summary>
    public static void Ease(float target, float dt) => _amount += Math.Clamp(target - _amount, -dt * 2, dt * 2);

    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void First(void* buffer, uint frames) => Filter((float*)buffer, frames, 0);
    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void Second(void* buffer, uint frames) => Filter((float*)buffer, frames, 4);
    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void Third(void* buffer, uint frames) => Filter((float*)buffer, frames, 8);
    [System.Runtime.InteropServices.UnmanagedCallersOnly(CallConvs = [typeof(System.Runtime.CompilerServices.CallConvCdecl)])]
    private static void Fourth(void* buffer, uint frames) => Filter((float*)buffer, frames, 12);

    /// <summary>Raylib hands over stereo float samples in place.</summary>
    private static void Filter(float* samples, uint frames, int at)
    {
        float amount = _amount;
        if (amount < 0.004f) return;
        float hz = OpenHz * MathF.Pow(ShutHz / OpenHz, amount);
        float k = 1 - MathF.Exp(-MathF.Tau * hz / SampleRate);
        for (uint i = 0; i < frames; i++)
            for (int ear = 0; ear < 2; ear++)
            {
                ref float a = ref State[at + ear * 2];
                ref float b = ref State[at + ear * 2 + 1];
                a += (samples[i * 2 + ear] - a) * k;
                b += (a - b) * k;
                samples[i * 2 + ear] = b;
            }
    }
}
