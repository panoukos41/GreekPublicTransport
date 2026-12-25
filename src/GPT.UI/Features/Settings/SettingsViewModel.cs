using GPT.Features.Bus.Oasa;
using R3;

namespace GPT.UI.Features.Settings;

/// <summary>
/// The settings: the OASA data can be loaded again or deleted; the user data (bookmarks) stays.
/// </summary>
public sealed class SettingsViewModel : ViewModelBase
{
    private readonly OasaBusProvider _oasa;

    public SettingsViewModel(OasaBusProvider oasa)
    {
        _oasa = oasa;

        Disposables.Add(Status);
    }

    /// <summary>
    /// What the last action did, null before one.
    /// </summary>
    public BindableReactiveProperty<string?> Status { get; } = new();

    /// <summary>
    /// Marks all OASA data stale: it is loaded again the next time it is opened, and kept meanwhile for offline.
    /// </summary>
    public async ValueTask RefreshBusData(CancellationToken ct = default)
    {
        if (TryGet(await _oasa.Reset(ct: ct), out _)) Status.Value = "The OASA data loads again when opened.";
    }

    /// <summary>
    /// Deletes all OASA data: it is loaded again from OASA when opened, and is not there offline until then.
    /// </summary>
    public async ValueTask ClearBusData(CancellationToken ct = default)
    {
        if (TryGet(await _oasa.Clear(ct), out _)) Status.Value = "The OASA data was deleted.";
    }
}
