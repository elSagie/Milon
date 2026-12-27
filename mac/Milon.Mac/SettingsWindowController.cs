using AppKit;

namespace Milon.Mac;

/// <summary>Settings: languages, shortcuts, behavior and translation sources, in one window. It edits a copy; Save applies it.</summary>
internal sealed class SettingsWindowController
{
    private const double Width = 560;
    private const double LabelWidth = 200;
    private const double RowHeight = 30;

    private readonly AppSettings _settings;
    private readonly Func<AppSettings, string?> _save;
    private readonly NSWindow _window;
    private readonly FlippedView _content;
    private readonly IReadOnlyList<Lang> _languages = Lang.All.Where(l => !l.IsAuto).OrderBy(l => l.EnglishName, StringComparer.Ordinal).ToList();
    private readonly IReadOnlyList<Lang> _uiLanguages = L.Available;
    private double _y = 16;

    private readonly NSPopUpButton _my;
    private readonly NSPopUpButton _other;
    private readonly NSPopUpButton _ui;
    private readonly NSTextField _translateKey;
    private readonly NSTextField _thesaurusKey;
    private readonly NSTextField _translateMouse;
    private readonly NSTextField _thesaurusMouse;
    private readonly NSButton _mouseEnabled;
    private readonly NSButton _doubleClick;
    private readonly NSButton _restoreClipboard;
    private readonly NSButton _closeOutside;
    private readonly NSButton _autoConvert;
    private readonly NSButton _openAtLogin;
    private readonly NSButton _checkUpdates;
    private readonly NSPopUpButton _theme;
    private readonly NSPopUpButton _provider;
    private readonly NSSecureTextField _azureKey;
    private readonly NSTextField _azureRegion;
    private readonly NSTextField _myMemoryEmail;

    /// <param name="save">Applies the edited settings; returns a problem to show (the window stays open), or null.</param>
    public SettingsWindowController(AppSettings settings, Func<AppSettings, string?> save)
    {
        _settings = settings.Clone();
        _save = save;
        _window = new NSWindow(Ui.Rect(0, 0, Width, 720), NSWindowStyle.Titled | NSWindowStyle.Closable, NSBackingStore.Buffered, false)
        {
            Title = "Milon – " + L.T("Settings…").TrimEnd('…'),
        };
        _window.ReleaseWhenClosed(false);
        _content = new FlippedView(Ui.Rect(0, 0, Width, 720));
        _window.ContentView = _content;

        Section(L.T("Languages & shortcuts"));
        _my = LanguagePopup(L.T("My language:"), _languages, _settings.My);
        _other = LanguagePopup(L.T("Translate into:"), _languages, _settings.Other);
        _ui = Popup(L.T("Milon's language:"), new[] { L.T("Same as My language") }.Concat(_uiLanguages.Select(l => l.NativeName)).ToArray(),
            string.IsNullOrWhiteSpace(_settings.UiLanguage) ? 0 : IndexOf(_uiLanguages, Lang.Find(_settings.UiLanguage)) + 1);
        _translateKey = Field(L.T("Translate shortcut"), _settings.TranslateHotkey, "Ctrl+Option+T");
        _thesaurusKey = Field(L.T("Thesaurus shortcut"), _settings.ThesaurusHotkey, "Ctrl+Option+S");
        _translateMouse = Field(L.T("Translate mouse shortcut"), _settings.TranslateMouse, "Option+RightClick");
        _thesaurusMouse = Field(L.T("Thesaurus mouse shortcut"), _settings.ThesaurusMouse, "Option+Shift+RightClick");
        Note(L.T("Modifiers: Ctrl, Option, Shift, Cmd. Keys: A–Z, 0–9, F1–F20, Space. Empty turns a shortcut off."));

        Section(L.T("Behavior & converter"));
        _mouseEnabled = Check(L.T("Mouse shortcuts"), _settings.MouseTriggersEnabled);
        _doubleClick = Check(L.T("If the word can't be read directly, select it with a double-click and copy it"), _settings.UseDoubleClickFallback);
        _restoreClipboard = Check(L.T("Restore the clipboard after copying the selection"), _settings.RestoreClipboard);
        _closeOutside = Check(L.T("Close the popup when clicking outside it"), _settings.CloseWhenClickingOutside);
        _autoConvert = Check(L.T("Open the converter for numbers, prices and measurements"), _settings.AutoConvertNumbers);
        _openAtLogin = Check(L.T("Open at login"), LoginItem.IsEnabled);
        _checkUpdates = Check(L.T("Check for new versions once a day"), _settings.CheckForUpdates);
        var themes = new[] { "System", "Light", "Dark" };
        _theme = Popup(L.T("Theme:"), themes.Select(L.T).ToArray(), Math.Max(0, Array.IndexOf(themes, _settings.Theme)));

        Section(L.T("Translation sources"));
        var providers = new[] { TranslationProviders.Google, TranslationProviders.Azure };
        _provider = Popup(L.T("Translation sources:"), new[] { "Google Translate", "Azure Translator" },
            TranslationProviders.Normalize(_settings.TranslationProvider) == TranslationProviders.Azure ? 1 : 0);
        _azureKey = new NSSecureTextField { PlaceholderString = _settings.HasAzureKey ? "••••••••" : "" };
        Row("Azure Translator key", _azureKey);
        _azureRegion = Field("Azure region", _settings.AzureTranslatorRegion, "westeurope");
        _myMemoryEmail = Field("MyMemory e-mail", _settings.MyMemoryEmail, "");

        _y += 12;
        var cancel = new NSButton(Ui.Rect(Width - 220, _y, 100, 30)) { Title = L.T("Cancel"), BezelStyle = NSBezelStyle.Rounded };
        cancel.Activated += (_, _) => _window.Close();
        var saveButton = new NSButton(Ui.Rect(Width - 116, _y, 100, 30)) { Title = L.T("Save"), BezelStyle = NSBezelStyle.Rounded, KeyEquivalent = "\r" };
        saveButton.Activated += (_, _) => Save(providers);
        _content.AddSubview(cancel);
        _content.AddSubview(saveButton);
        _y += 46;

        _content.Frame = Ui.Rect(0, 0, Width, _y);
        _window.SetContentSize(Ui.Size(Width, _y));
        _window.Center();
    }

    public NSWindow Window => _window;

    public void Show()
    {
        Ui.Activate();
        _window.MakeKeyAndOrderFront(null);
    }

    private void Save(string[] providers)
    {
        var s = _settings;
        s.MyLanguage = _languages[(int)_my.IndexOfSelectedItem].Code;
        s.OtherLanguage = _languages[(int)_other.IndexOfSelectedItem].Code;
        s.UiLanguage = _ui.IndexOfSelectedItem <= 0 ? "" : _uiLanguages[(int)_ui.IndexOfSelectedItem - 1].Code;
        s.TranslateHotkey = Normalize(_translateKey.StringValue);
        s.ThesaurusHotkey = Normalize(_thesaurusKey.StringValue);
        s.TranslateMouse = Normalize(_translateMouse.StringValue);
        s.ThesaurusMouse = Normalize(_thesaurusMouse.StringValue);
        s.MouseTriggersEnabled = IsOn(_mouseEnabled);
        s.UseDoubleClickFallback = IsOn(_doubleClick);
        s.RestoreClipboard = IsOn(_restoreClipboard);
        s.CloseWhenClickingOutside = IsOn(_closeOutside);
        s.AutoConvertNumbers = IsOn(_autoConvert);
        s.StartWithWindows = IsOn(_openAtLogin);
        s.CheckForUpdates = IsOn(_checkUpdates);
        s.Theme = new[] { "System", "Light", "Dark" }[(int)Math.Max(0, _theme.IndexOfSelectedItem)];
        s.TranslationProvider = providers[(int)Math.Max(0, _provider.IndexOfSelectedItem)];
        if (_azureKey.StringValue.Trim().Length > 0)
        {
            s.AzureTranslatorKey = _azureKey.StringValue;
        }

        s.AzureTranslatorRegion = _azureRegion.StringValue.Trim();
        s.MyMemoryEmail = _myMemoryEmail.StringValue.Trim();

        if ((Validate(s) ?? _save(s.Clone())) is { } problem)
        {
            Ui.Alert(problem);
            return;
        }

        _window.Close();
    }

    /// <summary>Shortcuts must parse, be safe and not repeat.</summary>
    internal static string? Validate(AppSettings s)
    {
        foreach (var key in new[] { s.TranslateHotkey, s.ThesaurusHotkey }.Where(k => k.Length > 0))
        {
            if (!MacHotkey.TryParse(key, out var hotkey) || !hotkey.IsSafe)
            {
                return L.F("The shortcut \"{0}\" is not valid.", key);
            }
        }

        foreach (var mouse in new[] { s.TranslateMouse, s.ThesaurusMouse }.Where(m => m.Length > 0))
        {
            if (!MacMouseTrigger.TryParse(mouse, out var trigger) || !trigger.IsSafe)
            {
                return L.F("The shortcut \"{0}\" is not valid.", mouse);
            }
        }

        if (s.TranslateHotkey.Length > 0 && MacHotkey.TryParse(s.TranslateHotkey, out var a) && MacHotkey.TryParse(s.ThesaurusHotkey, out var b)
            && a.Modifiers == b.Modifiers && a.KeyCode == b.KeyCode)
        {
            return L.T("Translate and Thesaurus cannot use the same keyboard shortcut.");
        }

        if (s.TranslateMouse.Length > 0 && MacMouseTrigger.TryParse(s.TranslateMouse, out var m1)
            && MacMouseTrigger.TryParse(s.ThesaurusMouse, out var m2) && m1 == m2)
        {
            return L.T("Translate and Thesaurus cannot use the same mouse shortcut.");
        }

        return null;
    }

    /// <summary>"ctrl + option + t" → "Ctrl+Option+T", so settings.json stays tidy.</summary>
    private static string Normalize(string text)
    {
        text = text.Trim();
        if (MacHotkey.TryParse(text, out var hotkey))
        {
            return hotkey.ToString();
        }

        return MacMouseTrigger.TryParse(text, out var trigger) ? trigger.ToString() : text;
    }

    private static bool IsOn(NSButton check) => check.State == NSCellStateValue.On;

    private void Section(string title)
    {
        if (_y > 20)
        {
            _y += 10;
        }

        var label = Ui.Label(title, 13, bold: true);
        label.Frame = Ui.Rect(20, _y, Width - 40, 20);
        _content.AddSubview(label);
        _y += 26;
    }

    private void Note(string text)
    {
        var label = Ui.Label(text, 11);
        label.TextColor = NSColor.SecondaryLabel;
        label.Frame = Ui.Rect(20 + LabelWidth, _y - 4, Width - 40 - LabelWidth, 30);
        label.LineBreakMode = NSLineBreakMode.ByWordWrapping;
        _content.AddSubview(label);
        _y += 30;
    }

    private void Row(string title, NSView control)
    {
        var label = Ui.Label(title);
        label.Frame = Ui.Rect(20, _y + 3, LabelWidth - 8, 20);
        label.Alignment = NSTextAlignment.Right;
        control.Frame = Ui.Rect(20 + LabelWidth, _y, Width - 40 - LabelWidth, 24);
        _content.AddSubview(label);
        _content.AddSubview(control);
        _y += RowHeight;
    }

    private NSTextField Field(string title, string value, string placeholder)
    {
        var field = new NSTextField { StringValue = value ?? "", PlaceholderString = placeholder };
        Row(title, field);
        return field;
    }

    private NSPopUpButton Popup(string title, string[] items, int selected)
    {
        var popup = new NSPopUpButton(Ui.Rect(0, 0, 100, 24), false);
        popup.AddItems(items);
        popup.SelectItem(Math.Clamp(selected, 0, Math.Max(0, items.Length - 1)));
        Row(title, popup);
        return popup;
    }

    private NSPopUpButton LanguagePopup(string title, IReadOnlyList<Lang> languages, Lang selected) =>
        Popup(title, languages.Select(l => l.NativeName == l.EnglishName ? l.EnglishName : $"{l.EnglishName} – {l.NativeName}").ToArray(),
            Math.Max(0, IndexOf(languages, selected)));

    private NSButton Check(string title, bool on)
    {
        var check = new NSButton(Ui.Rect(20 + LabelWidth, _y, Width - 40 - LabelWidth, 22)) { Title = title };
        check.SetButtonType(NSButtonType.Switch);
        check.State = on ? NSCellStateValue.On : NSCellStateValue.Off;
        _content.AddSubview(check);
        _y += 26;
        return check;
    }

    private static int IndexOf(IReadOnlyList<Lang> list, Lang? lang)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] == lang)
            {
                return i;
            }
        }

        return -1;
    }
}
