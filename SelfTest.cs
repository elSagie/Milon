using System.IO;
using System.Text;
using System.Windows.Input;

namespace Milon;

/// <summary>
/// Run with: Milon.exe --selftest [--offline] [--snapshots &lt;folder&gt;]  (snapshots: PNGs of every popup style)
/// Results are printed to the console and written to %APPDATA%\Milon\selftest.log.
/// </summary>
internal static class SelfTest
{
    private const string SampleGoogleJson = """
        {"sentences":[{"trans":"שמח","orig":"happy","backend":10},{"translit":"sameach","src_translit":""}],
         "dict":[{"pos":"adjective","terms":["שמח","מאושר"],
                  "entry":[{"word":"שמח","reverse_translation":["happy","glad","joyful","cheerful"],"score":0.5},
                           {"word":"מאושר","reverse_translation":["happy","blissful"],"score":0.2}],
                  "base_form":"happy","pos_enum":3}],
         "src":"en",
         "synsets":[{"pos":"adjective","entry":[{"synonym":["cheerful","cheery","merry"],"definition_id":"a"},
                                               {"synonym":["fortunate","lucky"],"definition_id":"b"}],"base_form":"happy"}],
         "definitions":[{"pos":"adjective","entry":[{"gloss":"feeling or showing pleasure or contentment.","definition_id":"a",
                         "example":"Melissa came in looking <b>happy</b> and excited"}],"base_form":"happy"}]}
        """;

    private const string SampleDatamuseJson = """
        [{"word":"glad","score":100,"tags":["adj"]},{"word":"felicitous","score":50,"tags":["syn","adj"]},{"word":"x"}]
        """;

    /// <summary>Lays out every popup style off-screen with sample content (no network).</summary>
    private static IReadOnlyList<string> RenderPopups(string? snapshotFolder)
    {
        var rates = CurrencyService.ParseOpenErApi("""
            {"result":"success","time_last_update_unix":1765065601,
             "rates":{"USD":1,"ILS":3.7,"EUR":0.92,"GBP":0.8,"JPY":150.5,"CHF":0.88,"CAD":1.39,"AUD":1.53,"CNY":7.2,"INR":83.1,"MXN":17.2,"SEK":10.4,"NOK":10.6,"DKK":6.86,"PLN":4.0,"CZK":22.9,"HUF":355,"TRY":32,"BRL":5.0,"ZAR":18.3,"KRW":1330}}
            """);
        rates.FetchedUtc = DateTime.UtcNow; // fresh, so no download is started
        var currency = new CurrencyService(new System.Net.Http.HttpClient(), Path.Combine(Path.GetTempPath(), "milon-selftest-rates.json"))
        {
            Current = rates,
        };

        var settings = new AppSettings();
        using var http = new System.Net.Http.HttpClient();
        var popup = new PopupWindow(
            new TranslationService(http, () => 15), new ConverterEngine(currency), () => settings, () => { }, (_, _, _) => { }, null);
        try
        {
            return popup.RenderSnapshots(SampleTranslate(), SampleLongTranslate(), SampleThesaurus(), snapshotFolder);
        }
        finally
        {
            popup.ForceClose();
        }
    }

    private static LookupResult SampleTranslate()
    {
        var r = new LookupResult
        {
            Mode = LookupMode.Translate,
            Query = "happy",
            Source = Lang.English,
            Target = Lang.Hebrew,
            Translation = "שמח",
            Transliteration = "sameach",
            IsShortText = true,
            Dictionary = new[]
            {
                new DictionaryGroup("adjective", "happy", new[]
                {
                    new DictionaryTerm("שמח", new[] { "happy", "glad", "joyful", "cheerful" }, 0.5),
                    new DictionaryTerm("מאושר", new[] { "happy", "blissful" }, 0.2),
                    new DictionaryTerm("עליז", new[] { "cheerful", "merry", "jolly" }, 0.1),
                }),
            },
        };
        r.SourceSynonyms = new[] { new WordGroup("adjective", new[] { "cheerful", "glad", "joyful", "merry", "content", "delighted", "pleased" }) };
        r.TargetSynonymsFor = "שמח";
        r.TargetSynonyms = new[] { new WordGroup("adjective", new[] { "מאושר", "עליז", "שש", "צוהל", "מרוצה" }) };
        return r;
    }

    private static LookupResult SampleLongTranslate() => new()
    {
        Mode = LookupMode.Translate,
        Query = "שלום, מה שלומך היום? אני מקווה שהכול בסדר.",
        Source = Lang.Hebrew,
        Target = Lang.English,
        Translation = "Hello, how are you today? I hope everything is fine.",
        IsShortText = false,
    };

    private static LookupResult SampleThesaurus()
    {
        var r = new LookupResult
        {
            Mode = LookupMode.Thesaurus,
            Query = "happy",
            Source = Lang.English,
            Target = Lang.Hebrew,
            Translation = "שמח",
            IsShortText = true,
            Definitions = new[]
            {
                new DefinitionGroup("adjective", new[] { new DefinitionEntry("feeling or showing pleasure or contentment.", "Melissa came in looking happy and excited") }),
            },
            Dictionary = new[]
            {
                new DictionaryGroup("adjective", "happy", new[]
                {
                    new DictionaryTerm("שמח", Array.Empty<string>(), 0.5),
                    new DictionaryTerm("מאושר", Array.Empty<string>(), 0.2),
                }),
            },
        };
        r.SourceSynonyms = new[] { new WordGroup("adjective", new[] { "cheerful", "glad", "joyful", "merry", "content" }) };
        r.Antonyms = new[] { "sad", "unhappy", "miserable" };
        return r;
    }

    public static int Run(bool offline, string? snapshotFolder = null)
    {
        NativeMethods.AttachConsole(NativeMethods.ATTACH_PARENT_PROCESS);
        try
        {
            Console.OutputEncoding = Encoding.UTF8;
        }
        catch
        {
            // No console attached.
        }

        var log = new StringBuilder();
        var failures = 0;

        void Write(string line)
        {
            log.AppendLine(line);
            Console.WriteLine(line);
        }

        void Check(string name, bool ok, string? detail = null)
        {
            Write($"{(ok ? "PASS" : "FAIL")}  {name}{(detail == null ? "" : "  -> " + detail)}");
            if (!ok)
            {
                failures++;
            }
        }

        void Try(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Check(name, false, $"{ex.GetType().Name}: {ex.Message}");
            }
        }

        Write($"Milon {AppInfo.Version} self-test – {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

        Try("language detection", () =>
        {
            Check("detect Hebrew", LanguageDetector.Detect("שלום עולם") == Lang.Hebrew);
            Check("detect English", LanguageDetector.Detect("hello world") == Lang.English);
            Check("detect mixed (mostly Hebrew)", LanguageDetector.Detect("שלום עולם hi") == Lang.Hebrew);
            Check("detect no letters", LanguageDetector.Detect("123") == Lang.English);
        });

        Try("text cleanup", () =>
        {
            Check("clean whitespace/marks/punctuation", TextUtil.Clean("  \u200Fhello,\r\n   world! ") == "hello, world", TextUtil.Clean("  \u200Fhello,\r\n   world! "));
            Check("strip niqqud", TextUtil.StripNiqqud("שָׁלוֹם") == "שלום");
            Check("comparison key", TextUtil.ComparisonKey(" Happy ") == "happy");
            Check("short text", TextUtil.IsShort("good morning") && !TextUtil.IsShort("one two three four five"));
        });

        Try("hotkey parsing", () =>
        {
            Check("parse Ctrl+F10", HotkeyCombo.TryParse("Ctrl+F10", out var a) && a.Modifiers == ModifierKeys.Control && a.Key == Key.F10 && a.ToString() == "Ctrl+F10");
            Check("parse ctrl + shift + 5", HotkeyCombo.TryParse("ctrl + shift + 5", out var b) && b.ToString() == "Ctrl+Shift+5");
            Check("reject unknown key", !HotkeyCombo.TryParse("Ctrl+Foo", out _));
            Check("reject modifiers only", !HotkeyCombo.TryParse("Ctrl+Shift", out _));
            Check("F10 alone is safe", HotkeyCombo.TryParse("F10", out var c) && c.IsSafe);
            Check("A alone is unsafe", HotkeyCombo.TryParse("A", out var d) && !d.IsSafe);
        });

        Try("mouse trigger parsing", () =>
        {
            Check("parse Ctrl+RightClick", MouseTrigger.TryParse("Ctrl+RightClick", out var a)
                && a.Modifiers == ModifierKeys.Control && a.Button == MouseTriggerButton.Right && a.IsSafe);
            Check("plain RightClick is unsafe", MouseTrigger.TryParse("RightClick", out var b) && !b.IsSafe);
            Check("MiddleClick is safe", MouseTrigger.TryParse("MiddleClick", out var c) && c.IsSafe);
            Check("reject two buttons", !MouseTrigger.TryParse("Ctrl+RightClick+LeftClick", out _));
            Check("round-trip", MouseTrigger.TryParse("shift+ctrl+x2", out var d) && d.ToString() == "Ctrl+Shift+X2Click");
        });

        Try("settings JSON", () =>
        {
            var s = new AppSettings { TranslateHotkey = "Alt+F9", MouseTriggersEnabled = false, PopupFontSize = 16, Theme = "Dark" };
            var back = SettingsStore.Deserialize(SettingsStore.Serialize(s));
            Check("settings round-trip", back != null && back.TranslateHotkey == "Alt+F9" && !back.MouseTriggersEnabled
                && back.PopupFontSize == 16 && back.Theme == "Dark");
            Check("old settings default to System theme", SettingsStore.Deserialize("""{"TranslateHotkey":"Ctrl+F10"}""")?.Theme == "System");
        });

        Try("theme", () =>
        {
            Check("normalize theme names", ThemeHelper.Normalize("dark") == "Dark" && ThemeHelper.Normalize("LIGHT") == "Light"
                && ThemeHelper.Normalize("bogus") == "System" && ThemeHelper.Normalize(null) == "System");
            Check("forced themes", ThemeHelper.IsDark("Dark") && !ThemeHelper.IsDark("Light"));
            Write($"INFO  Windows app mode is currently {(ThemeHelper.WindowsAppsUseDarkMode() ? "dark" : "light")}");
        });

        Try("Google response parsing", () =>
        {
            var g = GoogleTranslateClient.Parse(SampleGoogleJson);
            Check("translation", g.Translation == "שמח", g.Translation);
            Check("transliteration", g.Transliteration == "sameach" && g.SourceTransliteration == null);
            Check("dictionary", g.Dictionary.Count == 1 && g.Dictionary[0].Terms.Count == 2
                && g.Dictionary[0].Terms[0].BackTranslations.Contains("glad"));
            Check("synsets", g.Synsets.Count == 1 && g.Synsets[0].Words.Count == 5);
            Check("definitions (tags stripped)", g.Definitions.Count == 1
                && g.Definitions[0].Entries[0].Example == "Melissa came in looking happy and excited");
            Check("multi-sentence", GoogleTranslateClient.Parse("""{"sentences":[{"trans":"Hello. "},{"trans":"How are you?"}]}""").Translation == "Hello. How are you?");
            Check("empty object", GoogleTranslateClient.Parse("{}").Translation == "");
            Check("URL uses iw for Hebrew", GoogleTranslateClient.BuildUrl("שלום", Lang.Hebrew, Lang.English).Contains("sl=iw&tl=en"));
        });

        Try("Datamuse parsing", () =>
        {
            var words = DatamuseClient.Parse(SampleDatamuseJson);
            Check("datamuse words", words.Count == 3 && words[0].PartOfSpeech == "adjective"
                && words[1].PartOfSpeech == "adjective" && words[2].PartOfSpeech == "");
        });

        Try("synonym builder", () =>
        {
            var builder = new SynonymBuilder("happy", 3);
            builder.Add("adjective", new[] { "glad", "Glad", "happy", "joyful", "merry", "jolly" });
            builder.Add("", new[] { "glad", "content" });
            var groups = builder.Build();
            Check("dedupe + cap + exclude query", groups.Count == 2
                && string.Join(",", groups[0].Words) == "glad,joyful,merry"
                && groups[1].PartOfSpeech == "other" && string.Join(",", groups[1].Words) == "content",
                string.Join(" | ", groups.Select(g => $"{g.PartOfSpeech}: {string.Join(",", g.Words)}")));
        });

        Try("quantity parsing", () =>
        {
            void Expect(string text, double value, UnitCategory? category, string? unit)
            {
                var q = QuantityParser.TryParse(text);
                Check($"parse \"{text}\"", q != null && Math.Abs(q.Value - value) < 1e-9 && q.Category == category && q.UnitId == unit,
                    q == null ? "no quantity" : $"{q.Value} {q.Category} {q.UnitId}");
            }

            Expect("$100", 100, UnitCategory.Currency, "USD");
            Expect("100$", 100, UnitCategory.Currency, "USD");
            Expect("₪ 1,250.50", 1250.5, UnitCategory.Currency, "ILS");
            Expect("50 ש\"ח", 50, UnitCategory.Currency, "ILS");
            Expect("50 ש״ח", 50, UnitCategory.Currency, "ILS");
            Expect("€3,5", 3.5, UnitCategory.Currency, "EUR");
            Expect("20 EUR", 20, UnitCategory.Currency, "EUR");
            Expect("$2.5M", 2.5e6, UnitCategory.Currency, "USD");
            Expect("5 km", 5, UnitCategory.Length, "km");
            Expect("5km", 5, UnitCategory.Length, "km");
            Expect("12 ק\"מ", 12, UnitCategory.Length, "km");
            Expect("6'", 6, UnitCategory.Length, "ft");
            Expect("72°F", 72, UnitCategory.Temperature, "f");
            Expect("-5 °C", -5, UnitCategory.Temperature, "c");
            Expect("3 fl oz", 3, UnitCategory.Volume, "floz");
            Expect("10 lbs.", 10, UnitCategory.WeightMass, "lb");
            Expect("2 קילו", 2, UnitCategory.WeightMass, "kg");
            Expect("16 GB", 16, UnitCategory.Data, "gbyte");
            Expect("100 Mb", 100, UnitCategory.Data, "mbit");
            Expect("120 km/h", 120, UnitCategory.Speed, "km_h");
            Expect("30 psi", 30, UnitCategory.Pressure, "psi");
            Expect("1,500", 1500, null, null);
            Expect("5k", 5000, null, null);
            Check("no quantity in words", QuantityParser.TryParse("hello world") == null);
            Check("sentence is not a quantity", QuantityParser.TryParse("I walked 5 km today") == null);
            Check("lowercase ISO code is a word", QuantityParser.TryParse("5 all") == null);

            var around = QuantityParser.Extract("It costs $1,200 per month", "1,200");
            Check("extract price around clicked number", around?.UnitId == "USD" && around.Value == 1200, around?.Text);
            var distance = QuantityParser.Extract("we walked 5 km today", "5");
            Check("extract distance around clicked number", distance?.UnitId == "km" && distance.Value == 5, distance?.Text);
            var inches = QuantityParser.Extract("put 5 in the box", "5");
            Check("'5 in the box' is not inches", inches != null && inches.UnitId == null, inches?.UnitId);
        });

        Try("unit conversion", () =>
        {
            double Conv(double value, string from, string to) =>
                ConverterEngine.Convert(value, UnitCatalog.Find(from)!, UnitCatalog.Find(to)!);

            Check("1 km = 0.621371 mi", Math.Abs(Conv(1, "km", "mi") - 0.621371192) < 1e-8);
            Check("100 °C = 212 °F", Math.Abs(Conv(100, "c", "f") - 212) < 1e-9);
            Check("32 °F = 273.15 K", Math.Abs(Conv(32, "f", "k") - 273.15) < 1e-9);
            Check("1 lb = 453.59237 g", Math.Abs(Conv(1, "lb", "g") - 453.59237) < 1e-9);
            Check("1 gal = 3.785411784 L", Math.Abs(Conv(1, "gal", "l") - 3.785411784) < 1e-12);
            Check("1 GB = 0.931322575 GiB", Math.Abs(Conv(1, "gbyte", "gibyte") - 0.9313225746) < 1e-9);
            Check("1 acre = 0.4046856422 ha", Math.Abs(Conv(1, "ac", "ha") - 0.40468564224) < 1e-12);
            Check("1 h = 60 min", Math.Abs(Conv(1, "h", "min") - 60) < 1e-12);
            Check("180° = π rad", Math.Abs(Conv(180, "deg", "rad") - Math.PI) < 1e-12);
            Check("13 Calculator categories", UnitCatalog.Categories.Count == 13
                && UnitCatalog.Categories.Skip(1).All(c => UnitCatalog.For(c).Count >= 3));
            Check("counterparts exist", UnitCatalog.All.All(u => UnitCatalog.Counterpart(u.Id) is not { } to || UnitCatalog.Find(to) != null));
            Check("format", ConverterEngine.Format(1234567.891, UnitCategory.Length) == "1,234,567.891"
                && ConverterEngine.Format(3.14159, UnitCategory.Currency) == "3.14"
                && ConverterEngine.Format(0.000000001, UnitCategory.Length) == "1E-9",
                $"{ConverterEngine.Format(1234567.891, UnitCategory.Length)} | {ConverterEngine.Format(3.14159, UnitCategory.Currency)} | {ConverterEngine.Format(0.000000001, UnitCategory.Length)}");
        });

        Try("currency", () =>
        {
            var er = CurrencyService.ParseOpenErApi("""
                {"result":"success","time_last_update_unix":1765065601,"base_code":"USD",
                 "rates":{"USD":1,"ILS":3.7,"EUR":0.9,"GBP":0.8,"FOK":6.6}}
                """);
            Check("parse ExchangeRate-API", er.Rates["ILS"] == 3.7 && er.Rates["EUR"] == 0.9 && !er.Rates.ContainsKey("FOK")
                && er.UpdatedUtc.Year >= 2025);
            var fa = CurrencyService.ParseCurrencyApi("""{"date":"2026-12-07","usd":{"ils":3.7,"eur":0.9,"btc":0.00001}}""");
            Check("parse currency-api", fa.Rates["ILS"] == 3.7 && !fa.Rates.ContainsKey("BTC") && fa.UpdatedUtc == new DateTime(2026, 12, 7));

            var service = new CurrencyService(new System.Net.Http.HttpClient(), Path.Combine(Path.GetTempPath(), "it-selftest-rates.json"))
            {
                Current = er,
            };
            var engine = new ConverterEngine(service);
            var ils = engine.Find(UnitCategory.Currency, "ILS");
            var usd = engine.Find(UnitCategory.Currency, "USD");
            var eur = engine.Find(UnitCategory.Currency, "EUR");
            Check("37 ILS = 10 USD", ils != null && usd != null && Math.Abs(ConverterEngine.Convert(37, ils, usd) - 10) < 1e-9);
            Check("9 EUR = 37 ILS", ils != null && eur != null && Math.Abs(ConverterEngine.Convert(9, eur, ils) - 37) < 1e-9);
            Check("USD -> home currency", engine.TargetFor(UnitCategory.Currency, "USD", "ILS") == "ILS"
                && engine.TargetFor(UnitCategory.Currency, "ILS", "ILS") == "USD");
            Check("currency names", CurrencyCatalog.NameOf("ILS").Length > 3 && CurrencyCatalog.All.Count > 100, CurrencyCatalog.NameOf("ILS"));
            Write($"INFO  Home currency from Windows region: {CurrencyCatalog.Home(null)}");
        });

        Try("popup styles", () =>
        {
            Check("default popup style is Bridge", new AppSettings().PopupStyle == "Bridge" && PopupStyles.Parse(null) == PopupStyle.Bridge);
            Check("parse popup style", PopupStyles.Parse("ticket") == PopupStyle.Ticket && PopupStyles.Parse("Dictionary") == PopupStyle.Dictionary
                && PopupStyles.Parse("bogus") == PopupStyle.Bridge && PopupStyles.Parse("2") == PopupStyle.Bridge);
            Check("old settings default to Bridge", SettingsStore.Deserialize("""{"Theme":"Dark"}""")?.PopupStyle == "Bridge");
        });

        Try("Hebrew glyphs", () =>
        {
            // Words with niqqud returned by Google that showed a box in 1.1 (yod after hiriq).
            const string sample = "אוֹרִיגִינָלִי רִאשׁוֹנִי מְקוֹרִי פְּרִימִיטִיבִי שָׁלוֹם";
            var fonts = Enum.GetValues<PopupStyle>()
                .SelectMany(style => new[] { Skin.Get(style, false) })
                .SelectMany(skin => new[] { (skin.Style + " Hebrew headword", skin.HebrewFont, skin.HeadWeight), (skin.Style + " UI", skin.UiFont, System.Windows.FontWeights.Normal), (skin.Style + " labels", skin.LabelFont, System.Windows.FontWeights.Normal) });
            foreach (var (name, family, weight) in fonts)
            {
                var missing = GlyphCheck.MissingGlyphs(sample, family, weight, System.Windows.FlowDirection.RightToLeft);
                Check($"no missing Hebrew glyphs: {name} ({family.Source}, {weight})", missing == 0, $"{missing} box(es)");
            }
        });

        Try("popup rendering", () =>
        {
            var rendered = RenderPopups(snapshotFolder);
            foreach (var line in rendered)
            {
                // "Bridge-light/translate: 520x413"
                var size = line[(line.LastIndexOf(' ') + 1)..].Split('x');
                var ok = double.TryParse(size[0], out var w) && double.TryParse(size[1], out var h) && w >= 519 && w <= 521 && h > 120 && h < 1400;
                Check($"render {line}", ok);
            }

            var expected = Enum.GetValues<PopupStyle>().Length * 2 * 5;
            Check($"rendered every style x 2 themes x 5 views ({expected})", rendered.Count == expected, rendered.Count.ToString());
            if (snapshotFolder != null)
            {
                Write($"INFO  Snapshots saved to {snapshotFolder}");
            }
        });

        if (!offline)
        {
            Write("--- online checks (exchange rates) ---");
            Try("online exchange rates", () =>
            {
                using var ratesHttp = HttpFactory.Create();
                var currency = new CurrencyService(ratesHttp);
                var ok = Task.Run(() => currency.RefreshAsync()).GetAwaiter().GetResult();
                var snapshot = currency.Current;
                Check("download exchange rates", ok && snapshot != null && snapshot.Rates.ContainsKey("ILS"),
                    snapshot == null
                        ? currency.LastError
                        : $"{snapshot.Source}, {snapshot.Rates.Count} currencies, updated {snapshot.UpdatedUtc:yyyy-MM-dd HH:mm} UTC, 1 USD = {snapshot.Rates.GetValueOrDefault("ILS")} ILS");
            });

            Write("--- online checks (Google Translate + Datamuse) ---");
            using var http = HttpFactory.Create();
            var service = new TranslationService(http, () => 15);

            void Online(string text, LookupMode mode, Func<LookupResult, bool> ok)
            {
                Try($"online {mode} '{text}'", () =>
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var r = service.LookupAsync(text, mode, cts.Token).GetAwaiter().GetResult();
                    var synonyms = string.Join("; ", r.SourceSynonyms.Select(g => $"{g.PartOfSpeech}: {string.Join(", ", g.Words.Take(6))}"));
                    var target = string.Join("; ", r.TargetSynonyms.Select(g => string.Join(", ", g.Words.Take(6))));
                    Check($"online {mode} '{text}'", ok(r),
                        $"{r.Source}->{r.Target} \"{r.Translation}\" | dict groups {r.Dictionary.Count} | syn [{synonyms}]"
                        + (r.TargetSynonymsFor == null ? "" : $" | syn of '{r.TargetSynonymsFor}' [{target}]")
                        + (r.Antonyms.Count == 0 ? "" : $" | ant [{string.Join(", ", r.Antonyms.Take(5))}]")
                        + (r.Notes.Count == 0 ? "" : $" | notes: {string.Join(" ", r.Notes)}"));
                });
            }

            Online("happy", LookupMode.Translate, r => r.Source == Lang.English && r.Translation.Any(TextUtil.IsHebrewLetter));
            Online("שמח", LookupMode.Translate, r => r.Source == Lang.Hebrew && r.Translation.Any(char.IsAsciiLetter));
            Online("Good morning, how are you today?", LookupMode.Translate, r => r.Translation.Any(TextUtil.IsHebrewLetter));
            Online("happy", LookupMode.Thesaurus, r => r.SourceSynonyms.Count > 0);
            Online("שמח", LookupMode.Thesaurus, r => r.SourceSynonyms.Count > 0);
        }

        Write(failures == 0 ? "ALL CHECKS PASSED" : $"{failures} CHECK(S) FAILED");

        try
        {
            Directory.CreateDirectory(AppPaths.DataFolder);
            File.WriteAllText(Path.Combine(AppPaths.DataFolder, "selftest.log"), log.ToString(), new UTF8Encoding(true));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Could not write selftest.log: {ex.Message}");
        }

        return failures == 0 ? 0 : 1;
    }
}
