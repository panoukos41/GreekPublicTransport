using System.Reflection;
using Goo;
using Goo.Widgets;
using GPT.UI.Android.Abstract;
using GPT.UI.Android.Common;
using GPT.UI.Features.Settings;
using Microsoft.Extensions.DependencyInjection;
using R3;

namespace GPT.UI.Android.Features.Settings;

/// <summary>
/// The settings page: the OASA data (load it again, or delete it with a second tap), about the app (its version,
/// its source code and its issues) and the open-source libraries and icon it ships with their licences; a link opens in the browser.
/// </summary>
public sealed class SettingsPage : AppCell
{
    private const string SourceUrl = "https://github.com/panoukos41/GreekPublicTransport";
    private const string IssuesUrl = $"{SourceUrl}/issues";

    private static readonly string Version = typeof(SettingsPage).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "";

    private readonly SettingsViewModel _viewModel;
    private IDisposable? _updates;
    private WindowTimer? _confirm;

    public SettingsPage(IServiceProvider services)
    {
        _viewModel = ActivatorUtilities.CreateInstance<SettingsViewModel>(services);
    }

    protected override void Mounted()
    {
        _updates = R3.Observable.Merge(
                _viewModel.Status.AsUnitObservable(),
                _viewModel.ErrorMessage.AsUnitObservable())
            .Subscribe(_ => Post(static () => { }));
    }

    protected override void Unmounting()
    {
        _confirm?.Dispose();
        _updates?.Dispose();
        _viewModel.Dispose();
    }

    private void RefreshBusData() => RunOnPool(async ct => await _viewModel.RefreshBusData(ct), latest: "data");

    // The first tap asks to tap again within a few seconds, the second deletes.
    private void ClearBusData()
    {
        if (_confirm is null)
        {
            _confirm = After(TimeSpan.FromSeconds(4), () => _confirm = null);
            return;
        }

        _confirm.Dispose();
        _confirm = null;
        RunOnPool(async ct => await _viewModel.ClearBusData(ct), latest: "data");
    }

    protected override Blob Build()
    {
        var theme = Theme.Read();
        var status = _viewModel.ErrorMessage.Value ?? _viewModel.Status.Value;

        List<Blob> children =
        [
            Header(theme, "OASA data"),
            Item(theme, "Refresh the data", "Loaded again from OASA when opened, kept meanwhile for offline.", RefreshBusData),
            Item(theme, _confirm is null ? "Delete the data" : "Tap again to delete",
                "Frees the space, loaded again from OASA when opened. Bookmarks stay.", ClearBusData, last: status is null),
        ];
        if (status is not null) children.Add(new Text { Content = status, FontSize = 13, Color = Muted(theme), Padding = new Edges(4, 16, 12) });

        children.Add(Header(theme, "About"));
        children.Add(Item(theme, "Greek Public Transport", Version, null));
        children.Add(Item(theme, "Source code", "github.com/panoukos41/GreekPublicTransport", () => Links.Open(SourceUrl)));
        children.Add(Item(theme, "Issues", "Report a problem or suggest an idea on GitHub", () => Links.Open(IssuesUrl), last: true));

        children.Add(Header(theme, "Open-source licences"));
        for (var i = 0; i < Licence.All.Length; i++)
        {
            var licence = Licence.All[i];
            children.Add(Item(theme, licence.Name, licence.Id, () => Links.Open(licence.Url), last: i == Licence.All.Length - 1));
        }

        return new Column
        {
            Height = Length.Percent(100),
            OverflowY = Overflow.Scroll,
            OverflowFade = Edges.Only(top: 16, bottom: 16),
            Children = children,
        };
    }

    private static Color Muted(Theme? theme) => theme?.GetColor("muted-text") ?? default;

    private static Blob Header(Theme? theme, string title) => new Text
    {
        Content = title,
        FontSize = 13,
        FontWeight = 600,
        Color = theme?.GetColor("accent") ?? default,
        Padding = new Edges(20, 16, 6),
    };

    // A row with its title and a line under it; with no action it does not react to a tap.
    private static Blob Item(Theme? theme, string title, string subtitle, Action? onClick, bool last = false)
    {
        Blob[] content =
        [
            new Text { Content = title },
            new Text { Content = subtitle, FontSize = 12, Color = Muted(theme) },
        ];
        var border = last ? default : Edges.Only(bottom: 1);
        var borderColor = theme?.GetColor("border") ?? default;

        return onClick is null
            ? new Column { Gap = 2, Padding = new Edges(12, 16), BorderWidth = border, BorderColor = borderColor, Children = content }
            : new Button
            {
                FlexDirection = FlexDirection.Column,
                AlignItems = AlignItems.Start,
                Gap = 2,
                Padding = new Edges(12, 16),
                BorderWidth = border,
                BorderColor = borderColor,
                ActiveStyle = new Style { BackgroundColor = theme?.GetColor("pressed") ?? default },
                TransitionDuration = AppTheme.Press,
                OnClick = onClick,
                Children = content,
            };
    }
}
