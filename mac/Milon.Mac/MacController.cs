using AppKit;
using Foundation;

namespace Milon.Mac;

/// <summary>The Mac counterpart of AppController.cs: the menu-bar icon and menu, shortcuts, popup, settings and timers.</summary>
internal sealed class MacController : IDisposable
{
    private const string AccessibilitySettingsUrl = "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility";

    private readonly SettingsStore _store = new();
    private readonly HttpClient _http;
    private readonly TranslationService _service;
    private readonly CurrencyService _currency;
    private readonly TextCapture _capture;
    private readonly HotkeyManager _hotkeys;
    private readonly MouseTap _mouse;
    private readonly NSStatusItem _statusItem;
    private AppSettings _settings;
    private PopupController _popup;
    private SettingsWindowController? _settingsWindow;
    private NSTimer? _hourly;
    private NSTimer? _accessRetry;
    private NSMenuItem? _pauseItem;
    private UpdateInfo? _update;
    private bool _paused;
    private bool _busy;
    private bool _checkingUpdates;
    private bool _disposed;

    public MacController()
    {
        var isNew = !File.Exists(_store.FilePath);
        _settings = _store.Load();
        if (isNew)
        {
            _settings.TranslateHotkey = MacDefaults.TranslateHotkey;
            _settings.ThesaurusHotkey = MacDefaults.ThesaurusHotkey;
            _settings.TranslateMouse = MacDefaults.TranslateMouse;
            _settings.ThesaurusMouse = MacDefaults.ThesaurusMouse;
            SaveSettings();
        }

        L.Use(_settings.UiCode);
        SecretProtector.MasterKey = KeychainKey.GetOrCreate;
        ApplyTheme();

        _http = HttpFactory.Create();
        _service = new TranslationService(_http, () => _settings, new LookupCache(TranslationService.DefaultCachePath));
        _currency = new CurrencyService(_http);
        _currency.RefreshCompleted += _ => Ui.Run(() => _popup?.OnRatesRefreshed());
        _capture = new TextCapture(() => _settings);
        _popup = CreatePopup();

        _hotkeys = new HotkeyManager();
        _hotkeys.Pressed += OnHotkey;
        _mouse = new MouseTap(() => _settings);
        _mouse.Triggered += OnMouse;

        _statusItem = NSStatusBar.SystemStatusBar.CreateStatusItem(NSStatusItemLength.Variable);
        if (_statusItem.Button is { } button)
        {
            if (NSImage.GetSystemSymbol("character.book.closed", "Milon") is { } image)
            {
                image.Template = true;
                button.Image = image;
            }
            else
            {
                button.Title = "Milon";
            }

            button.ToolTip = "Milon";
        }

        _statusItem.Menu = CreateMenu();
    }

    public void Start()
    {
        RegisterHotkeys(showProblems: true);
        if (!Accessibility.IsTrusted)
        {
            Accessibility.RequestTrust();
        }

        StartMouseTap();
        RefreshRatesIfStale();
        _hourly = NSTimer.CreateRepeatingScheduledTimer(TimeSpan.FromHours(1), _ =>
        {
            RefreshRatesIfStale();
            CheckForUpdatesIfDue();
        });
        CheckForUpdatesIfDue();

        if (!_settings.FirstRunTipShown)
        {
            _settings.FirstRunTipShown = true;
            SaveSettings();
            ShowHelp();
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _hourly?.Invalidate();
        _accessRetry?.Invalidate();
        _hotkeys.Dispose();
        _mouse.Dispose();
        _popup.Dispose();
        _service.FlushCache();
        NSStatusBar.SystemStatusBar.RemoveStatusItem(_statusItem);
        _http.Dispose();
    }

    private PopupController CreatePopup() =>
        new(_service, new ConverterEngine(_currency), () => _settings, OpenSettings, SaveSettings);

    private NSMenu CreateMenu()
    {
        var menu = new NSMenu { AutoEnablesItems = false };
        if (_update != null)
        {
            menu.AddItem(new NSMenuItem(L.F("Milon {0} is available (you have {1}). Open the download page?", _update.Version, AppInfo.Version),
                (_, _) => Ui.OpenUrl(_update.Url)));
            menu.AddItem(NSMenuItem.SeparatorItem);
        }

        menu.AddItem(new NSMenuItem(L.T("Look up…"), (_, _) => _popup.ShowPrompt(Ui.MouseTopLeft())));
        menu.AddItem(new NSMenuItem(L.T("Translate clipboard text"), (_, _) => TranslateClipboard()));
        menu.AddItem(new NSMenuItem(L.T("Converter…"), (_, _) => _popup.ShowLookup("", LookupMode.Convert, Ui.MouseTopLeft())));
        menu.AddItem(NSMenuItem.SeparatorItem);
        _pauseItem = new NSMenuItem(L.T("Pause shortcuts"), (_, _) => TogglePause()) { State = _paused ? NSCellStateValue.On : NSCellStateValue.Off };
        menu.AddItem(_pauseItem);
        menu.AddItem(new NSMenuItem(L.T("Settings…"), ",", (_, _) => OpenSettings()));
        menu.AddItem(new NSMenuItem(L.T("How to use"), (_, _) => ShowHelp()));
        if (!Accessibility.IsTrusted)
        {
            menu.AddItem(new NSMenuItem(L.T("Allow Accessibility access…"), (_, _) => Ui.OpenUrl(AccessibilitySettingsUrl)));
        }

        menu.AddItem(new NSMenuItem(L.T("Check for updates…"), async (_, _) => await CheckForUpdatesAsync(manual: true)));
        menu.AddItem(new NSMenuItem(L.T("Open data folder"), (_, _) => OpenDataFolder()));
        menu.AddItem(NSMenuItem.SeparatorItem);
        menu.AddItem(new NSMenuItem(L.T("Exit"), "q", (_, _) => NSApplication.SharedApplication.Terminate(NSApplication.SharedApplication)));
        return menu;
    }

    private void RebuildMenu() => _statusItem.Menu = CreateMenu();

    private async void OnHotkey(LookupMode mode)
    {
        if (_paused || _busy || _disposed)
        {
            return;
        }

        var anchor = Ui.MouseTopLeft();
        if (!Accessibility.IsTrusted)
        {
            AskForAccessibility(anchor);
            return;
        }

        _busy = true;
        try
        {
            _service.WarmUp(); // connects while the text is being read
            var text = await _capture.CaptureSelectionAsync(anchor);
            Ui.Run(() => ShowResult(text, mode, anchor));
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

    private async void OnMouse(LookupMode mode, CGPointD point)
    {
        if (_paused || _busy || _disposed)
        {
            return;
        }

        _busy = true;
        try
        {
            _service.WarmUp();
            var text = await _capture.CaptureAtPointAsync(point);
            Ui.Run(() => ShowResult(text, mode, point));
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

    private void ShowResult(string? text, LookupMode mode, CGPointD anchor)
    {
        if (_settings.AutoConvertNumbers && QuantityParser.LooksLikeQuantity(text))
        {
            _popup.ShowLookup(text!, LookupMode.Convert, anchor);
        }
        else if (TextUtil.ContainsLetter(text))
        {
            _popup.ShowLookup(text!, mode, anchor);
        }
        else if (TextUtil.ContainsLetterOrDigit(text))
        {
            _popup.ShowLookup(text!, LookupMode.Convert, anchor);
        }
        else
        {
            _popup.ShowPrompt(anchor, L.T("No text was found there. Select some text first, or type it below."));
        }
    }

    private void TranslateClipboard()
    {
        var text = NSPasteboard.GeneralPasteboard.GetStringForType(NSPasteboardType.String.GetConstant()!);
        ShowResult(text, LookupMode.Translate, Ui.MouseTopLeft());
    }

    private void AskForAccessibility(CGPointD anchor)
    {
        Accessibility.RequestTrust();
        _popup.ShowPrompt(anchor, L.T("Milon needs Accessibility access to read the selected text. Allow it in System Settings → Privacy & Security → Accessibility, then try again. Meanwhile, type the word below."));
    }

    /// <summary>The mouse tap needs Accessibility access; retry until the user grants it.</summary>
    private void StartMouseTap()
    {
        if (_mouse.TryStart())
        {
            return;
        }

        _accessRetry ??= NSTimer.CreateRepeatingScheduledTimer(TimeSpan.FromSeconds(3), timer =>
        {
            if (_disposed || _mouse.TryStart())
            {
                timer.Invalidate();
                _accessRetry = null;
                RebuildMenu(); // drops "Allow Accessibility access…"
            }
        });
    }

    private void RegisterHotkeys(bool showProblems)
    {
        _hotkeys.UnregisterAll();
        if (_paused)
        {
            return;
        }

        var problems = new[]
        {
            _hotkeys.Register(_settings.TranslateHotkey, LookupMode.Translate),
            _hotkeys.Register(_settings.ThesaurusHotkey, LookupMode.Thesaurus),
        }.OfType<string>().ToList();

        if (showProblems && problems.Count > 0)
        {
            Ui.Alert("Milon", string.Join(Environment.NewLine, problems));
        }
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _mouse.Paused = _paused;
        RegisterHotkeys(showProblems: false);
        if (_pauseItem != null)
        {
            _pauseItem.State = _paused ? NSCellStateValue.On : NSCellStateValue.Off;
        }
    }

    private void OpenSettings()
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.Show();
            return;
        }

        _settingsWindow = new SettingsWindowController(_settings, ApplySettings);
        _settingsWindow.Window.WillClose += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    /// <summary>Saves edited settings and applies them; returns a problem to show, or null.</summary>
    private string? ApplySettings(AppSettings edited)
    {
        var uiChanged = edited.UiCode != _settings.UiCode;
        var loginProblem = edited.StartWithWindows != LoginItem.IsEnabled ? LoginItem.Apply(edited.StartWithWindows) : null;
        _settings = edited;
        SaveSettings();
        ApplyTheme();
        RegisterHotkeys(showProblems: true);

        if (uiChanged)
        {
            L.Use(_settings.UiCode);
            var old = _popup;
            _popup = CreatePopup();
            old.Dispose();
        }

        RebuildMenu();
        return loginProblem;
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
        }
    }

    private void ApplyTheme()
    {
        NSApplication.SharedApplication.Appearance = _settings.Theme switch
        {
            "Light" => NSAppearance.GetAppearance(NSAppearance.NameAqua),
            "Dark" => NSAppearance.GetAppearance(NSAppearance.NameDarkAqua),
            _ => null,
        };
    }

    private void ShowHelp()
    {
        var translateKey = MacHotkey.TryParse(_settings.TranslateHotkey, out var t) ? t.Display : null;
        var thesaurusKey = MacHotkey.TryParse(_settings.ThesaurusHotkey, out var h) ? h.Display : null;
        var lines = new List<string>();
        if (translateKey != null)
        {
            lines.Add(_settings.MouseTriggersEnabled && _settings.TranslateMouse.Length > 0
                ? L.F("Translate: select text and press {0}, or {1} on a word.", translateKey, _settings.TranslateMouse)
                : L.F("Translate: select text and press {0}.", translateKey));
        }

        if (thesaurusKey != null)
        {
            lines.Add(_settings.MouseTriggersEnabled && _settings.ThesaurusMouse.Length > 0
                ? L.F("Thesaurus: {0}, or {1}.", thesaurusKey, _settings.ThesaurusMouse)
                : L.F("Thesaurus: {0}.", thesaurusKey));
        }

        lines.Add(L.T("Convert: the same shortcuts on a number, price or measurement (e.g. $25, 5 km, 72°F)."));
        lines.Add("");
        lines.Add(L.T("Milon reads the selected text through Accessibility. If macOS asks, allow Milon in System Settings → Privacy & Security → Accessibility."));
        Ui.Alert(L.T("How to use"), string.Join(Environment.NewLine, lines));
    }

    private void OpenDataFolder()
    {
        Directory.CreateDirectory(AppPaths.DataFolder);
        NSWorkspace.SharedWorkspace.OpenUrl(NSUrl.FromFilename(AppPaths.DataFolder));
    }

    private void RefreshRatesIfStale()
    {
        if (!_disposed && _currency.IsStale && !_currency.IsRefreshing)
        {
            _ = _currency.RefreshAsync();
        }
    }

    private void CheckForUpdatesIfDue()
    {
        if (!_disposed && UpdateChecker.IsDue(_settings, DateTime.UtcNow))
        {
            _ = CheckForUpdatesAsync(manual: false);
        }
    }

    /// <summary>Asks GitHub for the latest release. A newer one shows at the top of the menu; nothing is downloaded.</summary>
    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_checkingUpdates || _disposed)
        {
            return;
        }

        _checkingUpdates = true;
        UpdateInfo? latest = null;
        try
        {
            latest = await UpdateChecker.GetLatestAsync(_http);
        }
        catch (Exception ex)
        {
            if (manual)
            {
                AppPaths.Log("Checking for updates failed.", ex);
            }
        }
        finally
        {
            _checkingUpdates = false;
        }

        Ui.Run(() =>
        {
            var newer = latest != null && UpdateChecker.IsNewer(latest.Version, AppInfo.Version);
            if (latest != null)
            {
                _settings.LastUpdateCheckUtc = DateTime.UtcNow;
                if (newer)
                {
                    _settings.NotifiedUpdateVersion = latest.Version;
                }

                SaveSettings();
            }

            _update = newer ? latest : null;
            RebuildMenu();

            if (!manual)
            {
                return;
            }

            if (newer)
            {
                if (Ui.Confirm(L.F("Milon {0} is available (you have {1}). Open the download page?", latest!.Version, AppInfo.Version), "OK", L.T("Cancel")))
                {
                    Ui.OpenUrl(latest.Url);
                }
            }
            else
            {
                Ui.Alert(latest == null
                    ? L.T("Could not check for updates. Check the Internet connection and try again later.")
                    : L.F("You have the latest version of Milon ({0}).", AppInfo.Version));
            }
        });
    }
}
