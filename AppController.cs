using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;
using static Milon.NativeMethods;

namespace Milon;

/// <summary>Owns the tray icon, shortcuts, mouse hook and popup, and wires them together.</summary>
internal sealed class AppController : IDisposable
{
    private const int TranslateHotkeyId = 1;
    private const int ThesaurusHotkeyId = 2;

    private readonly SettingsStore _store = new();
    private readonly HttpClient _http;
    private readonly TextCapture _capture;
    private readonly HotkeyManager _hotkeys;
    private readonly MouseHook _mouse;
    private PopupWindow _popup;
    private readonly CurrencyService _currency;
    private readonly TranslationService _service;
    private readonly DispatcherTimer _ratesTimer;
    private readonly Forms.NotifyIcon _tray;
    private Forms.ToolStripMenuItem _pauseItem = null!;
    private readonly System.Drawing.Icon _appIcon;
    private readonly ImageSource _windowIcon;
    private AppSettings _settings;
    private bool _paused;
    private bool _busy;
    private bool _settingsOpen;
    private bool _disposed;
    private bool _checkingUpdates;
    private string? _updateUrl;
    private string? _updateBalloonTitle;
    /// <summary>Store package: the startup task's state once read (null until then), so it's only changed on purpose.</summary>
    private bool? _packagedStartup;

    public AppController()
    {
        _settings = _store.Load();
        L.Use(_settings.UiCode);
        ThemeHelper.ApplyWinFormsColorMode(_settings.Theme); // must precede creating the tray menu
        _http = HttpFactory.Create();
        _service = new TranslationService(_http, () => _settings, new LookupCache(TranslationService.DefaultCachePath));
        _capture = new TextCapture(() => _settings);
        _appIcon = IconFactory.CreateTrayIcon();
        _windowIcon = IconFactory.CreateWindowIcon();

        _mouse = new MouseHook(Application.Current.Dispatcher);
        _mouse.Triggered += OnMouseTrigger;

        _currency = new CurrencyService(_http);
        _currency.RefreshCompleted += _ => Application.Current?.Dispatcher.InvokeAsync(() => _popup?.OnRatesRefreshed());

        // Like Windows Calculator: rates refresh automatically once a day (checked hourly, e.g. after sleep).
        _ratesTimer = new DispatcherTimer { Interval = TimeSpan.FromHours(1) };
        _ratesTimer.Tick += (_, _) =>
        {
            RefreshRatesIfStale();
            CheckForUpdatesIfDue();
        };

        _popup = CreatePopup();
        _mouse.MouseDown += pt => _popup.OnGlobalMouseDown(pt);

        _hotkeys = new HotkeyManager();
        _hotkeys.Pressed += OnHotkey;

        _tray = new Forms.NotifyIcon
        {
            Icon = _appIcon,
            Text = "Milon",
            ContextMenuStrip = CreateMenu(),
            Visible = true,
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
            {
                ShowPrompt(null);
            }
        };
        _tray.BalloonTipClicked += (_, _) =>
        {
            if (_updateUrl != null && _tray.BalloonTipTitle == _updateBalloonTitle)
            {
                OpenUrl(_updateUrl);
            }
        };
    }

    private PopupWindow CreatePopup()
    {
        var popup = new PopupWindow(_service, new ConverterEngine(_currency), () => _settings, OpenSettings, OnConverterChanged, _windowIcon);
        popup.ApplyTheme(PopupStyles.Parse(_settings.PopupStyle), ThemeHelper.IsDark(_settings.Theme));
        popup.IsVisibleChanged += (_, _) => _mouse.ReportMouseDown = popup.IsVisible;
        return popup;
    }

    private Forms.ContextMenuStrip CreateMenu()
    {
        _pauseItem = new Forms.ToolStripMenuItem(L.T("Pause shortcuts"), null, (_, _) => TogglePause()) { Checked = _paused };
        var menu = new Forms.ContextMenuStrip { RightToLeft = L.IsRtl ? Forms.RightToLeft.Yes : Forms.RightToLeft.No };
        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Look up…"), null, (_, _) => ShowPrompt(null)));
        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Translate clipboard text"), null, (_, _) => TranslateClipboard()));
        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Converter…"), null, (_, _) => _popup.ShowLookup("", LookupMode.Convert, CursorPosition())));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(_pauseItem);
        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Settings…"), null, (_, _) => OpenSettings()));
        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("How to use"), null, (_, _) => ShowHelp()));
        if (UpdateChecker.IsAvailable)
        {
            menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Check for updates…"), null, async (_, _) => await CheckForUpdatesAsync(manual: true)));
        }

        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Open data folder"), null, (_, _) => OpenDataFolder()));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(new Forms.ToolStripMenuItem(L.T("Exit"), null, (_, _) => Exit()));
        return menu;
    }

    /// <summary>After the UI language changed: rebuild the tray menu and the popup in the new language.</summary>
    private void ApplyUiLanguage()
    {
        L.Use(_settings.UiCode);
        var oldMenu = _tray.ContextMenuStrip;
        _tray.ContextMenuStrip = CreateMenu();
        oldMenu?.Dispose();

        var old = _popup;
        _popup = CreatePopup();
        old.ForceClose();
    }

    /// <summary>Loads the fonts of the user's languages while the app is idle (no first-popup font delay).</summary>
    private void WarmUpFonts() =>
        Application.Current?.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                Skin.WarmUp(_settings.My, _settings.Other);
            }
            catch (Exception ex)
            {
                AppPaths.Log("Font warm-up failed.", ex);
            }
        }));

    public void Start()
    {
        if (!_mouse.Start())
        {
            AppPaths.Log($"Installing the mouse hook failed (Win32 error {_mouse.StartError}). Mouse shortcuts are unavailable.");
        }

        ApplySettings(showWarnings: true);
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        RefreshRatesIfStale();
        _ratesTimer.Start();
        WarmUpFonts();
        // Loading the spell checkers takes a moment; do it now rather than during the first lookup without Google.
        var (my, other) = (_settings.My, _settings.Other);
        _ = Task.Run(() => WindowsSpellChecker.WarmUp(my, other));
        if (AppPackage.IsPackaged)
        {
            _ = ReadPackagedStartupAsync();
        }

        if (!_settings.FirstRunTipShown)
        {
            _tray.ShowBalloonTip(10000, L.T("Milon is running"), PopupWindow.UsageText(_settings), Forms.ToolTipIcon.Info);
            _settings.FirstRunTipShown = true;
            SaveSettings();
        }
        else
        {
            // Not on the first run, so the update notice doesn't replace the usage tip.
            CheckForUpdatesIfDue();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _ratesTimer.Stop();
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _tray.Visible = false;
        _tray.Dispose();
        _hotkeys.Dispose();
        _mouse.Dispose();
        _popup.ForceClose();
        _service.FlushCache();
        _http.Dispose();
    }

    private void ApplySettings(bool showWarnings)
    {
        _hotkeys.UnregisterAll();
        var problems = new List<string>();

        // Shortcuts are suspended while paused or while the user is recording new ones in Settings.
        var active = !_paused && !_settingsOpen;
        if (active)
        {
            RegisterHotkey(TranslateHotkeyId, _settings.TranslateHotkey, LookupMode.Translate, problems);
            RegisterHotkey(ThesaurusHotkeyId, _settings.ThesaurusHotkey, LookupMode.Thesaurus, problems);
        }

        _mouse.Config = new MouseTriggerConfig(
            active && _settings.MouseTriggersEnabled,
            ParseMouse(_settings.TranslateMouse),
            ParseMouse(_settings.ThesaurusMouse));

        if (!_settingsOpen)
        {
            if (AppPackage.IsPackaged)
            {
                // The Store package can't use the registry Run key; its startup task is changed only when the setting is.
                if (_packagedStartup is { } applied && applied != _settings.StartWithWindows)
                {
                    _packagedStartup = _settings.StartWithWindows;
                    _ = ApplyPackagedStartupAsync(_settings.StartWithWindows);
                }
            }
            else
            {
                try
                {
                    StartupRegistration.Apply(_settings.StartWithWindows);
                }
                catch (Exception ex)
                {
                    AppPaths.Log("Updating the startup registration failed.", ex);
                    problems.Add(L.T("Could not update the 'Start with Windows' setting."));
                }
            }
        }

        _pauseItem.Checked = _paused;
        _tray.Text = _paused ? L.T("Milon (paused)") : "Milon";

        if (showWarnings && problems.Count > 0)
        {
            _tray.ShowBalloonTip(10000, "Milon", string.Join(Environment.NewLine, problems), Forms.ToolTipIcon.Warning);
        }
    }

    private void ApplyTheme()
    {
        if (_disposed)
        {
            return;
        }

        ThemeHelper.ApplyWinFormsColorMode(_settings.Theme);
        _popup.ApplyTheme(PopupStyles.Parse(_settings.PopupStyle), ThemeHelper.IsDark(_settings.Theme));
    }

    /// <summary>Fires when the user switches Windows between light and dark app mode (or changes colors).</summary>
    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is UserPreferenceCategory.General or UserPreferenceCategory.Color or UserPreferenceCategory.VisualStyle)
        {
            Application.Current?.Dispatcher.InvokeAsync(ApplyTheme);
        }
    }

    private void RegisterHotkey(int id, string text, LookupMode mode, List<string> problems)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        if (!HotkeyCombo.TryParse(text, out var combo) || !combo.IsSafe)
        {
            problems.Add(L.F("Invalid shortcut \"{0}\" – fix it in Settings.", text));
            return;
        }

        if (!_hotkeys.Register(id, combo, mode))
        {
            problems.Add(L.F("{0} is already used by another application. Choose a different shortcut in Settings.", combo));
        }
    }

    private static MouseTrigger? ParseMouse(string text) =>
        MouseTrigger.TryParse(text, out var trigger) && trigger.IsSafe ? trigger : (MouseTrigger?)null;

    private async void OnHotkey(LookupMode mode)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            _service.WarmUp(); // connects while the selection is being read
            var cursor = CursorPosition();
            var text = await _capture.CaptureSelectionAsync(cursor);
            ShowResult(text, mode, cursor);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Keyboard lookup failed.", ex);
        }
        finally
        {
            _busy = false;
        }
    }

    private async void OnMouseTrigger(LookupMode mode, POINT point)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            _service.WarmUp(); // connects while the word under the pointer is being read
            var text = await _capture.CaptureAtPointAsync(point);
            ShowResult(text, mode, point);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Mouse lookup failed.", ex);
        }
        finally
        {
            _busy = false;
        }
    }

    private void ShowResult(string? text, LookupMode mode, POINT anchor)
    {
        if (_settings.AutoConvertNumbers && QuantityParser.LooksLikeQuantity(text))
        {
            // A number, price or measurement: "$25", "100 ₪", "5 km", "72°F".
            _popup.ShowLookup(text!, LookupMode.Convert, anchor);
        }
        else if (TextUtil.ContainsLetter(text))
        {
            _popup.ShowLookup(text!, mode, anchor);
        }
        else if (TextUtil.ContainsLetterOrDigit(text))
        {
            // Only digits and symbols (dates, phone numbers...): nothing to translate, offer the converter.
            _popup.ShowLookup(text!, LookupMode.Convert, anchor);
        }
        else
        {
            _popup.ShowPrompt(anchor, L.T("No text was found there. Select some text first, or type it below."));
        }
    }

    private void RefreshRatesIfStale()
    {
        if (!_disposed && _currency.IsStale && !_currency.IsRefreshing)
        {
            _ = _currency.RefreshAsync();
        }
    }

    /// <summary>Store package: the startup task can also be switched in Task Manager, so read its state into the setting.</summary>
    private async Task ReadPackagedStartupAsync()
    {
        try
        {
            if (await PackagedStartup.IsEnabledAsync() is not { } enabled || _disposed)
            {
                return;
            }

            _packagedStartup = enabled;
            if (_settings.StartWithWindows != enabled && !_settingsOpen)
            {
                _settings.StartWithWindows = enabled;
                SaveSettings();
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Reading the startup task failed.", ex);
        }
    }

    private async Task ApplyPackagedStartupAsync(bool enabled)
    {
        try
        {
            var problem = await PackagedStartup.ApplyAsync(enabled);
            if (problem != null && !_disposed)
            {
                _tray.ShowBalloonTip(10000, "Milon", problem, Forms.ToolTipIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Updating the startup task failed.", ex);
        }
    }

    private void CheckForUpdatesIfDue()
    {
        if (!_disposed && !_settingsOpen && UpdateChecker.IsDue(_settings, DateTime.UtcNow))
        {
            _ = CheckForUpdatesAsync(manual: false);
        }
    }

    /// <summary>Asks GitHub for the latest release. Automatic checks announce each new version once, in a tray notice.</summary>
    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_checkingUpdates || _disposed)
        {
            return;
        }

        _checkingUpdates = true;
        UpdateInfo? latest = null;
        var failed = false;
        try
        {
            latest = await UpdateChecker.GetLatestAsync(_http);
            failed = latest == null;
        }
        catch (Exception ex)
        {
            failed = true;
            if (manual)
            {
                AppPaths.Log("Checking for updates failed.", ex);
            }
        }
        finally
        {
            _checkingUpdates = false;
        }

        // The Settings window works on a copy of the settings; don't let it overwrite what is saved here.
        if (_disposed || (_settingsOpen && !manual))
        {
            return;
        }

        var newer = latest != null && UpdateChecker.IsNewer(latest.Version, AppInfo.Version);
        var announce = !manual && newer && latest!.Version != _settings.NotifiedUpdateVersion;
        if (!failed && !_settingsOpen)
        {
            _settings.LastUpdateCheckUtc = DateTime.UtcNow;
            if (newer)
            {
                _settings.NotifiedUpdateVersion = latest!.Version;
            }

            SaveSettings();
        }

        if (manual)
        {
            if (newer)
            {
                var answer = MessageBox.Show(L.F("Milon {0} is available (you have {1}). Open the download page?", latest!.Version, AppInfo.Version),
                    "Milon", MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.Yes, L.BoxOptions);
                if (answer == MessageBoxResult.Yes)
                {
                    OpenUrl(latest.Url);
                }
            }
            else
            {
                MessageBox.Show(failed ? L.T("Could not check for updates. Check the Internet connection and try again later.")
                        : L.F("You have the latest version of Milon ({0}).", AppInfo.Version),
                    "Milon", MessageBoxButton.OK, failed ? MessageBoxImage.Warning : MessageBoxImage.Information, MessageBoxResult.OK, L.BoxOptions);
            }
        }
        else if (announce)
        {
            _updateUrl = latest!.Url;
            _updateBalloonTitle = L.F("Milon {0} is available", latest.Version);
            _tray.ShowBalloonTip(15000, _updateBalloonTitle, L.T("Click here to open the download page."), Forms.ToolTipIcon.Info);
        }
    }

    /// <summary>Remembers the converter's category and units, like Calculator does.</summary>
    private void OnConverterChanged(UnitCategory category, string fromId, string toId)
    {
        _settings.LastConvertCategory = category.ToString();
        _settings.LastUnits[category.ToString()] = new[] { fromId, toId };
        SaveSettings();
    }

    private void ShowPrompt(string? message) => _popup.ShowPrompt(CursorPosition(), message);

    private void TranslateClipboard() =>
        ShowResult(ClipboardHelper.TryGetText(), LookupMode.Translate, CursorPosition());

    private void TogglePause()
    {
        _paused = !_paused;
        ApplySettings(showWarnings: true);
    }

    private void OpenSettings()
    {
        if (_settingsOpen)
        {
            return;
        }

        _settingsOpen = true;
        _popup.Hide();
        ApplySettings(showWarnings: false);
        try
        {
            var window = new SettingsWindow(_settings, _store.FilePath, _windowIcon);
            InputSender.GrantForeground();
            if (window.ShowDialog() == true)
            {
                var before = _settings;
                _settings = window.Result;
                SaveSettings();
                if (_settings.UiCode != before.UiCode || _settings.My != before.My)
                {
                    ApplyUiLanguage();
                }

                ApplyTheme();
                if (_settings.My != before.My || _settings.Other != before.Other)
                {
                    WarmUpFonts();
                }
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Settings window failed.", ex);
        }
        finally
        {
            _settingsOpen = false;
            ApplySettings(showWarnings: true);
        }
    }

    private void SaveSettings()
    {
        try
        {
            _store.Save(_settings);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Saving settings failed.", ex);
            MessageBox.Show(L.T("Could not save settings:") + Environment.NewLine + ex.Message, "Milon",
                MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK, L.BoxOptions);
        }
    }

    private void ShowHelp()
    {
        var my = _settings.My.DisplayName();
        var other = _settings.Other.DisplayName();
        var lines = new[]
        {
            PopupWindow.UsageText(_settings),
            "",
            "• " + L.F("Text in {0} is translated into {1}; text in {1} or any other language is translated into {0}. Change the languages in Settings, or click a language name in the popup.", my, other),
            "• " + L.T("Translate mode shows the translation, dictionary meanings and synonyms in both languages."),
            "• " + L.T("Thesaurus mode shows synonyms (and for English also antonyms and definitions) in the same language."),
            "• " + L.T("Click any word in the popup to look it up; use the pin to keep the popup open."),
            "• " + L.T("Convert: use the same shortcuts on a number, price or measurement ($25, 100 ₪, 5 km, 72°F), or open the Convert tab."),
            "  " + L.T("It offers Windows Calculator's categories: currency, volume, length, weight, temperature, energy, area, speed, time, power, data, pressure and angle."),
            "• " + L.T("Exchange rates update automatically once a day; click “Update rates” in the converter to refresh now."),
            "• " + L.T("Apps running as administrator can't be read unless Milon also runs as administrator."),
            "",
            L.T("Translations: Google Translate. English thesaurus: Google + Datamuse. Synonyms in other languages are derived from shared English meanings."),
            L.T("When Google Translate limits requests, Milon uses your Azure Translator key (if set in Settings), then Wiktionary (freedictionaryapi.com, CC BY-SA) and MyMemory."),
            L.T("Exchange rates: ExchangeRate-API (open.er-api.com), with fawazahmed0/currency-api as a fallback."),
        };
        if (UpdateChecker.IsAvailable && _settings.CheckForUpdates)
        {
            lines = [.. lines, L.T("Once a day Milon asks GitHub whether a new version exists. Turn this off in Settings → Behavior & converter.")];
        }

        MessageBox.Show(string.Join(Environment.NewLine, lines), L.F("Milon {0} – How to use", AppInfo.Version),
            MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, L.BoxOptions);
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppPaths.Log($"Could not open {url}", ex);
        }
    }

    internal static void OpenDataFolder()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataFolder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppPaths.DataFolder}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            AppPaths.Log("Opening the data folder failed.", ex);
        }
    }

    private void Exit()
    {
        Dispose();
        Application.Current.Shutdown();
    }
}

internal static class HttpFactory
{
    public static HttpClient Create()
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            // Lookups come in bursts minutes apart: keep connections (and their TLS sessions) instead of reopening them.
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(10),
            PooledConnectionLifetime = TimeSpan.FromMinutes(30),
            // A dead network or blocked host fails fast, so the next source is tried sooner.
            ConnectTimeout = TimeSpan.FromSeconds(5),
            // HTTP/2 pings find connections the network dropped while idle, before a lookup has to wait on one.
            KeepAlivePingDelay = TimeSpan.FromSeconds(60),
            KeepAlivePingTimeout = TimeSpan.FromSeconds(10),
            KeepAlivePingPolicy = HttpKeepAlivePingPolicy.Always,
        };
        var http = new HttpClient(new PreferHttp2Handler { InnerHandler = handler })
        {
            Timeout = TimeSpan.FromSeconds(12),
            DefaultRequestVersion = HttpVersion.Version20,
            DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower,
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"Mozilla/5.0 (Windows NT 10.0; Win64; x64) Milon/{AppInfo.Version}");
        return http;
    }

    /// <summary>
    /// HTTP/2 for every request, including hand-built ones (which default to 1.1): parallel requests to one service
    /// share a single connection and TLS handshake. Falls back to 1.1 where HTTP/2 isn't available (e.g. some proxies).
    /// </summary>
    private sealed class PreferHttp2Handler : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            request.Version = HttpVersion.Version20;
            request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
            return base.SendAsync(request, ct);
        }
    }
}

internal static class AppInfo
{
    public const string ProjectUrl = "https://github.com/elSagie/Milon";

    /// <summary>"1.3" (or "1.3.1" for a hotfix) from the project's &lt;Version&gt;.</summary>
    public static string Version { get; } =
        typeof(AppInfo).Assembly.GetName().Version is { } v
            ? (v.Build > 0 ? $"{v.Major}.{v.Minor}.{v.Build}" : $"{v.Major}.{v.Minor}")
            : "1.0";

    /// <summary>"Copyright © 2026 Eli Sagie" from the project's &lt;Copyright&gt;.</summary>
    public static string Copyright { get; } =
        typeof(AppInfo).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyCopyrightAttribute), false)
            .OfType<System.Reflection.AssemblyCopyrightAttribute>().FirstOrDefault()?.Copyright ?? "Eli Sagie";
}
