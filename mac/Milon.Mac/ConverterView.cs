using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using Foundation;

namespace Milon.Mac;

/// <summary>The Convert tab: amount, category and units, like the Windows converter (currencies use the daily rates).</summary>
internal sealed class ConverterView : NSView
{
    public const double ViewHeight = 170;

    private readonly ConverterEngine _engine;
    private readonly Func<AppSettings> _settings;
    private readonly Action _saveSettings;
    private readonly NSPopUpButton _category;
    private readonly NSTextField _amount;
    private readonly NSPopUpButton _from;
    private readonly NSPopUpButton _to;
    private readonly NSTextField _result;
    private readonly NSTextField _info;
    private IReadOnlyList<UnitCategory> _categories = UnitCatalog.Categories;
    private IReadOnlyList<UnitDef> _units = Array.Empty<UnitDef>();

    public ConverterView(CGRect frame, ConverterEngine engine, Func<AppSettings> settings, Action saveSettings)
        : base(frame)
    {
        _engine = engine;
        _settings = settings;
        _saveSettings = saveSettings;
        var width = (double)frame.Width;

        _category = new NSPopUpButton(Ui.Rect(0, 0, width, 26), false);
        _amount = new NSTextField(Ui.Rect(0, 34, width, 26))
        {
            PlaceholderString = "1",
            ToolTip = L.T("Amount to convert. You can also type e.g. “5 km” or “$20” and press Enter."),
        };
        _from = new NSPopUpButton(Ui.Rect(0, 66, width / 2 - 18, 26), false);
        var swap = new NSButton(Ui.Rect(width / 2 - 14, 66, 28, 26)) { Title = "⇄", Bordered = false };
        _to = new NSPopUpButton(Ui.Rect(width / 2 + 18, 66, width / 2 - 18, 26), false);
        _result = new NSTextField(Ui.Rect(0, 100, width, 32))
        {
            Editable = false,
            Selectable = true,
            Bordered = false,
            DrawsBackground = false,
            Font = NSFont.BoldSystemFontOfSize(22)!,
        };
        _info = Ui.Label("", 11);
        _info.Frame = Ui.Rect(0, 138, width, 30);
        _info.TextColor = NSColor.SecondaryLabel;

        foreach (var view in new NSView[] { _category, _amount, _from, swap, _to, _result, _info })
        {
            AddSubview(view);
        }

        _category.AddItems(_categories.Select(c => c.DisplayName()).ToArray());
        _category.Activated += (_, _) => SelectCategory(_categories[(int)_category.IndexOfSelectedItem], null, null);
        _amount.Changed += (_, _) => Recalculate();
        _amount.Activated += (_, _) => ParseTypedQuantity();
        _from.Activated += (_, _) => UnitsChanged();
        _to.Activated += (_, _) => UnitsChanged();
        swap.Activated += (_, _) =>
        {
            var from = _from.IndexOfSelectedItem;
            _from.SelectItem(_to.IndexOfSelectedItem);
            _to.SelectItem(from);
            UnitsChanged();
        };
    }

    public override bool IsFlipped => true;

    public NSView FirstField => _amount;

    /// <summary>Starts from the looked-up text ("$25", "5 km"), or from the last used units.</summary>
    public void Load(string? text)
    {
        var quantity = QuantityParser.TryParse(text);
        _amount.StringValue = quantity != null ? ConverterEngine.FormatInput(quantity.Value) : "1";
        if (quantity?.Category is { } category && quantity.UnitId is { } unit)
        {
            SelectCategory(category, unit, null);
            return;
        }

        var last = Enum.TryParse<UnitCategory>(_settings().LastConvertCategory, out var c) ? c : UnitCategory.Currency;
        SelectCategory(last, null, null);
    }

    /// <summary>New exchange rates arrived: rebuild the currency list.</summary>
    public void OnRatesRefreshed()
    {
        if (CurrentCategory == UnitCategory.Currency)
        {
            SelectCategory(UnitCategory.Currency, SelectedUnit(_from)?.Id, SelectedUnit(_to)?.Id);
        }
    }

    private UnitCategory CurrentCategory =>
        _category.IndexOfSelectedItem is var i && i >= 0 && i < _categories.Count ? _categories[(int)i] : UnitCategory.Currency;

    private void SelectCategory(UnitCategory category, string? fromId, string? toId)
    {
        var settings = _settings();
        _category.SelectItem(Math.Max(0, IndexOf(_categories, category)));
        _units = _engine.Units(category);
        _from.RemoveAllItems();
        _to.RemoveAllItems();
        if (_units.Count == 0)
        {
            _result.StringValue = "";
            _info.StringValue = L.T("Exchange rates have not been downloaded yet. Check the internet connection and click “Update rates” below.");
            if (!_engine.Currency.IsRefreshing)
            {
                _ = _engine.Currency.RefreshAsync();
            }

            return;
        }

        var titles = _units.Select(u => u.ToString()).ToArray();
        _from.AddItems(titles);
        _to.AddItems(titles);

        var home = CurrencyCatalog.Home(settings.HomeCurrency);
        settings.LastUnits.TryGetValue(category.ToString(), out var last);
        var defaults = UnitCatalog.DefaultPair(category);
        fromId ??= last is { Length: 2 } ? last[0] : category == UnitCategory.Currency ? "USD" : defaults.From;
        toId ??= (last is { Length: 2 } && fromId == last[0] ? last[1] : null) ?? _engine.TargetFor(category, fromId, home) ?? defaults.To;

        _from.SelectItem(Math.Max(0, IndexOf(_units.Select(u => u.Id).ToList(), fromId)));
        _to.SelectItem(Math.Max(0, IndexOf(_units.Select(u => u.Id).ToList(), toId)));
        UnitsChanged();
    }

    private void UnitsChanged()
    {
        var settings = _settings();
        if (SelectedUnit(_from) is { } from && SelectedUnit(_to) is { } to)
        {
            settings.LastConvertCategory = CurrentCategory.ToString();
            settings.LastUnits[CurrentCategory.ToString()] = new[] { from.Id, to.Id };
            _saveSettings();
        }

        Recalculate();
    }

    private void ParseTypedQuantity()
    {
        if (QuantityParser.TryParse(_amount.StringValue) is { Category: { } category, UnitId: { } unit } quantity)
        {
            _amount.StringValue = ConverterEngine.FormatInput(quantity.Value);
            SelectCategory(category, unit, null);
        }
    }

    private void Recalculate()
    {
        if (SelectedUnit(_from) is not { } from || SelectedUnit(_to) is not { } to)
        {
            return;
        }

        if (!QuantityParser.TryParseNumber(_amount.StringValue, out var value))
        {
            _result.StringValue = "—";
            return;
        }

        var converted = ConverterEngine.Convert(value, from, to);
        _result.StringValue = $"{ConverterEngine.Format(converted, from.Category)} {to.ShortLabel}";
        _info.StringValue = from.Category == UnitCategory.Currency && _engine.Currency.Current is { } rates
            ? $"1 {from.Id} = {ConverterEngine.FormatRate(ConverterEngine.Convert(1, from, to))} {to.Id} · {rates.Source} · {rates.UpdatedUtc.ToLocalTime():g}"
            : $"{from.DisplayName} → {to.DisplayName}";
    }

    private UnitDef? SelectedUnit(NSPopUpButton popup) =>
        popup.IndexOfSelectedItem is var i && i >= 0 && i < _units.Count ? _units[(int)i] : null;

    private static int IndexOf<T>(IReadOnlyList<T> list, T item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (EqualityComparer<T>.Default.Equals(list[i], item))
            {
                return i;
            }
        }

        return -1;
    }
}
