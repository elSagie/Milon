using System.Globalization;

namespace Milon;

/// <summary>Unit lists (physical units plus currencies from the latest rates), conversion and formatting.</summary>
public sealed class ConverterEngine
{
    private readonly CurrencyService _currency;
    private RatesSnapshot? _currencyUnitsSource;
    private IReadOnlyList<UnitDef> _currencyUnits = Array.Empty<UnitDef>();

    public ConverterEngine(CurrencyService currency)
    {
        _currency = currency;
    }

    public CurrencyService Currency => _currency;

    public IReadOnlyList<UnitDef> Units(UnitCategory category) =>
        category == UnitCategory.Currency ? CurrencyUnits() : UnitCatalog.For(category);

    public UnitDef? Find(UnitCategory category, string? id) =>
        id == null ? null : Units(category).FirstOrDefault(u => u.Id == id);

    public static double Convert(double value, UnitDef from, UnitDef to) => to.FromBase(from.ToBase(value));

    /// <summary>Most useful target: the home currency (or USD from it), or the metric/imperial counterpart.</summary>
    public string? TargetFor(UnitCategory category, string fromId, string homeCurrency)
    {
        string? target;
        if (category == UnitCategory.Currency)
        {
            target = fromId != homeCurrency ? homeCurrency : homeCurrency == "USD" ? "EUR" : "USD";
        }
        else
        {
            target = UnitCatalog.Counterpart(fromId);
        }

        if (target != null && target != fromId && Find(category, target) != null)
        {
            return target;
        }

        return Units(category).FirstOrDefault(u => u.Id != fromId)?.Id;
    }

    /// <summary>Up to ~10 significant digits like Calculator; currencies with 2 decimals; scientific for extremes.</summary>
    public static string Format(double value, UnitCategory category)
    {
        if (!double.IsFinite(value))
        {
            return "—";
        }

        if (value == 0)
        {
            return "0";
        }

        var abs = Math.Abs(value);
        if (abs >= 1e15 || abs < 1e-7)
        {
            return value.ToString("0.#########E+0", CultureInfo.InvariantCulture);
        }

        if (category == UnitCategory.Currency && abs >= 0.01)
        {
            return value.ToString("#,0.00", CultureInfo.InvariantCulture);
        }

        var decimals = Math.Clamp(9 - (int)Math.Floor(Math.Log10(abs)), 0, 15);
        return Math.Round(value, decimals).ToString("#,0.###############", CultureInfo.InvariantCulture);
    }

    /// <summary>Rate lines ("1 USD = 3.3244 ILS"): up to 4 decimals; rates below 0.001 keep 4 significant digits.</summary>
    public static string FormatRate(double value)
    {
        if (!double.IsFinite(value))
        {
            return "—";
        }

        if (value == 0)
        {
            return "0";
        }

        var abs = Math.Abs(value);
        if (abs >= 1e15 || abs < 1e-7)
        {
            return value.ToString("0.###E+0", CultureInfo.InvariantCulture);
        }

        var decimals = abs >= 0.001 ? 4 : Math.Clamp(3 - (int)Math.Floor(Math.Log10(abs)), 4, 15);
        return Math.Round(value, decimals).ToString("#,0.###############", CultureInfo.InvariantCulture);
    }

    /// <summary>Plain number for the editable amount box (no thousands separators).</summary>
    public static string FormatInput(double value) =>
        double.IsFinite(value) ? value.ToString("0.###############", CultureInfo.InvariantCulture) : "1";

    private IReadOnlyList<UnitDef> CurrencyUnits()
    {
        var snapshot = _currency.Current;
        if (!ReferenceEquals(snapshot, _currencyUnitsSource))
        {
            _currencyUnitsSource = snapshot;
            _currencyUnits = snapshot == null
                ? Array.Empty<UnitDef>()
                : snapshot.Rates
                    .Where(r => r.Value > 0)
                    .Select(r => new UnitDef(UnitCategory.Currency, r.Key, CurrencyCatalog.NameOf(r.Key), r.Key, 1 / r.Value, 0, Array.Empty<string>()))
                    .OrderBy(u => u.Id, StringComparer.Ordinal)
                    .ToList();
        }

        return _currencyUnits;
    }
}
