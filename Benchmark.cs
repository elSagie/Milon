using System.Diagnostics;
using System.Text;

namespace Milon;

/// <summary>
/// Times real lookups with the saved settings: <c>Milon.exe --benchmark</c>. For each source it prints, per word, the
/// time until the translation is shown and until the lookup is complete. The first word of each run opens new
/// connections (cold); the others reuse them (warm). The Azure key is used in-process and never printed.
/// </summary>
internal static class Benchmark
{
    private static readonly string[] Words = ["happy", "table", "window", "שמח", "bright", "ספר"];

    public static int Run()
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

        var saved = new SettingsStore().Load();
        L.Use("en");
        Console.WriteLine($"Milon {AppInfo.Version} benchmark – {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Console.WriteLine($"Languages {saved.My.Code}/{saved.Other.Code}, Azure key {(saved.HasAzureKey ? "set" : "not set")}");

        RunSource("Google first", saved, TranslationProviders.Google, warmUp: false);
        RunSource("Google first, connections warmed while the text is read (150 ms)", saved, TranslationProviders.Google, warmUp: true);
        if (saved.HasAzureKey)
        {
            RunSource("Azure first", saved, TranslationProviders.Azure, warmUp: false);
            RunSource("Azure first, connections warmed while the text is read (150 ms)", saved, TranslationProviders.Azure, warmUp: true);
        }

        return 0;
    }

    private static void RunSource(string title, AppSettings saved, string provider, bool warmUp)
    {
        var settings = saved.Clone();
        settings.TranslationProvider = provider;
        using var http = HttpFactory.Create();
        var service = new TranslationService(http, () => settings);
        Console.WriteLine();
        Console.WriteLine($"--- {title} ---");
        Console.WriteLine($"{"word",-10} {"shown",8} {"complete",9}  via");
        var shown = new List<long>();
        var complete = new List<long>();
        for (var i = 0; i < Words.Length; i++)
        {
            if (warmUp && i == 0)
            {
                service.WarmUp();
                Thread.Sleep(150); // a typical text capture
            }

            var progress = new TimedProgress();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                var r = service.LookupAsync(Words[i], LookupMode.Translate, cts.Token, progress: progress).GetAwaiter().GetResult();
                var total = progress.Watch.ElapsedMilliseconds;
                var first = progress.FirstMs ?? total;
                if (i > 0)
                {
                    shown.Add(first);
                    complete.Add(total);
                }

                Console.WriteLine($"{Words[i],-10} {first,6} ms {total,6} ms  {string.Join(", ", r.Sources)}{(i == 0 ? "  (cold)" : "")}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"{Words[i],-10} failed: {ex.Message}");
            }
        }

        if (shown.Count > 0)
        {
            Console.WriteLine($"{"warm avg",-10} {(long)shown.Average(),6} ms {(long)complete.Average(),6} ms");
        }
    }

    /// <summary>Records when the first (translation-only) result arrived, on the reporting thread.</summary>
    private sealed class TimedProgress : IProgress<LookupResult>
    {
        public Stopwatch Watch { get; } = Stopwatch.StartNew();

        public long? FirstMs { get; private set; }

        public void Report(LookupResult value) => FirstMs ??= Watch.ElapsedMilliseconds;
    }
}
