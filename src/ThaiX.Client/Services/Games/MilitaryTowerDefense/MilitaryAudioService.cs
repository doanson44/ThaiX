using Microsoft.JSInterop;

namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

/// <summary>
/// Plays the legacy Military Tower Defense sound cues through the browser Audio elements.
/// The simulation only raises <see cref="MilitarySound"/> values; all playback lives here.
/// </summary>
public sealed class MilitaryAudioService(IJSRuntime jsRuntime) : IAsyncDisposable
{
    private const string MenuMusicFile = "85";
    private const string LevelNoiseFile = "84";
    private const double MenuMusicVolume = 0.9;
    private const double LevelNoiseVolume = 0.6;

    private IJSObjectReference? _module;
    private string? _soundBaseUri;
    private bool _musicPlaying;
    private bool _noisePlaying;

    public bool IsMuted { get; private set; } = true;

    public async Task InitializeAsync(string applicationBaseUri)
    {
        _soundBaseUri = new Uri(
            new Uri(applicationBaseUri, UriKind.Absolute),
            "games/military-tower-defense/assets/snd/").ToString();
        _module ??= await jsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/militaryAudio.js");
        await _module.InvokeVoidAsync("setMuted", IsMuted);
    }

    public Task PlayAsync(MilitarySound sound) =>
        PlayFileAsync(GetFileName(sound));

    public async Task StartMenuMusicAsync()
    {
        _musicPlaying = true;
        await LoopFileAsync(MenuMusicFile, MenuMusicVolume);
    }

    public async Task StopMenuMusicAsync()
    {
        _musicPlaying = false;
        await StopFileAsync(MenuMusicFile);
    }

    public async Task StartLevelNoiseAsync()
    {
        _noisePlaying = true;
        await LoopFileAsync(LevelNoiseFile, LevelNoiseVolume);
    }

    public async Task StopLevelNoiseAsync()
    {
        _noisePlaying = false;
        await StopFileAsync(LevelNoiseFile);
    }

    public async Task ToggleMuteAsync()
    {
        await SetMutedAsync(!IsMuted);
    }

    public async Task SetMutedAsync(bool muted)
    {
        IsMuted = muted;

        if (_module is null)
            return;

        await _module.InvokeVoidAsync("setMuted", muted);

        if (muted)
            return;

        if (_musicPlaying)
            await LoopFileAsync(MenuMusicFile, MenuMusicVolume);
        if (_noisePlaying)
            await LoopFileAsync(LevelNoiseFile, LevelNoiseVolume);
    }

    private async Task PlayFileAsync(string file)
    {
        if (_module is null || _soundBaseUri is null)
            return;

        await _module.InvokeVoidAsync("play", BuildUri(file), 1);
    }

    private async Task LoopFileAsync(string file, double volume)
    {
        if (_module is null || _soundBaseUri is null)
            return;

        await _module.InvokeVoidAsync("loop", BuildUri(file), volume);
    }

    private async Task StopFileAsync(string file)
    {
        if (_module is null || _soundBaseUri is null)
            return;

        await _module.InvokeVoidAsync("stopLoop", BuildUri(file));
    }

    private string BuildUri(string file) => _soundBaseUri + file + ".mp3";

    private static string GetFileName(MilitarySound sound) => sound switch
    {
        MilitarySound.Rifle => "74",
        MilitarySound.Shotgun => "70",
        MilitarySound.Sniper => "68",
        MilitarySound.Electro => "78",
        MilitarySound.Flame => "80",
        MilitarySound.MachineGun => "76",
        MilitarySound.Bio => "72",
        MilitarySound.Missile => "75",
        MilitarySound.Laser => "79",
        MilitarySound.Launcher => "71",
        MilitarySound.Explode => "66",
        MilitarySound.Splat => "83",
        _ => "66"
    };

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
            return;

        try
        {
            await _module.InvokeVoidAsync("stopAll");
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
    }
}