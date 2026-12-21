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

    // freedictionaryapi.com responses, trimmed.
    private const string SampleWiktionaryHebrewJson = """
        {"word":"שמח","entries":[
          {"language":{"code":"he","name":"Hebrew"},"partOfSpeech":"adjective","pronunciations":[],
           "forms":[{"word":"שָׂמֵחַ","tags":["canonical"]},{"word":"saméakh","tags":["romanization"]}],
           "senses":[{"definition":"happy, glad, pleased","tags":[],"examples":[],"quotes":[],"synonyms":[],"antonyms":[],"subsenses":[]},
                     {"definition":"merry, joyous, cheerful","synonyms":["עליז"]}],"synonyms":[],"antonyms":[]},
          {"language":{"code":"he","name":"Hebrew"},"partOfSpeech":"verb",
           "forms":[{"word":"שָׂמַח","tags":["canonical"]},{"word":"samákh","tags":["romanization"]}],
           "senses":[{"definition":"(intransitive) to be happy, to rejoice"}]},
          {"language":{"code":"he","name":"Hebrew"},"partOfSpeech":"name","senses":[{"definition":"a male given name"}]}],
         "source":{"url":"https://en.wiktionary.org/wiki/שמח","license":{"name":"CC BY-SA 4.0","url":"https://creativecommons.org/licenses/by-sa/4.0"}}}
        """;

    private const string SampleWiktionaryEnglishJson = """
        {"word":"happy","entries":[{"language":{"code":"en","name":"English"},"partOfSpeech":"adjective",
          "senses":[{"definition":"Having a feeling arising from a consciousness of well-being or of enjoyment.","examples":["Music makes me feel happy."],
                     "synonyms":["cheerful","content","happy as a clam at high water"],
                     "translations":[{"language":{"code":"he","name":"Hebrew"},"word":"מאושר"},{"language":{"code":"he","name":"Hebrew"},"word":"שָׂמֵחַ"},
                                     {"language":{"code":"fr","name":"French"},"word":"heureux"}]},
                    {"definition":"Lucky.","synonyms":["fortunate"]}],
          "synonyms":["glad"],"antonyms":["sad"]}],
         "source":{"url":"https://en.wiktionary.org/wiki/happy"}}
        """;

    private const string SampleAzureDictionaryJson = """
        [{"normalizedSource":"happy","displaySource":"happy","translations":[
          {"normalizedTarget":"שמח","displayTarget":"שמח","posTag":"ADJ","confidence":0.6,"prefixWord":"",
           "backTranslations":[{"normalizedText":"happy","displayText":"happy","numExamples":5,"frequencyCount":100},
                               {"normalizedText":"glad","displayText":"glad","numExamples":2,"frequencyCount":20}]},
          {"normalizedTarget":"מאושר","displayTarget":"מאושר","posTag":"ADJ","confidence":0.3,"prefixWord":"",
           "backTranslations":[{"normalizedText":"happy","displayText":"happy","numExamples":1,"frequencyCount":10}]},
          {"normalizedTarget":"אושר","displayTarget":"אושר","posTag":"NOUN","confidence":0.1,"prefixWord":"","backTranslations":[]}]}]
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
            new TranslationService(http, () => settings), new ConverterEngine(currency), () => settings, () => { }, (_, _, _) => { }, null);
        try
        {
            return popup.RenderSnapshots(SampleTranslate(), SampleLongTranslate(), SampleThesaurus(), snapshotFolder);
        }
        finally
        {
            popup.ForceClose();
        }
    }

    /// <summary>A phrase in each full-support language, for the glyph check.</summary>
    private static readonly (string Code, string Sample)[] ScriptSamples =
    {
        ("en", "Hello world"), ("zh-CN", "你好世界，快乐的书"), ("hi", "नमस्ते दुनिया, खुश"), ("es", "¿Dónde está? Señor"),
        ("ar", "مرحبا بالعالم سعيد"), ("fr", "Ça va, l'été œuvre"), ("bn", "হ্যালো বিশ্ব খুশি"), ("pt", "Olá, ação não"),
        ("ru", "Привет мир, счастливый"), ("id", "Halo dunia, bahagia"), ("ur", "ہیلو دنیا خوش"), ("de", "Größe, glücklich"),
        ("ja", "こんにちは世界、幸せ"), ("mr", "नमस्कार जग, आनंदी"), ("te", "హలో ప్రపంచం సంతోషం"), ("tr", "Merhaba dünya, ğışİ"),
        ("ta", "வணக்கம் உலகம் மகிழ்ச்சி"), ("vi", "Xin chào thế giới, hạnh phúc"), ("ko", "안녕하세요 세계, 행복한"), ("it", "Città, felicità"),
        ("he", "שָׁלוֹם עוֹלָם, שָׂמֵחַ"),
    };

    /// <summary>Popups and the Settings window in some UI languages: right-to-left, long words, other scripts.</summary>
    private static IReadOnlyList<string> RenderLanguagePopups(string? snapshotFolder)
    {
        var lines = new List<string>();
        var rates = CurrencyService.ParseOpenErApi("""{"result":"success","time_last_update_unix":1765065601,"rates":{"USD":1,"ILS":3.7,"EUR":0.92}}""");
        rates.FetchedUtc = DateTime.UtcNow;
        var currency = new CurrencyService(new System.Net.Http.HttpClient(), Path.Combine(Path.GetTempPath(), "milon-selftest-rates.json")) { Current = rates };
        using var http = new System.Net.Http.HttpClient();
        try
        {
            foreach (var lang in L.Available)
            {
                var ui = lang.Code;
                var (my, other, sample) = ui switch
                {
                    "ar" => ("ar", "en", SampleArabic()),
                    "de" => ("de", "ja", SampleJapanese()),
                    "ja" => ("ja", "en", SampleJapanese()),
                    "hi" => ("hi", "he", SampleHindi()),
                    "en" => ("en", "he", SampleTranslate()),
                    _ => (ui, "en", SampleTranslate()),
                };
                L.Use(ui);
                var settings = new AppSettings { MyLanguage = my, OtherLanguage = other, UiLanguage = ui };
                var popup = new PopupWindow(
                    new TranslationService(http, () => settings), new ConverterEngine(currency), () => settings, () => { }, (_, _, _) => { }, null);
                try
                {
                    lines.AddRange(popup.RenderLanguageSnapshots($"ui-{ui}", sample, snapshotFolder));
                }
                finally
                {
                    popup.ForceClose();
                }

                var window = new SettingsWindow(settings, @"C:\Users\you\AppData\Roaming\Milon\settings.json", null);
                try
                {
                    var root = (System.Windows.FrameworkElement)window.Content;
                    // Like the real window; a VisualBrush would otherwise lay out the unparented root at infinite width.
                    root.Width = window.Width;
                    window.RemoveHeightLimit();
                    for (var page = 0; page < window.PageCount; page++)
                    {
                        window.SelectPage(page);
                        root.Measure(new System.Windows.Size(window.Width, double.PositiveInfinity));
                        root.Arrange(new System.Windows.Rect(0, 0, window.Width, root.DesiredSize.Height));
                        root.UpdateLayout();
                        var problems = LayoutCheck.OutOfBounds(root);
                        if (problems.Count > 0)
                        {
                            lines.Add($"LAYOUT ui-{ui}/settings-{page + 1}: {string.Join("; ", problems.Take(3))}");
                        }

                        if (snapshotFolder != null)
                        {
                            var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap(
                                (int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                            var visual = new System.Windows.Media.DrawingVisual();
                            using (var dc = visual.RenderOpen())
                            {
                                dc.DrawRectangle(System.Windows.Media.Brushes.White, null, new System.Windows.Rect(0, 0, root.ActualWidth, root.ActualHeight));
                                dc.DrawRectangle(new System.Windows.Media.VisualBrush(root), null, new System.Windows.Rect(0, 0, root.ActualWidth, root.ActualHeight));
                            }

                            bitmap.Render(visual);
                            var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
                            encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
                            Directory.CreateDirectory(snapshotFolder);
                            using var stream = File.Create(Path.Combine(snapshotFolder, $"ui-{ui}-settings-{page + 1}.png"));
                            encoder.Save(stream);
                        }

                        lines.Add($"ui-{ui}/settings-{page + 1}: {root.ActualWidth:0}x{root.ActualHeight:0}");
                    }
                }
                finally
                {
                    window.Close();
                }
            }
        }
        finally
        {
            L.Use("en");
        }

        return lines;
    }

    private static LookupResult SampleJapanese()
    {
        var r = new LookupResult
        {
            Mode = LookupMode.Translate,
            Query = "幸せ",
            Source = Lang.Japanese,
            Target = Lang.English,
            Translation = "happiness",
            SourceTransliteration = "Shiawase",
            IsShortText = true,
            Dictionary = new[] { new DictionaryGroup("noun", "幸せ", new[] { new DictionaryTerm("happiness", new[] { "幸せ", "幸福", "幸い" }, 0.5), new DictionaryTerm("good fortune", new[] { "幸運" }, 0.1) }) },
        };
        r.SourceSynonyms = new[] { new WordGroup("noun", new[] { "幸福", "幸い", "喜び" }) };
        r.Sources.Add(SourceNames.Google);
        return r;
    }

    private static LookupResult SampleArabic()
    {
        var r = new LookupResult
        {
            Mode = LookupMode.Translate,
            Query = "happy",
            Source = Lang.English,
            Target = Lang.Find("ar")!,
            Translation = "سعيد",
            TargetTransliteration = "saeid",
            IsShortText = true,
            Dictionary = new[] { new DictionaryGroup("adjective", "happy", new[] { new DictionaryTerm("سعيد", new[] { "happy", "glad" }, 0.5), new DictionaryTerm("مسرور", new[] { "pleased", "happy" }, 0.2) }) },
        };
        r.SourceSynonyms = new[] { new WordGroup("adjective", new[] { "cheerful", "glad", "joyful" }) };
        r.TargetSynonymsFor = "سعيد";
        r.TargetSynonyms = new[] { new WordGroup("adjective", new[] { "مسرور", "فرح", "مبتهج" }) };
        r.Sources.Add(SourceNames.Google);
        return r;
    }

    private static LookupResult SampleHindi()
    {
        var r = new LookupResult
        {
            Mode = LookupMode.Translate,
            Query = "खुश",
            Source = Lang.Find("hi")!,
            Target = Lang.Hebrew,
            Translation = "שמח",
            SourceTransliteration = "khush",
            IsShortText = true,
        };
        r.SourceSynonyms = new[] { new WordGroup("adjective", new[] { "प्रसन्न", "आनंदित", "प्रफुल्लित" }) };
        r.Sources.Add(SourceNames.Google);
        return r;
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
            TargetTransliteration = "sameach",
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
        r.Sources.Add(SourceNames.Google);
        r.TargetSynonymsFor = "שמח";
        r.TargetSynonyms = new[] { new WordGroup("adjective", new[] { "מאושר", "עליז", "שש", "צוהל", "מרוצה" }) };
        return r;
    }

    private static LookupResult SampleLongTranslate()
    {
        var r = new LookupResult
        {
            Mode = LookupMode.Translate,
            Query = "שלום, מה שלומך היום? אני מקווה שהכול בסדר.",
            Source = Lang.Hebrew,
            Target = Lang.English,
            Translation = "Hello, how are you today? I hope everything is fine.",
            IsShortText = false,
        };
        r.Sources.Add(SourceNames.MyMemory); // renders the "Translation source: …" footer line
        return r;
    }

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
            (Lang, Lang) Dir(string text, string my = "he", string other = "en") => DirectionResolver.Resolve(text, Lang.Find(my)!, Lang.Find(other)!);
            var he = Lang.Hebrew;
            var en = Lang.English;
            var auto = Lang.Auto;

            // Hebrew ⇄ English behaves as before 2.0.
            Check("detect Hebrew", Dir("שלום עולם") == (he, en));
            Check("detect English", Dir("hello world") == (en, he));
            Check("detect mixed (mostly Hebrew)", Dir("שלום עולם hi") == (he, en));
            Check("detect no letters", Dir("123") == (en, he));
            Check("English sentence stays English", Dir("the cat is on the table") == (en, he));

            // A third language goes to My language; known when only one language uses the script.
            Check("Japanese (kana)", Dir("こんにちは") == (Lang.Japanese, he));
            Check("Korean", Dir("안녕하세요") == (Lang.Find("ko")!, he));
            Check("Tamil", Dir("வணக்கம்") == (Lang.Find("ta")!, he));
            Check("Cyrillic is detected by Google", Dir("Привет, как дела?") == (auto, he));
            Check("Spanish text, Hebrew ⇄ English pair: detected by Google", Dir("¿Dónde está el baño?") == (auto, he));

            // Two languages with one script: small profiles decide, otherwise Google detects.
            Check("es/en: Spanish", Dir("¿Dónde está el baño?", "es", "en") == (Lang.Find("es")!, en));
            Check("es/en: English", Dir("Where is the bathroom?", "es", "en") == (en, Lang.Find("es")!));
            Check("es/en: ambiguous word", Dir("casa", "es", "en") == (auto, Lang.Find("es")!));
            Check("en/fr: French", Dir("c'est la vie et je ne sais pas", "en", "fr") == (Lang.Find("fr")!, en));
            Check("en/de: German", Dir("Das ist nicht gut für mich", "en", "de") == (Lang.Find("de")!, en));
            Check("hi/mr: Marathi", Dir("मी घरी आहे आणि", "hi", "mr") == (Lang.Find("mr")!, Lang.Find("hi")!));
            Check("hi/mr: Hindi", Dir("मैं घर पर हूँ और यह है", "hi", "mr") == (Lang.Find("hi")!, Lang.Find("mr")!));
            Check("ar/ur: Urdu", Dir("یہ میری کتاب ہے", "ar", "ur") == (Lang.Find("ur")!, Lang.Find("ar")!));
            Check("ar/ur: Arabic", Dir("هذا كتابي في المكتبة", "ar", "ur") == (Lang.Find("ar")!, Lang.Find("ur")!));
            Check("zh/ja: kana is Japanese", Dir("これは本です", "zh-CN", "ja") == (Lang.Japanese, Lang.Find("zh-CN")!));
            Check("zh/ja: simplified Chinese", Dir("这是我们的书", "zh-CN", "ja") == (Lang.Find("zh-CN")!, Lang.Japanese));

            Check("language codes", Lang.Find("iw") == he && Lang.Find("he-IL") == he && Lang.Find("zh-Hans")?.Code == "zh-CN"
                && Lang.Find("pt-BR")?.Code == "pt" && Lang.Find("nb")?.Code == "no" && Lang.Find("xx") == null && he.GoogleCode() == "iw");
            Check("21 fully supported languages", Lang.FullySupported.Count == 21 && Lang.All.Count > 120,
                $"{Lang.FullySupported.Count} of {Lang.All.Count}");
            Check("full-support languages have distinct scripts or profiles", Lang.FullySupported.All(l =>
                Lang.All.Count(o => o.Writes(l.Script)) == 1 || LanguageProfiles.Score(l.NativeName + " x", l.Code) >= 0));
            Check("script of every full-support native name", Lang.FullySupported.All(l => ScriptDetector.Dominant(l.NativeName) is { } s && l.Writes(s)),
                string.Join(", ", Lang.FullySupported.Where(l => ScriptDetector.Dominant(l.NativeName) is not { } s || !l.Writes(s)).Select(l => l.Code)));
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
            var s = new AppSettings { TranslateHotkey = "Alt+F9", MouseTriggersEnabled = false, PopupFontSize = 16, Theme = "Dark", UseOcrFallback = false };
            var back = SettingsStore.Deserialize(SettingsStore.Serialize(s));
            Check("settings round-trip", back != null && back.TranslateHotkey == "Alt+F9" && !back.MouseTriggersEnabled
                && back.PopupFontSize == 16 && back.Theme == "Dark" && !back.UseOcrFallback);
            Check("old settings default to System theme", SettingsStore.Deserialize("""{"TranslateHotkey":"Ctrl+F10"}""")?.Theme == "System");
            Check("old settings turn OCR on", SettingsStore.Deserialize("""{"TranslateHotkey":"Ctrl+F10"}""")?.UseOcrFallback == true);
        });

        Try("word at the cursor (OCR)", () =>
        {
            // Word boxes as OCR returns them: 10 px per character, 20 px high.
            IReadOnlyList<OcrWordBox> Line(int y, params string[] words)
            {
                var x = 100.0;
                var boxes = new List<OcrWordBox>();
                foreach (var w in words)
                {
                    boxes.Add(new OcrWordBox(w, new System.Windows.Rect(x, y, w.Length * 10, 20)));
                    x += w.Length * 10 + 8;
                }

                return boxes;
            }

            string? Pick(IReadOnlyList<OcrWordBox> line, double x, double y) =>
                OcrCapture.PickWord(new[] { line }, new System.Windows.Point(x, y));

            var sender = Line(50, "Temu", "<temu@orders.temu.com>", "Unsubscribe");
            Check("OCR: word under the cursor", Pick(sender, 115, 60) == "Temu", Pick(sender, 115, 60));
            Check("OCR: just beside a word", Pick(sender, 143, 60) == "Temu", Pick(sender, 143, 60));
            // "<temu@orders.temu.com>" starts at x=148; "orders" covers characters 6-11.
            Check("OCR: clicked part of an e-mail address", Pick(sender, 148 + 8.5 * 10, 60) == "orders", Pick(sender, 148 + 8.5 * 10, 60));
            Check("OCR: clicked part of a web address", Pick(Line(50, "shop.example.com/books/strangers"), 100 + 25 * 10, 60) == "strangers",
                Pick(Line(50, "shop.example.com/books/strangers"), 100 + 25 * 10, 60));
            Check("OCR: nothing far from the text", Pick(sender, 115, 120) == null && Pick(sender, 60, 60) == null);
            var price = Line(50, "Only", "$25", "today");
            Check("OCR: price keeps its currency", Pick(price, 100 + 48 + 15, 60) == "$25", Pick(price, 100 + 48 + 15, 60));
            var distance = Line(50, "about", "5", "km", "away");
            Check("OCR: number keeps its unit", Pick(distance, 100 + 58 + 5, 60) == "5 km", Pick(distance, 100 + 58 + 5, 60));
            Check("OCR: two lines, the one under the cursor",
                OcrCapture.PickWord(new[] { Line(20, "first", "line"), Line(50, "second", "line") }, new System.Windows.Point(110, 58)) == "second");
            // Hebrew read with English OCR comes back as look-alike digits, apostrophes and capitals.
            Check("OCR: misread script is rejected", Pick(Line(50, "D'11", "1171D", "D'NIW'J"), 110, 60) == null,
                Pick(Line(50, "D'11", "1171D", "D'NIW'J"), 110, 60));
            Check("OCR: a bare whole number isn't offered (Hebrew often reads as digits)", Pick(Line(50, "11910"), 120, 60) == null
                && Pick(Line(50, "1,250.50"), 120, 60) == "1,250.50");
            Check("OCR: hyphen-joined capital fragments are a misread", Pick(Line(50, "GS-LI"), 120, 60) == null
                && Pick(Line(50, "WELL-KNOWN"), 120, 60) == "WELL-KNOWN");
            Check("OCR: plausible words", OcrCapture.IsPlausibleWord("iPhone") && OcrCapture.IsPlausibleWord("don't")
                && OcrCapture.IsPlausibleWord("Über") && OcrCapture.IsPlausibleWord("NASA") && OcrCapture.IsPlausibleWord("Привет")
                && !OcrCapture.IsPlausibleWord("wOrDs") && !OcrCapture.IsPlausibleWord("a1b") && !OcrCapture.IsPlausibleWord("l"));

            var english = new[] { "en" };
            if (OcrCapture.EngineLanguage(english) is not { } ocrLanguage)
            {
                Write("SKIP  OCR of rendered text (no Windows OCR language is installed)");
                return;
            }

            System.Drawing.Bitmap Render(string text, System.Drawing.Color fore, System.Drawing.Color back, float pixels = 15)
            {
                var image = new System.Drawing.Bitmap(ScreenSnapshot.StripWidth, ScreenSnapshot.StripHeight);
                using var g = System.Drawing.Graphics.FromImage(image);
                g.Clear(back);
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                using var font = new System.Drawing.Font("Segoe UI", pixels, System.Drawing.GraphicsUnit.Pixel);
                using var brush = new System.Drawing.SolidBrush(fore);
                g.DrawString(text, font, brush, 20, 38);
                return image;
            }

            string Words(IReadOnlyList<IReadOnlyList<OcrWordBox>> lines) => string.Join(" ", lines.SelectMany(l => l).Select(w => w.Text));

            var light = OcrCapture.RecognizeForTest(Render("Strangers: a story of marriage", System.Drawing.Color.Black, System.Drawing.Color.White), english);
            Check($"OCR reads small UI text ({ocrLanguage})", Words(light.Lines).Contains("Strangers") && Words(light.Lines).Contains("marriage"),
                $"\"{Words(light.Lines)}\" in {light.Ms} ms (first use)");
            var dark = OcrCapture.RecognizeForTest(Render("Unsubscribe from these emails", System.Drawing.Color.Gainsboro, System.Drawing.Color.FromArgb(32, 33, 36), 14), english);
            Check("OCR reads light text on a dark page", Words(dark.Lines).Contains("Unsubscribe") && Words(dark.Lines).Contains("emails"),
                $"\"{Words(dark.Lines)}\" in {dark.Ms} ms");
            var story = light.Lines.SelectMany(l => l).FirstOrDefault(w => w.Text == "story");
            Check("OCR: picks the rendered word", story.Text != null && OcrCapture.PickWord(light.Lines,
                new System.Windows.Point(story.Bounds.X + story.Bounds.Width / 2, story.Bounds.Y + story.Bounds.Height / 2)) == "story");
            Check("OCR is fast enough to stay snappy (< 250 ms)", dark.Ms < 250, $"{dark.Ms} ms");

            // Windows has no Hebrew OCR; English OCR reads Hebrew (and Arabic, unless its OCR is installed) as look-alike letters.
            var offered = new List<string>();
            foreach (var sample in new[] { "זרים – סיפור נישואים", "הספר החדש של הסופרת", "שלום לכולם, מה שלומכם היום?", "מחיר מבצע לחברי מועדון", "مرحبا بكم في المتجر", "كتاب جديد للكاتبة" })
            {
                foreach (var px in new[] { 13f, 15f, 18f, 24f })
                {
                    var read = OcrCapture.RecognizeForTest(Render(sample, System.Drawing.Color.Black, System.Drawing.Color.White, px), english);
                    var picks = read.Lines.SelectMany(l => l).Select(w => OcrCapture.PickWord(read.Lines,
                        new System.Windows.Point(w.Bounds.X + w.Bounds.Width / 2, w.Bounds.Y + w.Bounds.Height / 2))).OfType<string>().ToList();
                    if (picks.Count > 0)
                    {
                        offered.Add($"{sample} @{px}px read \"{Words(read.Lines)}\" → {string.Join(", ", picks)}");
                    }
                }
            }

            Check("OCR: Hebrew/Arabic misread by English OCR isn't offered (24 samples)", offered.Count == 0,
                offered.Count == 0 ? null : string.Join(" | ", offered));

            var mixed = new List<string>();
            foreach (var sample in new[] { "Order #4521 from temu@orders.temu.com", "Save 20% on 5 km runs (members only)", "The well-known iPhone app", "Price: $1,250.50 per year" })
            {
                var read = OcrCapture.RecognizeForTest(Render(sample, System.Drawing.Color.Black, System.Drawing.Color.White, 15), english);
                if (!read.Lines.All(OcrCapture.LooksLikeText))
                {
                    mixed.Add(Words(read.Lines));
                }
            }

            Check("OCR: real English with numbers, addresses and brackets is accepted", mixed.Count == 0, string.Join(" | ", mixed));
        });

        Try("update check", () =>
        {
            var release = UpdateChecker.Parse("""{"tag_name":"v2.3","html_url":"https://github.com/elSagie/Milon/releases/tag/v2.3","draft":false,"prerelease":false}""");
            Check("parse latest release", release == new UpdateInfo("2.3", "https://github.com/elSagie/Milon/releases/tag/v2.3"), release?.ToString());
            Check("pre-releases and drafts are ignored", UpdateChecker.Parse("""{"tag_name":"v9.0","prerelease":true}""") == null
                && UpdateChecker.Parse("""{"tag_name":"v9.0","draft":true}""") == null);
            Check("odd tags are ignored", UpdateChecker.Parse("""{"tag_name":"nightly"}""") == null);
            Check("only GitHub links are opened", UpdateChecker.Parse("""{"tag_name":"2.3.1","html_url":"https://example.com/x"}""")
                == new UpdateInfo("2.3.1", UpdateChecker.ReleasesPage));
            Check("version comparison", UpdateChecker.IsNewer("2.10", "2.9") && UpdateChecker.IsNewer("v2.2.1", "2.2")
                && !UpdateChecker.IsNewer("2.2", "2.2.0") && !UpdateChecker.IsNewer("2.1", "2.2") && !UpdateChecker.IsNewer("x", "2.2"));
            var now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
            Check("checked at most once a day", UpdateChecker.IsDue(new AppSettings(), now)
                && !UpdateChecker.IsDue(new AppSettings { LastUpdateCheckUtc = now.AddHours(-23) }, now)
                && UpdateChecker.IsDue(new AppSettings { LastUpdateCheckUtc = now.AddHours(-25) }, now)
                && !UpdateChecker.IsDue(new AppSettings { CheckForUpdates = false }, now));
            var back = SettingsStore.Deserialize(SettingsStore.Serialize(new AppSettings { CheckForUpdates = false, LastUpdateCheckUtc = now, NotifiedUpdateVersion = "2.3" }))!;
            Check("update settings round-trip", !back.CheckForUpdates && back.LastUpdateCheckUtc == now && back.NotifiedUpdateVersion == "2.3");
            Check("old settings check for updates", SettingsStore.Deserialize("""{"TranslateHotkey":"Ctrl+F10"}""")!.CheckForUpdates);
            Check("unpackaged build", !AppPackage.IsPackaged && UpdateChecker.IsAvailable);
        });

        Try("language settings", () =>
        {
            var legacy = SettingsStore.Deserialize("""{"TranslateHotkey":"Ctrl+F10"}""")!;
            Check("settings from 1.x: Hebrew ⇄ English, English UI", legacy.My == Lang.Hebrew && legacy.Other == Lang.English && legacy.UiCode == "en");
            var fresh = AppSettings.CreateNew();
            Check("new install: My language from Windows, UI follows it", fresh.UiLanguage == "" && fresh.My != fresh.Other && fresh.UiCode == fresh.My.Code,
                $"{fresh.My.Code} → {fresh.Other.Code}");
            var s = new AppSettings { MyLanguage = "es", OtherLanguage = "ja", UiLanguage = "" };
            var back = SettingsStore.Deserialize(SettingsStore.Serialize(s))!;
            Check("language round-trip", back.My.Code == "es" && back.Other == Lang.Japanese && back.UiCode == "es");
            Check("same or unknown languages are fixed", new AppSettings { MyLanguage = "en", OtherLanguage = "en" }.Other == Lang.Hebrew
                && new AppSettings { MyLanguage = "xx" }.My == Lang.Hebrew);
        });

        Try("long text limits", () =>
        {
            var chinese = TextUtil.Clean(new string('书', 1400));
            Check("Chinese text fits Google's URL", Uri.EscapeDataString(chinese).Length <= TextUtil.MaxEncodedChars && chinese.Length >= 900,
                $"{chinese.Length} chars, {Uri.EscapeDataString(chinese).Length} encoded");
            var hebrew = TextUtil.Clean(new string('ש', 1400));
            Check("Hebrew limit unchanged", hebrew.Length == 1400);
            Check("Chinese sentence isn't short (no spaces)", TextUtil.IsShort("书") && !TextUtil.IsShort("我今天在图书馆里读了一本书"));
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
            var misspelled = GoogleTranslateClient.Parse("""
                {"sentences":[{"trans":"תחבורה","orig":"transportassion"},{"translit":"tachbora"}],"src":"en",
                 "spell":{"spell_html_res":"<b><i>transportation</i></b>","spell_res":"transportation","correction_type":[1]}}
                """);
            Check("spelling suggestion", misspelled.SpellingSuggestion == "transportation" && misspelled.Translation == "תחבורה",
                misspelled.SpellingSuggestion);
            Check("no spelling suggestion for a correct word",
                GoogleTranslateClient.Parse("""{"sentences":[{"trans":"הֶכֵּרוּת"}],"spell":{}}""").SpellingSuggestion == null);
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

        Try("Wiktionary parsing", () =>
        {
            var he = FreeDictionaryClient.Parse(SampleWiktionaryHebrewJson, Lang.Hebrew, out var noLemma);
            Check("Hebrew: English glosses are the translation", he != null && he.Translation == "happy" && noLemma == null, he?.Translation);
            Check("Hebrew: glosses by part of speech, names skipped", he != null && he.Dictionary.Count == 2
                && string.Join(",", he.Dictionary[0].Terms.Select(t => t.Word)) == "happy,glad,pleased,merry,joyous,cheerful"
                && string.Join(",", he.Dictionary[1].Terms.Select(t => t.Word)) == "to be happy,to rejoice",
                he == null ? null : string.Join(" | ", he.Dictionary.Select(g => $"{g.PartOfSpeech}: {string.Join(",", g.Terms.Select(t => t.Word))}")));
            Check("Hebrew: romanization, synonyms, source", he != null && he.SourceTransliteration == "saméakh"
                && he.Synsets.Count == 1 && he.Synsets[0].Words[0] == "עליז"
                && he.SourceUrl == "https://en.wiktionary.org/wiki/שמח" && he.Providers.SequenceEqual(new[] { SourceNames.Wiktionary }));

            var en = FreeDictionaryClient.Parse(SampleWiktionaryEnglishJson, Lang.English, out _);
            Check("English: Hebrew translations only", en != null && en.Translation == "מאושר" && en.Dictionary.Count == 1
                && en.Dictionary[0].Terms.Count == 2 && en.Dictionary[0].Terms[0].BackTranslations[0].StartsWith("Having a feeling"),
                en == null ? null : string.Join(",", en.Dictionary.SelectMany(g => g.Terms).Select(t => t.Word)));
            Check("English: synonyms without long idioms", en != null
                && string.Join(",", en.Synsets.SelectMany(g => g.Words)) == "cheerful,content,fortunate,glad",
                en == null ? null : string.Join(",", en.Synsets.SelectMany(g => g.Words)));
            Check("English: definitions with examples", en != null && en.Definitions.Count == 1 && en.Definitions[0].Entries.Count == 2
                && en.Definitions[0].Entries[0].Example == "Music makes me feel happy.");
            Check("no entries", FreeDictionaryClient.Parse("""{"word":"xyz","entries":[],"source":{"url":"https://en.wiktionary.org"}}""", Lang.Hebrew, out _) == null);

            string Glosses(string definition, out string? lemma)
            {
                var list = new List<string>();
                lemma = FreeDictionaryClient.ExtractGlosses(definition, list);
                return string.Join(",", list);
            }

            Check("gloss: tags removed", Glosses("(uncountable, formal) well-being, welfare", out var l1) == "well-being,welfare" && l1 == null);
            Check("gloss: inflected form", Glosses("First-person singular past (suffix conjugation) of הָלַךְ (halákh): (I) went, was going, etc.", out var l2) == "went,was going"
                && l2 == "הלך", $"{Glosses("First-person singular past (suffix conjugation) of הָלַךְ (halákh): (I) went, was going, etc.", out _)} / {l2}");
            Check("gloss: form-of gives the base word", Glosses("to-infinitive of הָלַךְ (halákh).", out var l3) == "" && l3 == "הלך");
            Check("gloss: quoted meaning", Glosses("defective spelling of סיפר (“to tell”).", out var l4) == "to tell" && l4 == "סיפר");
            Check("URL", FreeDictionaryClient.BuildUrl("happy", Lang.English) == "https://freedictionaryapi.com/api/v1/entries/en/happy?translations=true"
                && FreeDictionaryClient.BuildUrl("שמח", Lang.Hebrew).StartsWith("https://freedictionaryapi.com/api/v1/entries/he/%D7%A9")
                && FreeDictionaryClient.BuildUrl("书", Lang.Find("zh-CN")!).StartsWith("https://freedictionaryapi.com/api/v1/entries/zh/"));

            // Other languages work like Hebrew: English glosses, form-of lemmas.
            var es = Lang.Find("es")!;
            var feliz = FreeDictionaryClient.Parse("""
                {"word":"feliz","entries":[{"language":{"code":"es","name":"Spanish"},"partOfSpeech":"adjective",
                  "senses":[{"definition":"happy, glad"},{"definition":"lucky"}]}],"source":{"url":"https://en.wiktionary.org/wiki/feliz"}}
                """, es, out var noFelizLemma);
            Check("Spanish: English glosses are the translation", feliz?.Translation == "happy" && noFelizLemma == null
                && string.Join(",", feliz.Dictionary[0].Terms.Select(t => t.Word)) == "happy,glad,lucky", feliz?.Translation);
            var casas = FreeDictionaryClient.Parse("""
                {"word":"casas","entries":[{"language":{"code":"es"},"partOfSpeech":"noun","senses":[{"definition":"plural of casa"}]}]}
                """, es, out var casaLemma);
            Check("Spanish: plural gives the base word", casaLemma == "casa" && casas?.Translation == "", casaLemma);
            string ForeignGlosses(string definition, Lang lang, out string? lemma)
            {
                var list = new List<string>();
                lemma = FreeDictionaryClient.ExtractGlosses(definition, list, lang);
                return string.Join(",", list);
            }

            Check("gloss: 'a type of bird' is a meaning, not a form", ForeignGlosses("a type of bird", es, out var l5) == "a type of bird" && l5 == null);
            Check("gloss: Russian form-of", ForeignGlosses("genitive singular of дом", Lang.Find("ru")!, out var l6) == "" && l6 == "дом", l6);
            var fr = FreeDictionaryClient.Parse(SampleWiktionaryEnglishJson, Lang.English, out _, Lang.Find("fr"));
            Check("English: translations into the target language", fr?.Translation == "heureux" && fr.Dictionary[0].Terms.Count == 1, fr?.Translation);
        });

        Try("Azure language support", () =>
        {
            Check("dictionary only with English", AzureTranslatorClient.HasDictionary(Lang.English, Lang.Hebrew)
                && AzureTranslatorClient.HasDictionary(Lang.Find("zh-CN")!, Lang.English)
                && !AzureTranslatorClient.HasDictionary(Lang.Find("es")!, Lang.Hebrew)
                && !AzureTranslatorClient.HasDictionary(Lang.Auto, Lang.English));
            Check("Azure codes", Lang.Find("zh-CN")!.AzureId == "zh-Hans" && Lang.Hebrew.AzureId == "he" && Lang.Find("no")!.AzureId == "nb");
            Check("detected language", AzureTranslatorClient.ParseDetectedLanguage("""[{"detectedLanguage":{"language":"es","score":1.0},"translations":[{"text":"שמח","to":"he"}]}]""") == "es");
        });

        Try("MyMemory parsing", () =>
        {
            Check("translation, added period removed", MyMemoryClient.Parse("""{"responseData":{"translatedText":"Happy.","match":0.99},"quotaFinished":false,"responseStatus":200}""", "שמח") == "Happy");
            Check("period kept for sentences", MyMemoryClient.Parse("""{"responseData":{"translatedText":"I am here."},"responseStatus":200}""", "אני כאן.") == "I am here.");
            Check("HTML entities decoded", MyMemoryClient.Parse("""{"responseData":{"translatedText":"it&#39;s fine"},"responseStatus":"200"}""", "x") == "it's fine");
            Check("detected language (auto-detect)", MyMemoryClient.ParseDetectedLanguage("""{"responseData":{"translatedText":"מאושר","detectedLanguage":"ru"},"responseStatus":200}""") == "ru"
                && MyMemoryClient.BuildUrl("x", Lang.Auto, Lang.Hebrew, null).Contains("langpair=Autodetect|he"));

            var quota = false;
            try
            {
                MyMemoryClient.Parse("""{"responseData":{"translatedText":"MYMEMORY WARNING: YOU USED ALL AVAILABLE FREE TRANSLATIONS FOR TODAY."},"quotaFinished":true,"responseStatus":429}""", "x");
            }
            catch (RateLimitedException)
            {
                quota = true;
            }

            Check("used-up quota is a rate limit", quota);

            var bad = false;
            try
            {
                MyMemoryClient.Parse("""{"responseData":{"translatedText":"x"},"responseStatus":"403","responseDetails":"INVALID LANGUAGE PAIR"}""", "x");
            }
            catch (TranslationException ex) when (ex is not RateLimitedException)
            {
                bad = ex.Message.Contains("INVALID LANGUAGE PAIR");
            }

            Check("error status", bad);

            var longText = string.Concat(Enumerable.Repeat("זהו משפט ארוך בעברית שצריך לפצל לחלקים. ", 30)).Trim();
            var chunks = MyMemoryClient.Chunk(longText);
            Check("long text split at sentences under 500 bytes", chunks.Count > 1
                && chunks.All(c => Encoding.UTF8.GetByteCount(c) <= 480 && c.EndsWith('.'))
                && string.Join(" ", chunks) == longText, $"{chunks.Count} chunks");
            Check("short text is one chunk", MyMemoryClient.Chunk("hello").Count == 1);
            Check("URL", MyMemoryClient.BuildUrl("hi", Lang.English, Lang.Hebrew, " me@example.com ") == "https://api.mymemory.translated.net/get?q=hi&langpair=en|he&de=me%40example.com");
        });

        Try("Azure Translator parsing", () =>
        {
            Check("translation", AzureTranslatorClient.ParseTranslation("""[{"translations":[{"text":"שמח","to":"he"}]}]""") == "שמח");
            var groups = AzureTranslatorClient.ParseDictionary(SampleAzureDictionaryJson);
            Check("dictionary by part of speech", groups.Count == 2 && groups[0].PartOfSpeech == "adjective" && groups[0].Terms.Count == 2
                && groups[0].Terms[0].BackTranslations.Contains("glad") && groups[1].PartOfSpeech == "noun" && groups[0].BaseForm == "happy",
                string.Join(" | ", groups.Select(g => $"{g.PartOfSpeech}: {string.Join(",", g.Terms.Select(t => t.Word))}")));
        });

        Try("lookup cache", () =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"milon-selftest-cache-{Guid.NewGuid():N}.json");
            var cache = new LookupCache(path, capacity: 10);
            try
            {
                var lookup = FreeDictionaryClient.Parse(SampleWiktionaryHebrewJson, Lang.Hebrew, out _)!;
                cache.Set("k", lookup);
                cache.Set("expired", lookup, TimeSpan.Zero);
                Check("hit / expired miss", cache.TryGet("k", out var hit) && hit.Translation == "happy" && !cache.TryGet("expired", out _));
                cache.Flush();

                var reloaded = new LookupCache(path);
                Check("saved and reloaded", reloaded.TryGet("k", out var back) && back.Translation == "happy"
                    && back.Dictionary.Count == 2 && back.Dictionary[0].Terms.Count == 6 && back.SourceTransliteration == "saméakh"
                    && back.Providers.SequenceEqual(new[] { SourceNames.Wiktionary }) && !reloaded.TryGet("expired", out _));

                for (var i = 0; i < 30; i++)
                {
                    cache.Set($"n{i}", lookup);
                }

                Check("least recently used entries dropped", cache.Count <= 10 && cache.TryGet("n29", out _) && !cache.TryGet("n0", out _), cache.Count.ToString());
            }
            finally
            {
                cache.Flush(); // so the delayed save has nothing left to write
                File.Delete(path);
            }
        });

        Try("source settings", () =>
        {
            var s = new AppSettings { AzureTranslatorKey = "secret-key-123", AzureTranslatorRegion = "westeurope", TranslationProvider = "azure" };
            var json = SettingsStore.Serialize(s);
            var back = SettingsStore.Deserialize(json);
            Check("Azure key stored encrypted", !json.Contains("secret-key-123") && back?.AzureTranslatorKey == "secret-key-123" && back.HasAzureKey);
            Check("provider normalized", back?.TranslationProvider == TranslationProviders.Azure
                && SettingsStore.Deserialize("""{"TranslationProvider":"bogus"}""")?.TranslationProvider == TranslationProviders.Google);
            Check("old settings: Google, no key", SettingsStore.Deserialize("""{"Theme":"Dark"}""") is { TranslationProvider: "Google", HasAzureKey: false, MyMemoryEmail: "" });
            Check("undecryptable key is empty", SecretProtector.Unprotect("bm90LWVuY3J5cHRlZA==") == "" && SecretProtector.Protect("  ") == "");
        });

        Try("fallback when Google limits requests", () =>
        {
            var googleCalls = 0;
            var myMemoryCalls = 0;
            var backupsDown = false;
            using var handler = new FakeHandler(request =>
            {
                var url = request.RequestUri!.AbsoluteUri;
                if (url.Contains("translate.googleapis.com"))
                {
                    Interlocked.Increment(ref googleCalls);
                    return (System.Net.HttpStatusCode.TooManyRequests, "");
                }

                if (backupsDown)
                {
                    return (System.Net.HttpStatusCode.ServiceUnavailable, "");
                }

                if (url.Contains("freedictionaryapi.com"))
                {
                    return url.Contains("/entries/he/") ? (System.Net.HttpStatusCode.OK, SampleWiktionaryHebrewJson)
                        : url.Contains("/entries/en/happy") ? (System.Net.HttpStatusCode.OK, SampleWiktionaryEnglishJson)
                        : (System.Net.HttpStatusCode.NotFound, """{"error":"not found"}""");
                }

                if (url.Contains("mymemory"))
                {
                    Interlocked.Increment(ref myMemoryCalls);
                    return (System.Net.HttpStatusCode.OK, """{"responseData":{"translatedText":"שמח"},"quotaFinished":false,"responseStatus":200}""");
                }

                return (System.Net.HttpStatusCode.OK, "[]"); // Datamuse
            });
            using var fakeHttp = new System.Net.Http.HttpClient(handler);
            var service = new TranslationService(fakeHttp, () => new AppSettings());

            var he = service.LookupAsync("שמח", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("Hebrew word translated by Wiktionary", he.Translation == "happy" && he.Sources.Contains(SourceNames.Wiktionary)
                && !he.Sources.Contains(SourceNames.Google) && he.WiktionaryUrl != null && he.SourceTransliteration == "saméakh",
                $"\"{he.Translation}\" via {string.Join(", ", he.Sources)}");
            Check("no rate-limit note (the footer names the source)", !he.Notes.Any(n => n.Contains("limiting requests")), string.Join(" ", he.Notes));
            Check("Google cools down after refusing", service.GoogleCoolingDown && googleCalls == 1, $"{googleCalls} Google call(s)");
            Check("synonyms of the translation from Wiktionary", he.TargetSynonymsFor == "happy"
                && he.TargetSynonyms.SelectMany(g => g.Words).Contains("cheerful"), string.Join(",", he.TargetSynonyms.SelectMany(g => g.Words)));

            var en = service.LookupAsync("happy", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("English word: MyMemory translation + Wiktionary dictionary", en.Translation == "שמח"
                && en.Sources.SequenceEqual(new[] { SourceNames.Wiktionary, SourceNames.MyMemory }) && en.Dictionary.Count == 1
                && en.Definitions.Count == 1, $"\"{en.Translation}\" via {string.Join(", ", en.Sources)}");
            Check("Google skipped during the cool-down", googleCalls == 1, $"{googleCalls} Google call(s)");

            var calls = myMemoryCalls;
            service.LookupAsync("happy", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("repeated lookup comes from the cache", myMemoryCalls == calls);

            backupsDown = true;
            string? error = null;
            try
            {
                service.LookupAsync("good morning to you", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            }
            catch (RateLimitedException ex)
            {
                error = ex.Message;
            }

            Check("clear error when every source fails", error != null && error.Contains("backup sources"), error);
        });

        Try("spelling when Google doesn't answer", () =>
        {
            using var handler = new FakeHandler(request =>
            {
                var url = request.RequestUri!.AbsoluteUri;
                return url.Contains("translate.googleapis.com") ? (System.Net.HttpStatusCode.TooManyRequests, "")
                    : url.Contains("/translate?") ? (System.Net.HttpStatusCode.OK, """[{"translations":[{"text":"אקווינטנס","to":"he"}]}]""")
                    : (System.Net.HttpStatusCode.OK, "[]");
            });
            using var fakeHttp = new System.Net.Http.HttpClient(handler);
            var settings = new AppSettings { AzureTranslatorKey = "key", AzureTranslatorRegion = "westeurope" };
            SpellSuggestion? Fake(string text, Lang lang) => text switch
            {
                "teh" => new SpellSuggestion("the", Confident: true),
                "aquientance" => new SpellSuggestion("acquaintance", Confident: false),
                _ => null,
            };
            var service = new TranslationService(fakeHttp, () => settings, spellCheck: Fake);

            var sure = service.LookupAsync("teh", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("Azure + near-certain fix: no translation, only the suggestion", sure.Sources.Contains(SourceNames.Azure)
                && sure.Translation == "" && sure.SpellingSuggestion == "the", $"\"{sure.Translation}\" / {sure.SpellingSuggestion}");
            var unsure = service.LookupAsync("aquientance", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("Azure + possible fix: translation kept, with the suggestion", unsure.Translation == "אקווינטנס"
                && unsure.SpellingSuggestion == "acquaintance", $"\"{unsure.Translation}\" / {unsure.SpellingSuggestion}");
        });

        Try("snappy lookups", () =>
        {
            const string azureHappy = """[{"translations":[{"text":"שמח","to":"he"}]}]""";
            var azureKey = new AppSettings { AzureTranslatorKey = "key", AzureTranslatorRegion = "westeurope" };
            (System.Net.HttpStatusCode, string) Answer(System.Net.Http.HttpRequestMessage request, System.Net.HttpStatusCode google)
            {
                var url = request.RequestUri!.AbsoluteUri;
                return url.Contains("translate.googleapis.com") ? (google, google == System.Net.HttpStatusCode.OK ? SampleGoogleJson : "")
                    : url.Contains("/translate?") ? (System.Net.HttpStatusCode.OK, azureHappy)
                    : url.Contains("/entries/en/happy") ? (System.Net.HttpStatusCode.OK, SampleWiktionaryEnglishJson)
                    : (System.Net.HttpStatusCode.OK, "[]");
            }

            FirstResult Lookup(TranslationService service, string word)
            {
                var first = new FirstResult();
                first.Final = service.LookupAsync(word, LookupMode.Translate, CancellationToken.None, progress: first).GetAwaiter().GetResult();
                first.TotalMs = first.Watch.ElapsedMilliseconds;
                return first;
            }

            // Slow synonyms (Datamuse 1 s) don't hold back the translation.
            using (var slowExtras = new FakeHandler(r => Answer(r, System.Net.HttpStatusCode.OK),
                r => r.RequestUri!.Host.Contains("datamuse") ? TimeSpan.FromSeconds(1) : TimeSpan.Zero))
            using (var http = new System.Net.Http.HttpClient(slowExtras))
            {
                var r = Lookup(new TranslationService(http, () => new AppSettings()), "happy");
                Check("translation shown before the synonyms arrive", r.Value is { ExtrasPending: true, Translation: "שמח" }
                    && r.FirstMs < 500 && r.TotalMs >= 900 && r.Final is { ExtrasPending: false }, $"shown {r.FirstMs} ms, complete {r.TotalMs} ms");
            }

            // Azure 0.3 s and Wiktionary 0.8 s run side by side, not one after the other.
            using (var slowSources = new FakeHandler(r => Answer(r, System.Net.HttpStatusCode.OK),
                r => r.RequestUri!.Host.Contains("microsofttranslator") ? TimeSpan.FromMilliseconds(300)
                    : r.RequestUri!.Host.Contains("freedictionaryapi") ? TimeSpan.FromMilliseconds(800) : TimeSpan.Zero))
            using (var http = new System.Net.Http.HttpClient(slowSources))
            {
                var azureFirst = azureKey.Clone();
                azureFirst.TranslationProvider = TranslationProviders.Azure;
                var r = Lookup(new TranslationService(http, () => azureFirst, spellCheck: (_, _) => null), "happy");
                Check("Azure: translation shown without waiting for Wiktionary", r.FirstMs is > 250 and < 600, $"{r.FirstMs} ms");
                Check("Azure: Wiktionary asked at the same time", r.TotalMs < 1050 && r.Final!.Definitions.Count == 1
                    && r.Final.Sources.Contains(SourceNames.Wiktionary), $"complete {r.TotalMs} ms, {r.Final!.Definitions.Count} definition group(s)");
            }

            // Google hangs (5 s): Azure is asked after the hedge delay instead of waiting for Google's timeout.
            using (var hanging = new FakeHandler(r => Answer(r, System.Net.HttpStatusCode.OK),
                r => r.RequestUri!.Host.Contains("googleapis") ? TimeSpan.FromSeconds(5) : TimeSpan.Zero))
            using (var http = new System.Net.Http.HttpClient(hanging))
            {
                var service = new TranslationService(http, () => azureKey, spellCheck: (_, _) => null) { HedgeDelay = TimeSpan.FromMilliseconds(300) };
                var r = Lookup(service, "happy");
                Check("slow Google: Azure answers after the hedge delay", r.FirstMs < 1000 && r.Value!.Sources.Contains(SourceNames.Azure),
                    $"{r.FirstMs} ms via {string.Join(", ", r.Value?.Sources ?? new())}");
            }

            // Google refused before: once its cool-down ends it's asked again, but Azure at the same time.
            var googleCalls = 0;
            using (var refusing = new FakeHandler(r => Answer(r, System.Net.HttpStatusCode.TooManyRequests),
                r =>
                {
                    if (!r.RequestUri!.Host.Contains("googleapis"))
                    {
                        return TimeSpan.FromMilliseconds(50);
                    }

                    Interlocked.Increment(ref googleCalls);
                    return TimeSpan.FromMilliseconds(400);
                }))
            using (var http = new System.Net.Http.HttpClient(refusing))
            {
                var service = new TranslationService(http, () => azureKey, spellCheck: (_, _) => null);
                Lookup(service, "happy");
                service.EndGoogleCooldown();
                var calls = googleCalls;
                var r = Lookup(service, "table");
                Check("Google refusing: Azure asked at once, not after Google's refusal", r.Value != null && r.FirstMs < 300 && googleCalls > calls,
                    $"{r.FirstMs} ms, Google asked {googleCalls - calls} more time(s)");
            }

            using (var counting = new FakeHandler(_ => (System.Net.HttpStatusCode.NotFound, "")))
            using (var http = new System.Net.Http.HttpClient(counting))
            {
                var service = new TranslationService(http, () => azureKey);
                var warmed = service.WarmUp();
                var again = service.WarmUp();
                Check("warm-up: Google, Azure and Datamuse, then not again for a while", warmed == 3 && again == 0, $"{warmed}, then {again}");
            }
        });

        Try("Windows spell checker", () =>
        {
            Check("edit distance", TextUtil.EditDistance("teh", "the") == 1 && TextUtil.EditDistance("aquientance", "acquaintance") == 3
                && TextUtil.EditDistance("transportassion", "transpiration") == 4);
            Check("language tags", WindowsSpellChecker.TagFor(Lang.English, ["en-GB", "en-US"]) == "en-US"
                && WindowsSpellChecker.TagFor(Lang.Hebrew, ["he-IL"]) == "he-IL" && WindowsSpellChecker.TagFor(Lang.Hebrew, ["en-US"]) == null);
            var languages = WindowsSpellChecker.SupportedLanguages;
            Write($"INFO  Windows spell checking languages: {(languages.Count == 0 ? "none" : string.Join(", ", languages))}");
            if (WindowsSpellChecker.TagFor(Lang.English, languages) == null)
            {
                Write("INFO  no English spell checker in Windows; skipping its checks");
                return;
            }

            // On a thread-pool thread, as in TranslationService.
            SpellSuggestion? Run(string text) => Task.Run(() => WindowsSpellChecker.Check(text, Lang.English)).GetAwaiter().GetResult();
            Check("correct word", Run("acquaintance") == null);
            Check("one typo: near-certain", Run("missspelled") is { Corrected: "misspelled", Confident: true }, Run("missspelled")?.ToString());
            Check("swapped letters: near-certain", Run("teh cat") is { Corrected: "the cat", Confident: true }, Run("teh cat")?.ToString());
            Check("three typos: only a suggestion", Run("aquientance") is { Corrected: "acquaintance", Confident: false }, Run("aquientance")?.ToString());
            Check("far-off guess isn't offered", Run("transportassion") == null, Run("transportassion")?.ToString());
        });

        Try("pairs without English", () =>
        {
            var urls = new List<string>();
            using var handler = new FakeHandler(request =>
            {
                var url = Uri.UnescapeDataString(request.RequestUri!.AbsoluteUri);
                lock (urls)
                {
                    urls.Add(url);
                }

                if (!url.Contains("translate.googleapis.com"))
                {
                    return (System.Net.HttpStatusCode.OK, "[]");
                }

                // Like the real service: X→Hebrew has no dictionary data, X→English has back-translations.
                if (url.Contains("sl=es&tl=iw"))
                {
                    return (System.Net.HttpStatusCode.OK, """{"sentences":[{"trans":"שמח","orig":"feliz"}],"src":"es"}""");
                }

                if (url.Contains("sl=es&tl=en"))
                {
                    return (System.Net.HttpStatusCode.OK, """
                        {"sentences":[{"trans":"happy","orig":"feliz"}],"src":"es",
                         "dict":[{"pos":"adjective","entry":[{"word":"happy","reverse_translation":["feliz","contento","alegre"]},
                                                             {"word":"glad","reverse_translation":["contento","alegre"]}]}]}
                        """);
                }

                if (url.Contains("sl=auto&tl=es"))
                {
                    return (System.Net.HttpStatusCode.OK, """{"sentences":[{"trans":"casa","orig":"casa"}],"src":"es"}""");
                }

                return (System.Net.HttpStatusCode.OK, """{"sentences":[{"trans":"?"}]}""");
            });
            using var fakeHttp = new System.Net.Http.HttpClient(handler);

            int Google() => urls.Count(u => u.Contains("translate.googleapis.com"));

            var heEs = new TranslationService(fakeHttp, () => new AppSettings { MyLanguage = "he", OtherLanguage = "es" });
            var r = heEs.LookupAsync("feliz", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("es → he: translated into My language", r.Source.Code == "es" && r.Target == Lang.Hebrew && r.Translation == "שמח");
            Check("es → he: synonyms from one extra lookup into English (P1)", Google() == 2
                && r.SourceSynonyms.SelectMany(g => g.Words).SequenceEqual(new[] { "contento", "alegre" }) && r.TargetSynonymsFor == null,
                $"{Google()} Google call(s), synonyms: {string.Join(",", r.SourceSynonyms.SelectMany(g => g.Words))}");
            Check("es → he: no English thesaurus calls", !urls.Any(u => u.Contains("datamuse")));

            urls.Clear();
            var esEn = new TranslationService(fakeHttp, () => new AppSettings { MyLanguage = "es", OtherLanguage = "en" });
            var casa = esEn.LookupAsync("casa", LookupMode.Translate, CancellationToken.None).GetAwaiter().GetResult();
            Check("unclear word: Google detects it; My language goes to the other language (P2)",
                casa.Source.Code == "es" && casa.Target == Lang.English && casa.Translation == "happy" && urls.Count(u => u.Contains("translate.googleapis.com") && u.Contains("q=casa")) == 2,
                $"{casa.Source}→{casa.Target} \"{casa.Translation}\", {Google()} Google call(s)");

            urls.Clear();
            var forced = heEs.LookupAsync("feliz", LookupMode.Translate, CancellationToken.None, to: Lang.English).GetAwaiter().GetResult();
            Check("target chosen in the popup", forced.Target == Lang.English && forced.Translation == "happy");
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
            var rates = new[] { 3.324437, 1 / 3.324437, 1609.344, 0.000001 }.Select(ConverterEngine.FormatRate).ToArray();
            Check("rate format (4 decimals)", rates.SequenceEqual(new[] { "3.3244", "0.3008", "1,609.344", "0.000001" }), string.Join(" | ", rates));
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
            foreach (var line in rendered.Where(l => l.StartsWith("ALIGN ", StringComparison.Ordinal)))
            {
                // "ALIGN Bridge-light/convert: unit pickers at 120 and 120 px"
                var words = line.Split(' ');
                var aligned = double.TryParse(words[^4], out var a) && double.TryParse(words[^2], out var b) && Math.Abs(a - b) <= 1;
                Check(line["ALIGN ".Length..], aligned);
            }

            rendered = rendered.Where(l => !l.StartsWith("ALIGN ", StringComparison.Ordinal)).ToList();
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

        Try("script fonts", () =>
        {
            foreach (var style in Enum.GetValues<PopupStyle>())
            {
                var skin = Skin.Get(style, false);
                var failed = new List<string>();
                foreach (var (code, sample) in ScriptSamples)
                {
                    var lang = Lang.Find(code)!;
                    var missing = GlyphCheck.MissingGlyphs(sample, skin.FontFor(lang), skin.HeadWeight,
                        lang.RightToLeft ? System.Windows.FlowDirection.RightToLeft : System.Windows.FlowDirection.LeftToRight);
                    if (missing > 0)
                    {
                        failed.Add($"{code}: {missing} box(es) in {skin.FontFor(lang).Source}");
                    }
                }

                Check($"no missing glyphs in the 21 full-support languages: {style}", failed.Count == 0, string.Join("; ", failed));
            }
        });

        Try("UI strings", () =>
        {
            var catalog = L.Table("en");
            Check("English string catalog", catalog is { Count: > 200 }, catalog?.Count.ToString());
            if (catalog == null)
            {
                return;
            }

            static string Placeholders(string s) =>
                string.Join(",", System.Text.RegularExpressions.Regex.Matches(s, @"\{\d+\}").Select(m => m.Value).Order());

            foreach (var code in L.ResourceCodes().Order())
            {
                var table = L.Table(code) ?? new Dictionary<string, string>();
                var missing = catalog.Keys.Where(k => !table.TryGetValue(k, out var v) || string.IsNullOrWhiteSpace(v)).ToList();
                var broken = catalog.Keys.Where(k => table.TryGetValue(k, out var v) && v.Length > 0 && Placeholders(v) != Placeholders(k)).ToList();
                Check($"UI strings complete: {code}", Lang.Find(code) != null && missing.Count == 0 && broken.Count == 0,
                    $"{missing.Count} missing, {broken.Count} with wrong placeholders" + (missing.Count + broken.Count == 0 ? "" : $": {string.Join(" | ", missing.Concat(broken).Take(3))}"));
            }

            Check("a UI translation for every full-support language", Lang.FullySupported.All(l => L.Available.Contains(l)),
                string.Join(", ", Lang.FullySupported.Where(l => !L.Available.Contains(l)).Select(l => l.Code)));
            L.Use("he");
            var hebrew = L.T("Translate");
            var rtl = L.IsRtl;
            L.Use("xx");
            Check("switch UI language", hebrew != "Translate" && rtl && L.Language == Lang.English && L.T("Translate") == "Translate", hebrew);
            Check("labels in the language of the words", L.In(Lang.Hebrew, "also:") == "גם:" && L.In(Lang.English, "also:") == "also:", L.In(Lang.Hebrew, "also:"));
        });

        Try("UI languages rendering", () =>
        {
            var rendered = RenderLanguagePopups(snapshotFolder);
            foreach (var line in rendered.Where(l => l.StartsWith("LAYOUT ", StringComparison.Ordinal)))
            {
                Check("layout fits", false, line["LAYOUT ".Length..]);
            }

            var sizes = rendered.Where(l => !l.StartsWith("LAYOUT ", StringComparison.Ordinal)).ToList();
            var bad = sizes.Where(line =>
            {
                var size = line[(line.LastIndexOf(' ') + 1)..].Split('x');
                return !(double.TryParse(size[0], out var w) && double.TryParse(size[1], out var h) && w >= 519 && w <= 581 && h > 120 && h < 2000);
            }).ToList();
            Check($"rendered {L.Available.Count} UI languages (popup x 2 styles x 3 views + 4 settings tabs), nothing cut off",
                bad.Count == 0 && sizes.Count == L.Available.Count * 10 && rendered.Count == sizes.Count,
                $"{sizes.Count} renders" + (bad.Count == 0 ? "" : $", wrong size: {string.Join(" | ", bad.Take(3))}"));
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
            var service = new TranslationService(http, () => new AppSettings());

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
                        + (r.SpellingSuggestion == null ? "" : $" | did you mean '{r.SpellingSuggestion}'")
                        + (r.TargetSynonymsFor == null ? "" : $" | syn of '{r.TargetSynonymsFor}' [{target}]")
                        + (r.Antonyms.Count == 0 ? "" : $" | ant [{string.Join(", ", r.Antonyms.Take(5))}]")
                        + (r.Notes.Count == 0 ? "" : $" | notes: {string.Join(" ", r.Notes)}")
                        + $" | via {string.Join(", ", r.Sources)}");
                });
            }

            Online("happy", LookupMode.Translate, r => r.Source == Lang.English && r.Translation.Any(TextUtil.IsHebrewLetter));
            Online("שמח", LookupMode.Translate, r => r.Source == Lang.Hebrew && r.Translation.Any(char.IsAsciiLetter));
            Online("Good morning, how are you today?", LookupMode.Translate, r => r.Translation.Any(TextUtil.IsHebrewLetter));
            Online("happy", LookupMode.Thesaurus, r => r.SourceSynonyms.Count > 0);
            Online("שמח", LookupMode.Thesaurus, r => r.SourceSynonyms.Count > 0);
            // Google's own correction when it answers; Windows' spell checker when it's limiting requests.
            Online("aquientance", LookupMode.Translate, r => r.SpellingSuggestion == "acquaintance"
                && (!r.Sources.Contains(SourceNames.Google) || r.Translation.Length == 0));
            Online("transportassion", LookupMode.Translate, r => r.Sources.Contains(SourceNames.Google)
                ? r.SpellingSuggestion == "transportation" && r.Translation.Length == 0 && r.TargetSynonymsFor == null && r.SourceSynonyms.Count == 0
                : r.SpellingSuggestion != "transpiration");
            Online("acquaintance", LookupMode.Translate, r => r.SpellingSuggestion == null && r.Translation.Length > 0);

            Write("--- online checks (other languages) ---");
            void Pair(string my, string other, string text, Func<LookupResult, bool> ok)
            {
                Try($"online {text}", () =>
                {
                    var settings = new AppSettings { MyLanguage = my, OtherLanguage = other };
                    var pairService = new TranslationService(http, () => settings);
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    var r = pairService.LookupAsync(text, LookupMode.Translate, cts.Token).GetAwaiter().GetResult();
                    var synonyms = string.Join(", ", r.SourceSynonyms.SelectMany(g => g.Words).Take(5));
                    Check($"online {my}/{other} '{text}'", ok(r),
                        $"{r.Source}->{r.Target} \"{r.Translation}\" in {watch.ElapsedMilliseconds} ms | dict groups {r.Dictionary.Count} | syn [{synonyms}]"
                        + (r.SourceTransliteration == null ? "" : $" | {r.SourceTransliteration}") + $" | via {string.Join(", ", r.Sources)}");
                });
            }

            Pair("he", "es", "feliz", r => r.Source.Code == "es" && r.Target == Lang.Hebrew && r.Translation.Any(TextUtil.IsHebrewLetter));
            Pair("en", "ja", "幸せ", r => r.Source == Lang.Japanese && r.Translation.Any(char.IsAsciiLetter));
            Pair("he", "en", "счастливый", r => r.Source.Code == "ru" && r.Translation.Any(TextUtil.IsHebrewLetter));
            Pair("hi", "en", "happy", r => r.Target.Code == "hi" && TextUtil.HasLetterOf(r.Translation, Script.Devanagari));
            Pair("es", "en", "¿Dónde está la biblioteca?", r => r.Source.Code == "es" && r.Target == Lang.English && r.Translation.Any(char.IsAsciiLetter));
            Pair("ar", "en", "سعيد", r => r.Source.Code == "ar" && r.Target == Lang.English && (r.SourceSynonyms.Count > 0 || r.Dictionary.Count > 0));

            Write("--- online checks (backup sources) ---");
            Try("online Wiktionary", () =>
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var wiktionary = new FreeDictionaryClient(http);
                var he = wiktionary.LookupAsync("שמח", Lang.Hebrew, cts.Token).GetAwaiter().GetResult();
                Check("Wiktionary Hebrew → English", he != null && he.Dictionary.SelectMany(g => g.Terms).Any(t => t.Word == "happy"), he?.Translation);
                var inflected = wiktionary.LookupAsync("ללכת", Lang.Hebrew, cts.Token).GetAwaiter().GetResult();
                Check("Wiktionary inflected form → base word", inflected is { Translation.Length: > 0 }, inflected?.Translation);
                var en = wiktionary.LookupAsync("happy", Lang.English, cts.Token).GetAwaiter().GetResult();
                Check("Wiktionary English", en != null && en.Definitions.Count > 0 && en.Synsets.Count > 0,
                    en == null ? null : $"\"{en.Translation}\", {en.Definitions.Count} definition group(s)");
            });
            Try("online MyMemory", () =>
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var text = new MyMemoryClient(http).TranslateAsync("good morning", Lang.English, Lang.Hebrew, null, cts.Token).GetAwaiter().GetResult();
                Check("MyMemory English → Hebrew", text.Any(TextUtil.IsHebrewLetter), text);
            });
            Try("online update check", () =>
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                var latest = UpdateChecker.GetLatestAsync(http, cts.Token).GetAwaiter().GetResult();
                Check("GitHub latest release", latest != null && UpdateChecker.TryParseVersion(latest.Version, out _), latest?.ToString());
            });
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

    /// <summary>Records the first (translation-only) result of a lookup and when it arrived.</summary>
    private sealed class FirstResult : IProgress<LookupResult>
    {
        public System.Diagnostics.Stopwatch Watch { get; } = System.Diagnostics.Stopwatch.StartNew();

        public LookupResult? Value { get; private set; }

        public long FirstMs { get; private set; } = -1;

        public LookupResult? Final { get; set; }

        public long TotalMs { get; set; }

        public void Report(LookupResult value)
        {
            if (Value == null)
            {
                Value = value;
                FirstMs = Watch.ElapsedMilliseconds;
            }
        }
    }

    /// <summary>Answers HTTP requests without the network, for testing the fallback chain.</summary>
    private sealed class FakeHandler : System.Net.Http.HttpMessageHandler
    {
        private readonly Func<System.Net.Http.HttpRequestMessage, (System.Net.HttpStatusCode Status, string Body)> _respond;
        private readonly Func<System.Net.Http.HttpRequestMessage, TimeSpan>? _delay;

        /// <param name="delay">How long each answer takes (none by default), to test timing.</param>
        public FakeHandler(Func<System.Net.Http.HttpRequestMessage, (System.Net.HttpStatusCode Status, string Body)> respond,
            Func<System.Net.Http.HttpRequestMessage, TimeSpan>? delay = null)
        {
            _respond = respond;
            _delay = delay;
        }

        protected override async Task<System.Net.Http.HttpResponseMessage> SendAsync(System.Net.Http.HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (_delay?.Invoke(request) is { } wait && wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, cancellationToken).ConfigureAwait(false);
            }

            var (status, body) = _respond(request);
            return new System.Net.Http.HttpResponseMessage(status)
            {
                Content = new System.Net.Http.StringContent(body, Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }
}
