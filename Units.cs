namespace Milon;

/// <summary>Converter categories, in the same order as Windows Calculator.</summary>
public enum UnitCategory
{
    Currency,
    Volume,
    Length,
    WeightMass,
    Temperature,
    Energy,
    Area,
    Speed,
    Time,
    Power,
    Data,
    Pressure,
    Angle,
}

public static class UnitCategoryExtensions
{
    public static string DisplayName(this UnitCategory category) => category switch
    {
        UnitCategory.Currency => L.T("Currency"),
        UnitCategory.Volume => L.T("Volume"),
        UnitCategory.Length => L.T("Length"),
        UnitCategory.WeightMass => L.T("Weight and Mass"),
        UnitCategory.Temperature => L.T("Temperature"),
        UnitCategory.Energy => L.T("Energy"),
        UnitCategory.Area => L.T("Area"),
        UnitCategory.Speed => L.T("Speed"),
        UnitCategory.Time => L.T("Time"),
        UnitCategory.Power => L.T("Power"),
        UnitCategory.Data => L.T("Data"),
        UnitCategory.Pressure => L.T("Pressure"),
        _ => L.T("Angle"),
    };
}

/// <summary>
/// One unit. Conversion goes through the category's base unit:
/// base = (value + Offset) * Factor and value = base / Factor - Offset.
/// Offset is only non-zero for temperatures.
/// </summary>
public sealed class UnitDef
{
    public UnitDef(UnitCategory category, string id, string name, string symbol, double factor, double offset, IReadOnlyList<string> aliases)
    {
        Category = category;
        Id = id;
        Name = name;
        Symbol = symbol;
        Factor = factor;
        Offset = offset;
        Aliases = aliases;
    }

    public UnitCategory Category { get; }
    public string Id { get; }
    public string Name { get; }
    public string Symbol { get; }
    public double Factor { get; }
    public double Offset { get; }
    public IReadOnlyList<string> Aliases { get; }

    /// <summary>Short label shown after numbers (symbol, currency code or name).</summary>
    public string ShortLabel => Symbol.Length > 0 ? Symbol : DisplayName;

    /// <summary>The name in the UI language (currency names come from Windows and stay in English).</summary>
    public string DisplayName => Category == UnitCategory.Currency ? Name : L.T(Name);

    public double ToBase(double value) => (value + Offset) * Factor;

    public double FromBase(double value) => value / Factor - Offset;

    // Combo boxes display this; currency codes come first so typing a code jumps to it.
    public override string ToString() => Category == UnitCategory.Currency ? $"{Id} – {Name}" : DisplayName;
}

/// <summary>The physical units of Windows Calculator's converters (currencies are loaded at runtime).</summary>
public static class UnitCatalog
{
    private static readonly Dictionary<UnitCategory, List<UnitDef>> ByCategory = new();
    private static readonly Dictionary<string, UnitDef> ById = new(StringComparer.Ordinal);

    // Metric ⇄ imperial (or otherwise most useful) counterpart for each unit.
    private static readonly Dictionary<string, string> Counterparts = new(StringComparer.Ordinal)
    {
        ["ml"] = "floz", ["cm3"] = "in3", ["l"] = "gal", ["m3"] = "ft3", ["tsp"] = "ml", ["tbsp"] = "ml",
        ["floz"] = "ml", ["cup"] = "ml", ["pt"] = "l", ["qt"] = "l", ["gal"] = "l", ["in3"] = "cm3",
        ["ft3"] = "m3", ["yd3"] = "m3", ["tsp_uk"] = "ml", ["tbsp_uk"] = "ml", ["floz_uk"] = "ml",
        ["pt_uk"] = "l", ["qt_uk"] = "l", ["gal_uk"] = "l",

        ["nm"] = "um", ["um"] = "mm", ["mm"] = "in", ["cm"] = "in", ["m"] = "ft", ["km"] = "mi",
        ["in"] = "cm", ["ft"] = "m", ["yd"] = "m", ["mi"] = "km", ["nmi"] = "km",

        ["ct"] = "g", ["mg"] = "g", ["cg"] = "g", ["dg"] = "g", ["g"] = "oz", ["dag"] = "g", ["hg"] = "g",
        ["kg"] = "lb", ["t"] = "ton_us", ["oz"] = "g", ["lb"] = "kg", ["st"] = "kg", ["ton_us"] = "t", ["ton_uk"] = "t",

        ["c"] = "f", ["f"] = "c", ["k"] = "c",

        ["ev"] = "j", ["j"] = "cal", ["kj"] = "kcal", ["cal"] = "j", ["kcal"] = "kj", ["ftlb"] = "j",
        ["btu"] = "kj", ["kwh"] = "kj",

        ["mm2"] = "in2", ["cm2"] = "in2", ["m2"] = "ft2", ["ha"] = "ac", ["km2"] = "mi2", ["in2"] = "cm2",
        ["ft2"] = "m2", ["yd2"] = "m2", ["ac"] = "ha", ["mi2"] = "km2",

        ["cm_s"] = "m_s", ["m_s"] = "km_h", ["km_h"] = "mph", ["ft_s"] = "m_s", ["mph"] = "km_h",
        ["kn"] = "km_h", ["mach"] = "km_h",

        ["us"] = "ms", ["ms"] = "s", ["s"] = "min", ["min"] = "h", ["h"] = "min", ["d"] = "h", ["wk"] = "d", ["yr"] = "d",

        ["w"] = "hp", ["kw"] = "hp", ["hp"] = "kw", ["ftlb_min"] = "w", ["btu_min"] = "w",

        ["bit"] = "byte", ["nibble"] = "bit", ["byte"] = "bit",

        ["atm"] = "kpa", ["bar"] = "psi", ["kpa"] = "psi", ["mmhg"] = "kpa", ["pa"] = "kpa", ["psi"] = "bar",

        ["deg"] = "rad", ["rad"] = "deg", ["grad"] = "deg",
    };

    private static readonly Dictionary<UnitCategory, (string From, string To)> Defaults = new()
    {
        [UnitCategory.Volume] = ("l", "gal"),
        [UnitCategory.Length] = ("km", "mi"),
        [UnitCategory.WeightMass] = ("kg", "lb"),
        [UnitCategory.Temperature] = ("c", "f"),
        [UnitCategory.Energy] = ("kcal", "kj"),
        [UnitCategory.Area] = ("m2", "ft2"),
        [UnitCategory.Speed] = ("km_h", "mph"),
        [UnitCategory.Time] = ("h", "min"),
        [UnitCategory.Power] = ("kw", "hp"),
        [UnitCategory.Data] = ("gbyte", "gibyte"),
        [UnitCategory.Pressure] = ("bar", "psi"),
        [UnitCategory.Angle] = ("deg", "rad"),
    };

    static UnitCatalog()
    {
        foreach (var category in Enum.GetValues<UnitCategory>())
        {
            ByCategory[category] = new List<UnitDef>();
        }

        BuildVolume();
        BuildLength();
        BuildWeight();
        BuildTemperature();
        BuildEnergy();
        BuildArea();
        BuildSpeed();
        BuildTime();
        BuildPower();
        BuildData();
        BuildPressure();
        BuildAngle();
    }

    public static IReadOnlyList<UnitCategory> Categories { get; } = Enum.GetValues<UnitCategory>();

    public static IEnumerable<UnitDef> All => ById.Values;

    public static IReadOnlyList<UnitDef> For(UnitCategory category) => ByCategory[category];

    public static UnitDef? Find(string? id) => id != null && ById.TryGetValue(id, out var unit) ? unit : null;

    public static string? Counterpart(string id) => Counterparts.TryGetValue(id, out var to) ? to : null;

    public static (string From, string To) DefaultPair(UnitCategory category) =>
        Defaults.TryGetValue(category, out var pair) ? pair : ("", "");

    private static void Add(UnitCategory category, string id, string name, string symbol, double factor, params string[] aliases) =>
        AddWithOffset(category, id, name, symbol, factor, 0, aliases);

    private static void AddWithOffset(UnitCategory category, string id, string name, string symbol, double factor, double offset, params string[] aliases)
    {
        var all = new List<string>(aliases.Length + 2) { name };
        if (symbol.Length > 0)
        {
            all.Add(symbol);
        }

        all.AddRange(aliases);
        var unit = new UnitDef(category, id, name, symbol, factor, offset, all);
        ByCategory[category].Add(unit);
        ById.Add(id, unit);
    }

    private static void BuildVolume()
    {
        const UnitCategory c = UnitCategory.Volume; // base: milliliter
        Add(c, "ml", "Milliliters", "mL", 1, "ml", "milliliter", "millilitre", "milliliters", "מ\"ל", "מיליליטר");
        Add(c, "cm3", "Cubic centimeters", "cm³", 1, "cm3", "cc", "cubic centimeter", "סמ\"ק");
        Add(c, "l", "Liters", "L", 1000, "l", "liter", "litre", "liters", "litres", "ltr", "ליטר", "ליטרים");
        Add(c, "m3", "Cubic meters", "m³", 1e6, "m3", "cubic meter", "cubic metre", "מ\"ק", "קוב");
        Add(c, "tsp", "Teaspoons (US)", "tsp", 4.92892159375, "teaspoon", "teaspoons", "כפית", "כפיות");
        Add(c, "tbsp", "Tablespoons (US)", "tbsp", 14.78676478125, "tablespoon", "tablespoons", "Tbsp", "כף", "כפות");
        Add(c, "floz", "Fluid ounces (US)", "fl oz", 29.5735295625, "floz", "fluid ounce", "fluid ounces");
        Add(c, "cup", "Cups (US)", "cup", 236.5882365, "cups", "כוס", "כוסות");
        Add(c, "pt", "Pints (US)", "pt", 473.176473, "pint", "pints");
        Add(c, "qt", "Quarts (US)", "qt", 946.352946, "quart", "quarts");
        Add(c, "gal", "Gallons (US)", "gal", 3785.411784, "gallon", "gallons", "גלון", "גלונים");
        Add(c, "in3", "Cubic inches", "in³", 16.387064, "in3", "cu in", "cubic inch", "cubic inches");
        Add(c, "ft3", "Cubic feet", "ft³", 28316.846592, "ft3", "cu ft", "cubic foot", "cubic feet");
        Add(c, "yd3", "Cubic yards", "yd³", 764554.857984, "yd3", "cu yd", "cubic yard", "cubic yards");
        Add(c, "tsp_uk", "Teaspoons (UK)", "", 5.91938802083333);
        Add(c, "tbsp_uk", "Tablespoons (UK)", "", 17.7581640625);
        Add(c, "floz_uk", "Fluid ounces (UK)", "", 28.4130625, "imperial fluid ounce");
        Add(c, "pt_uk", "Pints (UK)", "", 568.26125, "imperial pint");
        Add(c, "qt_uk", "Quarts (UK)", "", 1136.5225, "imperial quart");
        Add(c, "gal_uk", "Gallons (UK)", "", 4546.09, "imperial gallon", "imperial gallons");
    }

    private static void BuildLength()
    {
        const UnitCategory c = UnitCategory.Length; // base: meter
        Add(c, "nm", "Nanometers", "nm", 1e-9, "nanometer", "nanometre", "ננומטר");
        Add(c, "um", "Microns", "µm", 1e-6, "μm", "um", "micron", "micrometer", "micrometre", "מיקרון");
        Add(c, "mm", "Millimeters", "mm", 0.001, "millimeter", "millimetre", "מ\"מ", "מילימטר");
        Add(c, "cm", "Centimeters", "cm", 0.01, "centimeter", "centimetre", "ס\"מ", "סנטימטר", "סנטימטרים");
        Add(c, "m", "Meters", "m", 1, "meter", "metre", "meters", "metres", "מטר", "מטרים", "מ'");
        Add(c, "km", "Kilometers", "km", 1000, "kilometer", "kilometre", "kilometers", "kilometres", "ק\"מ", "קילומטר", "קילומטרים");
        Add(c, "in", "Inches", "in", 0.0254, "\"", "inch", "inches", "אינץ'", "אינץ");
        Add(c, "ft", "Feet", "ft", 0.3048, "'", "foot", "feet", "רגל", "רגליים");
        Add(c, "yd", "Yards", "yd", 0.9144, "yard", "yards", "יארד");
        Add(c, "mi", "Miles", "mi", 1609.344, "mile", "miles", "מייל", "מיילים");
        Add(c, "nmi", "Nautical miles", "nmi", 1852, "NM", "nautical mile", "nautical miles", "מייל ימי");
    }

    private static void BuildWeight()
    {
        const UnitCategory c = UnitCategory.WeightMass; // base: gram
        Add(c, "ct", "Carats", "ct", 0.2, "carat", "carats", "קראט");
        Add(c, "mg", "Milligrams", "mg", 0.001, "milligram", "milligrams", "מ\"ג", "מיליגרם");
        Add(c, "cg", "Centigrams", "cg", 0.01, "centigram", "centigrams");
        Add(c, "dg", "Decigrams", "dg", 0.1, "decigram", "decigrams");
        Add(c, "g", "Grams", "g", 1, "gram", "grams", "gr", "גרם", "ג'");
        Add(c, "dag", "Dekagrams", "dag", 10, "dekagram", "decagram");
        Add(c, "hg", "Hectograms", "hg", 100, "hectogram");
        Add(c, "kg", "Kilograms", "kg", 1000, "kilogram", "kilograms", "kilo", "kilos", "ק\"ג", "קילו", "קילוגרם");
        Add(c, "t", "Metric tonnes", "t", 1e6, "tonne", "tonnes", "metric ton", "טון");
        Add(c, "oz", "Ounces", "oz", 28.349523125, "ounce", "ounces", "אונקיה");
        Add(c, "lb", "Pounds", "lb", 453.59237, "lbs", "pound", "pounds", "ליברה", "ליברות");
        Add(c, "st", "Stone", "st", 6350.29318, "stone", "stones");
        Add(c, "ton_us", "Short tons (US)", "", 907184.74, "short ton", "short tons", "US ton");
        Add(c, "ton_uk", "Long tons (UK)", "", 1016046.9088, "long ton", "long tons", "UK ton");
    }

    private static void BuildTemperature()
    {
        const UnitCategory c = UnitCategory.Temperature; // base: Celsius
        AddWithOffset(c, "c", "Celsius", "°C", 1, 0, "℃", "C", "°", "deg C", "celsius", "צלזיוס", "מעלות");
        AddWithOffset(c, "f", "Fahrenheit", "°F", 5.0 / 9.0, -32, "℉", "F", "deg F", "fahrenheit", "פרנהייט");
        AddWithOffset(c, "k", "Kelvin", "K", 1, -273.15, "kelvin", "קלווין");
    }

    private static void BuildEnergy()
    {
        const UnitCategory c = UnitCategory.Energy; // base: joule
        Add(c, "ev", "Electron volts", "eV", 1.602176565e-19, "electron volt", "electronvolt");
        Add(c, "j", "Joules", "J", 1, "joule", "joules", "ג'אול");
        Add(c, "kj", "Kilojoules", "kJ", 1000, "kilojoule", "kilojoules", "KJ");
        Add(c, "cal", "Thermal calories", "cal", 4.184, "calorie (thermal)");
        Add(c, "kcal", "Food calories", "kcal", 4184, "Cal", "Kcal", "food calorie", "calories", "קלוריות", "קלוריה", "ק\"ק");
        Add(c, "ftlb", "Foot-pounds", "ft·lb", 1.3558179483314, "ft-lb", "ft lb", "ftlb", "foot-pound", "foot-pounds");
        Add(c, "btu", "British thermal units", "BTU", 1055.05585262, "Btu", "btu");
        Add(c, "kwh", "Kilowatt-hours", "kWh", 3600000, "kwh", "KWh", "kilowatt-hour", "kilowatt hours", "קוט\"ש");
    }

    private static void BuildArea()
    {
        const UnitCategory c = UnitCategory.Area; // base: square meter
        Add(c, "mm2", "Square millimeters", "mm²", 1e-6, "mm2", "sq mm");
        Add(c, "cm2", "Square centimeters", "cm²", 1e-4, "cm2", "sq cm", "סמ\"ר");
        Add(c, "m2", "Square meters", "m²", 1, "m2", "sq m", "sqm", "square meter", "square metre", "מ\"ר", "מטר רבוע", "מטרים רבועים");
        Add(c, "ha", "Hectares", "ha", 10000, "hectare", "hectares", "הקטר");
        Add(c, "km2", "Square kilometers", "km²", 1e6, "km2", "sq km", "קמ\"ר");
        Add(c, "in2", "Square inches", "in²", 0.00064516, "in2", "sq in", "square inch", "square inches");
        Add(c, "ft2", "Square feet", "ft²", 0.09290304, "ft2", "sq ft", "sqft", "square foot", "square feet");
        Add(c, "yd2", "Square yards", "yd²", 0.83612736, "yd2", "sq yd", "square yard", "square yards");
        Add(c, "ac", "Acres", "ac", 4046.8564224, "acre", "acres", "אקר");
        Add(c, "mi2", "Square miles", "mi²", 2589988.110336, "mi2", "sq mi", "square mile", "square miles");
    }

    private static void BuildSpeed()
    {
        const UnitCategory c = UnitCategory.Speed; // base: meter per second
        Add(c, "cm_s", "Centimeters per second", "cm/s", 0.01);
        Add(c, "m_s", "Meters per second", "m/s", 1, "mps", "מטר לשנייה");
        Add(c, "km_h", "Kilometers per hour", "km/h", 1 / 3.6, "kmh", "kph", "km/hr", "קמ\"ש");
        Add(c, "ft_s", "Feet per second", "ft/s", 0.3048, "fps");
        Add(c, "mph", "Miles per hour", "mph", 0.44704, "mi/h", "MPH", "מייל לשעה");
        Add(c, "kn", "Knots", "kn", 0.514444444444444, "kt", "kts", "knot", "knots", "קשר", "קשרים");
        Add(c, "mach", "Mach", "Mach", 340.3, "mach", "מאך");
    }

    private static void BuildTime()
    {
        const UnitCategory c = UnitCategory.Time; // base: second
        Add(c, "us", "Microseconds", "µs", 1e-6, "μs", "us", "microsecond", "microseconds");
        Add(c, "ms", "Milliseconds", "ms", 0.001, "millisecond", "milliseconds", "מילישנייה");
        Add(c, "s", "Seconds", "s", 1, "sec", "secs", "second", "seconds", "שנייה", "שניות");
        Add(c, "min", "Minutes", "min", 60, "mins", "minute", "minutes", "דקה", "דקות", "דק'");
        Add(c, "h", "Hours", "h", 3600, "hr", "hrs", "hour", "hours", "שעה", "שעות");
        Add(c, "d", "Days", "d", 86400, "day", "days", "יום", "ימים");
        Add(c, "wk", "Weeks", "wk", 604800, "week", "weeks", "שבוע", "שבועות");
        Add(c, "yr", "Years", "yr", 31536000, "year", "years", "yrs", "שנה", "שנים");
    }

    private static void BuildPower()
    {
        const UnitCategory c = UnitCategory.Power; // base: watt
        Add(c, "w", "Watts", "W", 1, "watt", "watts", "וואט");
        Add(c, "kw", "Kilowatts", "kW", 1000, "KW", "kilowatt", "kilowatts", "קילוואט");
        Add(c, "hp", "Horsepower (US)", "hp", 745.69987158227, "HP", "horsepower", "כ\"ס", "כוח סוס");
        Add(c, "ftlb_min", "Foot-pounds/minute", "ft·lb/min", 0.0225969658055233, "ft-lb/min");
        Add(c, "btu_min", "BTUs/minute", "BTU/min", 17.5842642103333, "Btu/min");
    }

    private static void BuildData()
    {
        const UnitCategory c = UnitCategory.Data; // base: bit
        Add(c, "bit", "Bits", "bit", 1, "bits", "b");
        Add(c, "nibble", "Nibble", "", 4, "nibbles");
        Add(c, "byte", "Bytes", "B", 8, "byte", "bytes", "בייט", "בתים");

        var prefixes = new[]
        {
            ("Kilo", "Kibi", "k", "K"), ("Mega", "Mebi", "M", "M"), ("Giga", "Gibi", "G", "G"), ("Tera", "Tebi", "T", "T"),
            ("Peta", "Pebi", "P", "P"), ("Exa", "Exbi", "E", "E"), ("Zetta", "Zebi", "Z", "Z"), ("Yotta", "Yobi", "Y", "Y"),
        };

        for (var i = 0; i < prefixes.Length; i++)
        {
            var (dec, bin, s, b) = prefixes[i];
            var id = s.ToLowerInvariant();
            var power = i + 1;
            var decimalBits = Math.Pow(1000, power);
            var binaryBits = Math.Pow(1024, power);

            Add(c, $"{id}bit", $"{dec}bits", $"{b}b", decimalBits, $"{s}bit", $"{b}bit", $"{dec.ToLowerInvariant()}bit", $"{dec.ToLowerInvariant()}bits");
            Add(c, $"{id}ibit", $"{bin}bits", $"{b}ib", binaryBits, $"{b}ibit", $"{bin.ToLowerInvariant()}bit", $"{bin.ToLowerInvariant()}bits");
            // Lowercase "gb", "mb"... are casually used for bytes.
            Add(c, $"{id}byte", $"{dec}bytes", $"{b}B", decimalBits * 8, $"{s}B", $"{s.ToLowerInvariant()}b", $"{dec.ToLowerInvariant()}byte", $"{dec.ToLowerInvariant()}bytes");
            Add(c, $"{id}ibyte", $"{bin}bytes", $"{b}iB", binaryBits * 8, $"{bin.ToLowerInvariant()}byte", $"{bin.ToLowerInvariant()}bytes");

            Counterparts[$"{id}bit"] = $"{id}byte";
            Counterparts[$"{id}ibit"] = $"{id}bit";
            Counterparts[$"{id}byte"] = $"{id}ibyte";
            Counterparts[$"{id}ibyte"] = $"{id}byte";
        }
    }

    private static void BuildPressure()
    {
        const UnitCategory c = UnitCategory.Pressure; // base: pascal
        Add(c, "atm", "Atmospheres", "atm", 101325, "atmosphere", "atmospheres", "אטמוספרה", "אטמוספרות");
        Add(c, "bar", "Bars", "bar", 100000, "bars", "בר");
        Add(c, "kpa", "Kilopascals", "kPa", 1000, "kpa", "KPa", "kilopascal", "kilopascals");
        Add(c, "mmhg", "Millimeters of mercury", "mmHg", 133.322387415, "mm Hg", "mmhg", "torr");
        Add(c, "pa", "Pascals", "Pa", 1, "pascal", "pascals");
        Add(c, "psi", "Pounds per square inch", "psi", 6894.75729316836, "PSI", "lb/in²", "lb/in2");
    }

    private static void BuildAngle()
    {
        const UnitCategory c = UnitCategory.Angle; // base: degree
        Add(c, "deg", "Degrees", "deg", 1, "degree", "degrees");
        Add(c, "rad", "Radians", "rad", 180 / Math.PI, "radian", "radians", "רדיאן", "רדיאנים");
        Add(c, "grad", "Gradians", "grad", 0.9, "gradian", "gradians", "gon");
    }
}
