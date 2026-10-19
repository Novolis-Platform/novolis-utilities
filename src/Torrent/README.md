# Novolis Torrent

Avalonia utility for torrent search, public tracker-list inspection, and local
BitTorrent transfers. Search uses a configured Torznab-compatible endpoint;
the app does not embed a search-site catalogue or credentials.

## Sample payload

The smoke command creates a deterministic local **Core-current.iso** fixture
when no sample is present. It then creates the `.torrent` and proves local
seed→leech without requiring an external download:

```powershell
dotnet run --project d:\novolis\novolis-utilities\src\Torrent\Torrent.csproj -c Release -- --smoke
```

## UI

```powershell
dotnet run --project d:\novolis\novolis-utilities\src\Torrent\Torrent.csproj -c Release
```

Use the **Search** tab to enter a Torznab endpoint and query. The optional
environment variables `NOVOLIS_TORRENT_TORZNAB_ENDPOINT` and
`NOVOLIS_TORRENT_TORZNAB_API_KEY` prefill the connection fields. The
**Refresh tracker lists** action reads newTrackon, ngosang/trackerslist, and
XIU2/TrackersListCollection.

Use the **Transfers** tab to **Load Core sample** → **Start**.

## What it exercises

| Component | Role |
|-----------|------|
| `Novolis.Transports.Torrent` | BitTorrent session engine |
| `Novolis.Transports.Torrent.Search` | Torznab search and result filters |
| `Novolis.Transports.Torrent.Trackers` | Public tracker-list aggregation |
| `TorrentSessionPanel` | Session controls in Avalonia |
| `TorrentProgressView` | Transfer progress UI |

## Related

| Package | Role |
|---------|------|
| `Novolis.Avalonia.Controls` | Torrent UI controls |

