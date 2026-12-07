using LaneOracle.Core.Drafting;
using Microsoft.JSInterop;

namespace LaneOracle.Web.Services;

/// <summary>
/// Persists player criteria and Personal Hero Pool atomically in localStorage under laneoracle.prefs.v1.
/// </summary>
public sealed class PlayerPreferencesStore
{
    private readonly IJSRuntime _jsRuntime;

    public PlayerPreferencesStore(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task<PlayerPreferences> LoadAsync(IReadOnlySet<int> validHeroIds)
    {
        try
        {
            var raw = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", PlayerPreferences.StorageKey);
            return PlayerPreferences.FromJson(raw, validHeroIds);
        }
        catch (JSException)
        {
            return PlayerPreferences.Default;
        }
        catch (InvalidOperationException)
        {
            return PlayerPreferences.Default;
        }
    }

    public async Task SaveAsync(PlayerPreferences preferences)
    {
        try
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", PlayerPreferences.StorageKey, preferences.ToJson());
        }
        catch (JSException)
        {
            // Ignore storage quota / privacy-mode failures so drafting stays responsive.
        }
        catch (InvalidOperationException)
        {
            // Ignore when JS interop is unavailable.
        }
    }
}
