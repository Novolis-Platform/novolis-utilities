using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Novolis.Avalonia.GraphicalProfile;
using Novolis.Avalonia.Torrent;
using Profile = Novolis.Avalonia.GraphicalProfile.GraphicalProfile;

namespace Torrent;

internal sealed class MainWindow : Window
{
    readonly TorrentSearchPanel _search;
    readonly TorrentSessionPanel _session = new();
    readonly TextBlock _subtitle;

    public MainWindow(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _search = new TorrentSearchPanel(httpClient);
        Profile.ApplyWindowChrome(this);
        Title = "Novolis Torrent";
        Width = 1180;
        Height = 820;
        MinWidth = 900;
        MinHeight = 620;

        _subtitle = new TextBlock
        {
            Text = "Search through a configured Torznab indexer or manage a local torrent transfer.",
            FontSize = 12,
            Foreground = Profile.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 0)
        };

        var sampleBtn = new Button
        {
            Content = "Load Core sample",
            Padding = new Thickness(12, 6),
            MinHeight = 30
        };
        sampleBtn.Click += (_, _) => TryLoadSample();

        var header = new Border
        {
            Padding = new Thickness(16, 12),
            Child = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("*,Auto"),
                Children =
                {
                    new StackPanel
                    {
                        Spacing = 2,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = "Novolis Torrent",
                                FontSize = 18,
                                FontWeight = FontWeight.SemiBold
                            },
                            _subtitle
                        }
                    },
                    Col(sampleBtn, 1)
                }
            }
        };
        header.Classes.Add("ngp-card");
        GraphicalProfileBinding.Bind(
            header,
            Border.BackgroundProperty,
            Profile.SurfaceResourceKey);
        GraphicalProfileBinding.Bind(
            header,
            Border.BorderBrushProperty,
            Profile.BorderResourceKey);
        header.BorderThickness = new Thickness(0, 0, 0, 1);

        var tabs = new TabControl
        {
            Margin = new Thickness(12, 0, 12, 12),
            Items =
            {
                new TabItem
                {
                    Header = "Search",
                    Content = _search,
                },
                new TabItem
                {
                    Header = "Transfers",
                    Content = _session,
                },
            },
        };

        Content = new DockPanel
        {
            LastChildFill = true,
            Children =
            {
                DockTop(header),
                tabs,
            }
        };

        Closed += (_, _) =>
        {
            _search.Dispose();
            _session.Dispose();
        };
        TryLoadSample(quiet: true);
    }

    void TryLoadSample(bool quiet = false)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "samples", "Core-current.iso.torrent"),
            Path.Combine(AppContext.BaseDirectory, "samples", "TinyCore-current.iso.torrent"),
            Path.Combine(AppContext.BaseDirectory, "Core-current.iso.torrent"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "samples", "Core-current.iso.torrent")),
        };

        foreach (var path in candidates)
        {
            if (!File.Exists(path)) continue;
            if (_session.TryLoadTorrent(path))
            {
                _subtitle.Text = $"Sample loaded · {Path.GetFileName(path)} — open Transfers and press Start to begin.";
                return;
            }
        }

        if (!quiet)
            _subtitle.Text = "Sample torrent not found. Add a .torrent from the Transfers tab.";
    }

    static Control DockTop(Control control)
    {
        DockPanel.SetDock(control, Dock.Top);
        return control;
    }

    static Control Col(Control c, int column)
    {
        Grid.SetColumn(c, column);
        c.VerticalAlignment = VerticalAlignment.Center;
        return c;
    }
}

