using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace Milon;

public sealed record CurrencyInfo(string Code, string Name, string Symbol);

/// <summary>ISO currency names/symbols (from Windows culture data) and the words/symbols used to recognize prices.</summary>
public static class CurrencyCatalog
{
    private static readonly Lazy<IReadOnlyDictionary<string, CurrencyInfo>> Known = new(Build);

    public static readonly string[] Popular = { "USD", "EUR", "ILS", "GBP", "JPY", "CHF", "CAD", "AUD", "CNY", "INR" };

    public static IReadOnlyDictionary<string, CurrencyInfo> All => Known.Value;

    /// <summary>Symbols and words (English and Hebrew) that name a currency.</summary>
    public static readonly (string Alias, string Code)[] Words =
    {
        ("$", "USD"), ("US$", "USD"), ("dollar", "USD"), ("dollars", "USD"), ("דולר", "USD"), ("דולרים", "USD"),
        ("€", "EUR"), ("euro", "EUR"), ("euros", "EUR"), ("יורו", "EUR"),
        ("£", "GBP"), ("pound sterling", "GBP"), ("ליש\"ט", "GBP"), ("לירה שטרלינג", "GBP"),
        ("₪", "ILS"), ("NIS", "ILS"), ("ש\"ח", "ILS"), ("שח", "ILS"), ("שקל", "ILS"), ("שקלים", "ILS"), ("shekel", "ILS"), ("shekels", "ILS"),
        ("¥", "JPY"), ("yen", "JPY"), ("ין", "JPY"),
        ("₹", "INR"), ("rupee", "INR"), ("rupees", "INR"),
        ("₽", "RUB"), ("ruble", "RUB"), ("rubles", "RUB"), ("רובל", "RUB"),
        ("₩", "KRW"), ("₺", "TRY"), ("₴", "UAH"), ("₱", "PHP"), ("฿", "THB"), ("₫", "VND"), ("zł", "PLN"),
        ("C$", "CAD"), ("CA$", "CAD"), ("A$", "AUD"), ("AU$", "AUD"), ("NZ$", "NZD"), ("HK$", "HKD"), ("S$", "SGD"),
        ("R$", "BRL"), ("Mex$", "MXN"), ("yuan", "CNY"), ("RMB", "CNY"), ("franc", "CHF"), ("francs", "CHF"),
    };

    public static string NameOf(string code) => All.TryGetValue(code, out var info) ? info.Name : code;

    public static string SymbolOf(string code) => All.TryGetValue(code, out var info) ? info.Symbol : code;

    /// <summary>The setting value, or the currency of the Windows region (ILS in Israel), or USD.</summary>
    public static string Home(string? setting)
    {
        var code = setting?.Trim().ToUpperInvariant();
        if (code is { Length: 3 } && All.ContainsKey(code))
        {
            return code;
        }

        try
        {
            var region = RegionInfo.CurrentRegion.ISOCurrencySymbol;
            if (region.Length == 3)
            {
                return region.ToUpperInvariant();
            }
        }
        catch (Exception)
        {
            // Fall through to USD.
        }

        return "USD";
    }

    private static IReadOnlyDictionary<string, CurrencyInfo> Build()
    {
        var map = new Dictionary<string, CurrencyInfo>(StringComparer.Ordinal);
        foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            RegionInfo region;
            try
            {
                region = new RegionInfo(culture.Name);
            }
            catch (ArgumentException)
            {
                continue;
            }

            var code = region.ISOCurrencySymbol;
            if (code.Length != 3 || !code.All(char.IsAsciiLetterUpper))
            {
                continue;
            }

            // Prefer the issuing country (US for USD, IL for ILS) for the name and symbol.
            if (!map.ContainsKey(code) || code.StartsWith(region.TwoLetterISORegionName, StringComparison.Ordinal))
            {
                map[code] = new CurrencyInfo(code, region.CurrencyEnglishName, region.CurrencySymbol);
            }
        }

        map.TryAdd("USD", new CurrencyInfo("USD", "US Dollar", "$"));
        map.TryAdd("EUR", new CurrencyInfo("EUR", "Euro", "€"));
        map.TryAdd("ILS", new CurrencyInfo("ILS", "Israeli New Shekel", "₪"));
        return map;
    }
}

/// <summary>Exchange rates expressed as units of each currency per 1 USD.</summary>
public sealed class RatesSnapshot
{
    public string Source { get; set; } = "";
    public DateTime UpdatedUtc { get; set; }
    public DateTime FetchedUtc { get; set; }
    public Dictionary<string, double> Rates { get; set; } = new();
}

/// <summary>
/// Downloads exchange rates like Windows Calculator does: automatically once a day,
/// and on demand from the "Update rates" link. The last rates are cached for offline use.
/// </summary>
public sealed class CurrencyService
{
    public static readonly TimeSpan MaxAge = TimeSpan.FromHours(24);

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static readonly (string Name, string Url, Func<string, RatesSnapshot> Parse)[] Sources =
    {
        ("ExchangeRate-API", "https://open.er-api.com/v6/latest/USD", ParseOpenErApi),
        ("Currency API (jsDelivr)", "https://cdn.jsdelivr.net/npm/@fawazahmed0/currency-api@latest/v1/currencies/usd.json", ParseCurrencyApi),
        ("Currency API (Cloudflare)", "https://latest.currency-api.pages.dev/v1/currencies/usd.json", ParseCurrencyApi),
    };

    private readonly HttpClient _http;
    private readonly string _cachePath;
    private Task<bool>? _refresh;

    public CurrencyService(HttpClient http, string? cachePath = null)
    {
        _http = http;
        _cachePath = cachePath ?? Path.Combine(AppPaths.DataFolder, "rates.json");
        Current = LoadCache();
    }

    /// <summary>Raised on the calling thread when a refresh finishes (true = new rates).</summary>
    public event Action<bool>? RefreshCompleted;

    public RatesSnapshot? Current { get; internal set; }

    public string? LastError { get; private set; }

    public bool IsRefreshing => _refresh is { IsCompleted: false };

    public bool IsStale => Current == null || DateTime.UtcNow - Current.FetchedUtc > MaxAge;

    public double? Rate(string code) =>
        Current != null && Current.Rates.TryGetValue(code, out var rate) ? rate : null;

    public Task<bool> RefreshAsync()
    {
        if (_refresh is { IsCompleted: false })
        {
            return _refresh;
        }

        _refresh = RefreshCoreAsync();
        return _refresh;
    }

    private async Task<bool> RefreshCoreAsync()
    {
        var ok = false;
        foreach (var (name, url, parse) in Sources)
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                var json = await _http.GetStringAsync(url, cts.Token);
                var snapshot = parse(json);
                snapshot.Source = name;
                snapshot.FetchedUtc = DateTime.UtcNow;
                if (snapshot.Rates.Count < 20 || !snapshot.Rates.ContainsKey("EUR"))
                {
                    throw new InvalidDataException($"Only {snapshot.Rates.Count} usable rates were returned.");
                }

                Current = snapshot;
                LastError = null;
                SaveCache(snapshot);
                ok = true;
                break;
            }
            catch (Exception ex)
            {
                AppPaths.Log($"Exchange-rate download from {name} failed.", ex);
                LastError = ex is OperationCanceledException ? L.T("the request timed out") : ex.Message;
            }
        }

        RefreshCompleted?.Invoke(ok);
        return ok;
    }

    /// <summary>https://open.er-api.com/v6/latest/USD (ExchangeRate-API, updated daily).</summary>
    public static RatesSnapshot ParseOpenErApi(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.TryGetProperty("result", out var result) && result.GetString() != "success")
        {
            throw new InvalidDataException("ExchangeRate-API returned an error.");
        }

        var snapshot = new RatesSnapshot();
        if (root.TryGetProperty("time_last_update_unix", out var unix) && unix.TryGetInt64(out var seconds))
        {
            snapshot.UpdatedUtc = DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime;
        }

        if (root.TryGetProperty("rates", out var rates))
        {
            AddRates(snapshot, rates);
        }

        return snapshot;
    }

    /// <summary>fawazahmed0/currency-api: {"date":"2026-12-07","usd":{"eur":0.92,...}} (updated daily).</summary>
    public static RatesSnapshot ParseCurrencyApi(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var snapshot = new RatesSnapshot();
        if (root.TryGetProperty("date", out var date)
            && DateTime.TryParse(date.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
        {
            snapshot.UpdatedUtc = parsed;
        }

        if (root.TryGetProperty("usd", out var rates))
        {
            AddRates(snapshot, rates);
        }

        return snapshot;
    }

    private static void AddRates(RatesSnapshot snapshot, JsonElement rates)
    {
        if (rates.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        foreach (var property in rates.EnumerateObject())
        {
            var code = property.Name.ToUpperInvariant();
            // Only real ISO currencies (the second source also lists crypto and metals).
            if (property.Value.ValueKind == JsonValueKind.Number
                && property.Value.TryGetDouble(out var rate)
                && rate > 0 && double.IsFinite(rate)
                && CurrencyCatalog.All.ContainsKey(code))
            {
                snapshot.Rates[code] = rate;
            }
        }

        snapshot.Rates["USD"] = 1;
    }

    private RatesSnapshot? LoadCache()
    {
        try
        {
            if (File.Exists(_cachePath))
            {
                var snapshot = JsonSerializer.Deserialize<RatesSnapshot>(File.ReadAllText(_cachePath), JsonOptions);
                if (snapshot?.Rates is { Count: > 0 })
                {
                    return snapshot;
                }
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Reading the exchange-rate cache failed.", ex);
        }

        return null;
    }

    private void SaveCache(RatesSnapshot snapshot)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
            File.WriteAllText(_cachePath, JsonSerializer.Serialize(snapshot, JsonOptions));
        }
        catch (Exception ex)
        {
            AppPaths.Log("Writing the exchange-rate cache failed.", ex);
        }
    }
}
