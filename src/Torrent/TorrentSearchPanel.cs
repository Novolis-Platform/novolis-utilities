using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Novolis.Avalonia.GraphicalProfile;
using Novolis.Transports.Torrent.Search;
using Novolis.Transports.Torrent.Trackers;
using Profile = Novolis.Avalonia.GraphicalProfile.GraphicalProfile;

namespace Torrent;

internal sealed class TorrentSearchPanel : Border, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly TorrentTrackerCatalog _trackerCatalog;
    private readonly TextBox _endpoint;
    private readonly TextBox _apiKey;
    private readonly TextBox _term;
    private readonly TextBox _minimumSeeders;
    private readonly TextBox _minimumLeechers;
    private readonly TextBox _minimumRatio;
    private readonly TextBox _minimumAvailability;
    private readonly Button _searchButton;
    private readonly Button _refreshTrackersButton;
    private readonly TextBlock _status;
    private readonly TextBlock _trackerStatus;
    private readonly ListBox _results;
    private readonly ListBox _trackerResults;
    private CancellationTokenSource? _operationCancellation;
    private bool _disposed;

    public TorrentSearchPanel(HttpClient httpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
        _trackerCatalog = new TorrentTrackerCatalog(httpClient);

        _endpoint = new TextBox
        {
            Text = Environment.GetEnvironmentVariable(
                "NOVOLIS_TORRENT_TORZNAB_ENDPOINT"),
            PlaceholderText = "Torznab API endpoint",
            MinWidth = 420,
        };
        _apiKey = new TextBox
        {
            Text = Environment.GetEnvironmentVariable(
                "NOVOLIS_TORRENT_TORZNAB_API_KEY"),
            PlaceholderText = "API key (optional)",
            MinWidth = 240,
        };
        _term = new TextBox
        {
            PlaceholderText = "Search for a title, release, or file",
            MinWidth = 300,
        };
        _minimumSeeders = FilterBox("Min seeders");
        _minimumLeechers = FilterBox("Min leechers");
        _minimumRatio = FilterBox("Min ratio");
        _minimumAvailability = FilterBox("Min availability");
        _searchButton = ActionButton("Search");
        _refreshTrackersButton = ActionButton("Refresh tracker lists");
        _status = StatusText(
            "Configure a Torznab endpoint, enter a search term, and search.");
        _trackerStatus = StatusText(
            "Tracker lists are fetched on demand from all three configured sources.");
        _results = new ListBox
        {
            SelectionMode = SelectionMode.Single,
            ItemTemplate = new FuncDataTemplate<TorrentSearchResult>(
                (result, _) => BuildResultRow(result),
                supportsRecycling: true),
        };
        _trackerResults = new ListBox
        {
            Height = 118,
            ItemTemplate = new FuncDataTemplate<string>(
                (line, _) => new TextBlock
                {
                    Text = line,
                    Foreground = Profile.TextBrush,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(4, 2),
                },
                supportsRecycling: true),
        };

        _searchButton.Click += SearchButtonClicked;
        _refreshTrackersButton.Click += RefreshTrackersButtonClicked;
        _term.KeyDown += (_, args) =>
        {
            if (args.Key == Avalonia.Input.Key.Enter)
                SearchButtonClicked(_searchButton, new RoutedEventArgs());
        };

        GraphicalProfileBinding.Bind(
            this,
            BackgroundProperty,
            Profile.BackgroundResourceKey);
        Padding = new Thickness(16);
        Child = BuildLayout();
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _operationCancellation?.Cancel();
        _operationCancellation?.Dispose();
    }

    private Control BuildLayout()
    {
        var title = new TextBlock
        {
            Text = "Search and discover",
            FontSize = 24,
            FontWeight = FontWeight.Bold,
            Foreground = Profile.TextBrush,
        };
        var subtitle = new TextBlock
        {
            Text = "Search through a configured Torznab indexer and inspect maintained public tracker lists.",
            Foreground = Profile.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        };

        var searchCard = Card(
            new StackPanel
            {
                Spacing = 10,
                Children =
                {
                    title,
                    subtitle,
                    FieldRow(
                        "Torznab endpoint",
                        _endpoint,
                        _apiKey),
                    FieldRow(
                        "Search",
                        _term,
                        _searchButton),
                    BuildFilters(),
                    _status,
                },
            });

        var resultCard = Card(
            new DockPanel
            {
                LastChildFill = true,
                Children =
                {
                    DockTop(new TextBlock
                    {
                        Text = "Results",
                        FontSize = 18,
                        FontWeight = FontWeight.SemiBold,
                        Foreground = Profile.TextBrush,
                        Margin = new Thickness(0, 0, 0, 8),
                    }),
                    _results,
                },
            });

        var trackerCard = Card(
            new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 10,
                        Children =
                        {
                            new TextBlock
                            {
                                Text = "Public tracker sources",
                                FontSize = 18,
                                FontWeight = FontWeight.SemiBold,
                                Foreground = Profile.TextBrush,
                                VerticalAlignment = VerticalAlignment.Center,
                            },
                            _refreshTrackersButton,
                        },
                    },
                    _trackerStatus,
                    _trackerResults,
                },
            });

        var layout = new Grid
        {
            RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto"),
            RowSpacing = 12,
            Children =
            {
                Row(searchCard, 0),
                Row(
                    new TextBlock
                    {
                        Text = "Results are filtered locally after provider normalization. Missing metrics do not pass an active filter.",
                        Foreground = Profile.MutedBrush,
                        TextWrapping = TextWrapping.Wrap,
                    },
                    1),
                Row(resultCard, 2),
                Row(trackerCard, 3),
            },
        };
        return layout;
    }

    private Grid BuildFilters()
    {
        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,*,*,*"),
            ColumnSpacing = 8,
            Children =
            {
                FilterField("Seeders", _minimumSeeders, 0),
                FilterField("Leechers", _minimumLeechers, 1),
                FilterField("Ratio", _minimumRatio, 2),
                FilterField("Availability", _minimumAvailability, 3),
            },
        };
    }

    private Grid FieldRow(
        string label,
        Control primary,
        Control secondary)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
            ColumnSpacing = 8,
            Children =
            {
                new TextBlock
                {
                    Text = label,
                    Foreground = Profile.MutedBrush,
                    VerticalAlignment = VerticalAlignment.Center,
                    MinWidth = 132,
                },
                Column(primary, 1),
                Column(secondary, 2),
            },
        };
        return row;
    }

    private static StackPanel FilterField(
        string label,
        TextBox box,
        int column)
    {
        var field = new StackPanel
        {
            Spacing = 4,
            Children =
            {
                new TextBlock
                {
                    Text = label,
                    Foreground = Profile.MutedBrush,
                    FontSize = 12,
                },
                box,
            },
        };
        Grid.SetColumn(field, column);
        return field;
    }

    private Control BuildResultRow(TorrentSearchResult result)
    {
        var metadata = string.Join(
            "  ·  ",
            [
                result.SizeBytes is { } size ? FormatBytes(size) : "size unknown",
                result.Seeders is { } seeders ? $"↑ {seeders}" : "↑ —",
                result.Leechers is { } leechers ? $"↓ {leechers}" : "↓ —",
                result.EffectiveRatio is { } ratio
                    ? $"ratio {FormatRatio(ratio)}"
                    : "ratio —",
                result.Availability is { } availability
                    ? $"availability {availability:0.##}"
                    : "availability —",
            ]);
        var title = new TextBlock
        {
            Text = result.Name,
            Foreground = Profile.TextBrush,
            FontWeight = FontWeight.SemiBold,
            TextWrapping = TextWrapping.Wrap,
        };
        var detail = new TextBlock
        {
            Text = metadata,
            Foreground = Profile.MutedBrush,
            FontSize = 12,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children =
            {
                ResultButton(
                    "Copy magnet",
                    result.MagnetUri is not null,
                    async () => await CopyAsync(result.MagnetUri)),
                ResultButton(
                    "Open source",
                    result.TorrentUri is not null || result.MagnetUri is not null,
                    () => OpenResult(result)),
            },
        };
        var content = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 12,
            Children =
            {
                Column(
                    new StackPanel
                    {
                        Children = { title, detail },
                    },
                    0),
                Column(buttons, 1),
            },
        };
        return Card(content);
    }

    private Button ResultButton(
        string text,
        bool enabled,
        Func<Task> action)
    {
        var button = new Button
        {
            Content = text,
            IsEnabled = enabled,
        };
        button.Classes.Add("action-button");
        button.Click += async (_, _) =>
        {
            try
            {
                await action();
            }
            catch (Exception exception)
            {
                SetStatus($"Action failed: {exception.Message}");
            }
        };
        return button;
    }

    private async void SearchButtonClicked(
        object? sender,
        RoutedEventArgs args)
    {
        if (_disposed)
            return;

        if (!Uri.TryCreate(
                _endpoint.Text?.Trim(),
                UriKind.Absolute,
                out var endpoint)
            || endpoint.Scheme is not ("http" or "https"))
        {
            SetStatus("Enter an absolute HTTP or HTTPS Torznab endpoint.");
            return;
        }

        if (!TryReadFilter(_minimumSeeders, "seeders", out int? seeders)
            || !TryReadFilter(_minimumLeechers, "leechers", out int? leechers)
            || !TryReadDecimalFilter(
                _minimumRatio,
                "ratio",
                out decimal? ratio)
            || !TryReadDecimalFilter(
                _minimumAvailability,
                "availability",
                out decimal? availability))
        {
            return;
        }

        TorrentSearchQuery query;
        try
        {
            query = new TorrentSearchQuery(_term.Text ?? string.Empty)
            {
                MinimumSeeders = seeders,
                MinimumLeechers = leechers,
                MinimumRatio = ratio,
                MinimumAvailability = availability,
                SortBy = TorrentSearchSort.Seeders,
            };
            query.Validate();
        }
        catch (Exception exception)
        {
            SetStatus(exception.Message);
            return;
        }

        _operationCancellation?.Cancel();
        _operationCancellation?.Dispose();
        _operationCancellation = new CancellationTokenSource();
        var cancellationToken = _operationCancellation.Token;
        _searchButton.IsEnabled = false;
        SetStatus("Searching…");
        try
        {
            var provider = new TorznabSearchProvider(
                _httpClient,
                endpoint,
                _apiKey.Text);
            var search = new TorrentSearchClient(provider);
            var results = await search.SearchAsync(query, cancellationToken);
            if (_disposed)
                return;

            _results.ItemsSource = results;
            SetStatus(
                results.Count == 0
                    ? "No results matched the active filters."
                    : $"Found {results.Count} result(s) from {provider.Name}.");
        }
        catch (OperationCanceledException)
        {
            if (!_disposed)
                SetStatus("Search cancelled.");
        }
        catch (Exception exception)
        {
            SetStatus($"Search failed: {exception.Message}");
        }
        finally
        {
            if (!_disposed)
                _searchButton.IsEnabled = true;
        }
    }

    private async void RefreshTrackersButtonClicked(
        object? sender,
        RoutedEventArgs args)
    {
        if (_disposed)
            return;

        _refreshTrackersButton.IsEnabled = false;
        _trackerResults.ItemsSource = null;
        SetTrackerStatus("Refreshing newTrackon, ngosang, and XIU2 lists…");
        var lines = new List<string>();
        var total = 0;
        foreach (var source in _trackerCatalog.Sources)
        {
            try
            {
                var list = await source.GetAsync(
                    TorrentTrackerListKind.Best);
                total += list.Trackers.Count;
                lines.Add(
                    $"{list.Source}: {list.Trackers.Count} trackers · {list.Endpoint}");
            }
            catch (Exception exception)
            {
                lines.Add($"{source.Kind}: unavailable · {exception.Message}");
            }
        }

        _trackerResults.ItemsSource = lines;
        SetTrackerStatus(
            $"Loaded {total} tracker entries across the configured sources. Duplicate URLs are removed when using the library catalog API.");
        _refreshTrackersButton.IsEnabled = true;
    }

    private async Task CopyAsync(Uri? uri)
    {
        if (uri is null)
        {
            SetStatus("This result has no magnet URI.");
            return;
        }

        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null)
        {
            SetStatus("Clipboard is unavailable.");
            return;
        }

        await clipboard.SetTextAsync(uri.AbsoluteUri);
        SetStatus("Magnet URI copied to the clipboard.");
    }

    private Task OpenResult(TorrentSearchResult result)
    {
        var uri = result.TorrentUri ?? result.MagnetUri;
        if (uri is null)
        {
            SetStatus("This result has no downloadable URI.");
            return Task.CompletedTask;
        }

        Process.Start(
            new ProcessStartInfo
            {
                FileName = uri.AbsoluteUri,
                UseShellExecute = true,
            });
        return Task.CompletedTask;
    }

    private bool TryReadFilter(
        TextBox box,
        string label,
        out int? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(box.Text))
            return true;
        if (int.TryParse(
                box.Text,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsed)
            && parsed >= 0)
        {
            value = parsed;
            return true;
        }

        SetStatus($"The {label} filter must be a non-negative integer.");
        return false;
    }

    private bool TryReadDecimalFilter(
        TextBox box,
        string label,
        out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(box.Text))
            return true;
        if (decimal.TryParse(
                box.Text,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var parsed)
            && parsed >= 0)
        {
            value = parsed;
            return true;
        }

        SetStatus($"The {label} filter must be a non-negative number.");
        return false;
    }

    private static TextBox FilterBox(string watermark) =>
        new()
        {
            PlaceholderText = watermark,
            Width = 120,
        };

    private static TextBlock StatusText(string text) =>
        new()
        {
            Text = text,
            Foreground = Profile.MutedBrush,
            TextWrapping = TextWrapping.Wrap,
        };

    private static Border Card(Control child)
    {
        var card = new Border
        {
            Padding = new Thickness(14),
            Child = child,
        };
        card.Classes.Add("ngp-card");
        return card;
    }

    private static Button ActionButton(string content)
    {
        var button = new Button { Content = content };
        button.Classes.Add("action-button");
        return button;
    }

    private static Control DockTop(Control control)
    {
        DockPanel.SetDock(control, Dock.Top);
        return control;
    }

    private static Control Row(Control control, int row)
    {
        Grid.SetRow(control, row);
        return control;
    }

    private static Control Column(Control control, int column)
    {
        Grid.SetColumn(control, column);
        return control;
    }

    private void SetStatus(string text)
    {
        _status.Text = text;
    }

    private void SetTrackerStatus(string text)
    {
        _trackerStatus.Text = text;
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        var value = (double)bytes;
        string[] units = ["KB", "MB", "GB", "TB"];
        var index = -1;
        do
        {
            value /= 1024;
            index++;
        } while (value >= 1024 && index < units.Length - 1);

        return $"{value:0.##} {units[index]}";
    }

    private static string FormatRatio(decimal ratio)
    {
        return ratio == decimal.MaxValue ? "∞" : ratio.ToString("0.##");
    }
}
