using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Milon;

internal sealed class SettingsWindow : Window
{
    private const string None = "(none)";

    private static readonly string[] MousePresets =
    {
        "Ctrl+RightClick", "Ctrl+Shift+RightClick", "Ctrl+Alt+RightClick", "Ctrl+LeftClick",
        "Ctrl+MiddleClick", "MiddleClick", "X1Click", "X2Click", None,
    };

    private readonly AppSettings _original;
    private readonly HotkeyBox _translateKey;
    private readonly HotkeyBox _thesaurusKey;
    private readonly ComboBox _translateMouse;
    private readonly ComboBox _thesaurusMouse;
    private readonly ComboBox _theme;
    private readonly ComboBox _popupStyle;
    private readonly ComboBox _fontSize;
    private readonly ComboBox _maxSynonyms;
    private readonly CheckBox _mouseEnabled;
    private readonly CheckBox _doubleClick;
    private readonly CheckBox _restoreClipboard;
    private readonly CheckBox _closeOutside;
    private readonly CheckBox _startup;
    private readonly CheckBox _autoConvert;
    private readonly ComboBox _homeCurrency;
    private readonly ComboBox _provider;
    private readonly PasswordBox _azureKey;
    private readonly TextBox _azureRegion;
    private readonly Button _testAzure;
    private readonly TextBox _myMemoryEmail;

    public SettingsWindow(AppSettings current, string settingsPath, ImageSource? icon)
    {
        _original = current;
        Result = current.Clone();

        Title = "Milon – Settings";
        if (icon != null)
        {
            Icon = icon;
        }

        Width = 540;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 13;
        Topmost = true;

        // Native Windows 11 look; "System" follows the Windows light/dark app mode live.
        ThemeMode = ThemeHelper.ToThemeMode(current.Theme);
        SourceInitialized += (_, _) => ThemeHelper.ApplyTitleBar(this, ThemeHelper.IsDark(current.Theme));

        _translateKey = new HotkeyBox(current.TranslateHotkey);
        _thesaurusKey = new HotkeyBox(current.ThesaurusHotkey);
        _translateMouse = MouseCombo(current.TranslateMouse);
        _thesaurusMouse = MouseCombo(current.ThesaurusMouse);
        _mouseEnabled = Check("Enable mouse shortcuts", current.MouseTriggersEnabled);
        _doubleClick = Check("If the word can't be read directly, double-click it to select and copy it", current.UseDoubleClickFallback);
        _restoreClipboard = Check("Restore the clipboard after copying the selection", current.RestoreClipboard);
        _closeOutside = Check("Close the popup when clicking outside it", current.CloseWhenClickingOutside);
        _startup = Check("Start with Windows", current.StartWithWindows);
        _autoConvert = Check("Open the converter when the shortcut is used on a number, price or measurement", current.AutoConvertNumbers);

        // Tag holds the stored value: "" = follow the Windows region.
        _homeCurrency = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, MaxDropDownHeight = 360 };
        _homeCurrency.Items.Add(new ComboBoxItem { Content = $"Automatic (Windows region: {CurrencyCatalog.Home(null)})", Tag = "" });
        foreach (var info in CurrencyCatalog.All.Values.OrderBy(i => i.Code, StringComparer.Ordinal))
        {
            _homeCurrency.Items.Add(new ComboBoxItem { Content = $"{info.Code} – {info.Name}", Tag = info.Code });
        }

        SelectHomeCurrency(current.HomeCurrency);
        _theme = new ComboBox { Width = 140, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var choice in ThemeHelper.Choices)
        {
            _theme.Items.Add(choice);
        }

        _theme.SelectedItem = ThemeHelper.Normalize(current.Theme);

        // Tag holds the stored value ("Bridge", "Dictionary", "Ticket").
        _popupStyle = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var style in Enum.GetValues<PopupStyle>())
        {
            _popupStyle.Items.Add(new ComboBoxItem { Content = PopupStyles.DisplayName(style), Tag = style.ToString() });
        }

        SelectPopupStyle(current.PopupStyle);
        _fontSize = NumberCombo(new[] { 12, 13, 14, 15, 16, 18, 20 }, (int)Math.Round(current.PopupFontSize));
        _maxSynonyms = NumberCombo(new[] { 5, 10, 15, 20, 30, 50 }, current.MaxSynonymsPerGroup);

        // Tag holds the stored value ("Google" or "Azure").
        _provider = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
        _provider.Items.Add(new ComboBoxItem { Content = "Google Translate (free, no key)", Tag = TranslationProviders.Google });
        _provider.Items.Add(new ComboBoxItem { Content = "Azure Translator (your key)", Tag = TranslationProviders.Azure });
        SelectProvider(current.TranslationProvider);
        _azureKey = new PasswordBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, Password = current.AzureTranslatorKey };
        _azureRegion = new TextBox { Width = 140, Text = current.AzureTranslatorRegion, ToolTip = "The resource's location, e.g. westeurope. Leave empty for a Global resource." };
        _testAzure = new Button { Content = "Test key", Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 2, 10, 2) };
        _testAzure.Click += async (_, _) => await TestAzureAsync();
        _myMemoryEmail = new TextBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, Text = current.MyMemoryEmail };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var row = 0;

        void AddRow(string label, FrameworkElement control)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var text = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 12, 4) };
            Grid.SetRow(text, row);
            grid.Children.Add(text);
            control.Margin = new Thickness(0, 4, 0, 4);
            Grid.SetRow(control, row);
            Grid.SetColumn(control, 1);
            grid.Children.Add(control);
            row++;
        }

        void AddFull(FrameworkElement element)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(element, row);
            Grid.SetColumnSpan(element, 2);
            grid.Children.Add(element);
            row++;
        }

        AddFull(Heading("Keyboard shortcuts (select text, then press)"));
        AddRow("Translate:", _translateKey);
        AddRow("Thesaurus:", _thesaurusKey);
        AddFull(Hint("Click a box and press the new combination. Backspace clears it (disables the shortcut)."));

        AddFull(Heading("Mouse shortcuts (point at a word, then click)"));
        AddFull(_mouseEnabled);
        AddRow("Translate:", _translateMouse);
        AddRow("Thesaurus:", _thesaurusMouse);
        AddFull(Hint("Format: [Ctrl+][Alt+][Shift+][Win+]LeftClick | RightClick | MiddleClick | X1Click | X2Click. Plain left/right clicks need a modifier."));

        AddFull(Heading("Behavior"));
        AddFull(_doubleClick);
        AddFull(_restoreClipboard);
        AddFull(_closeOutside);
        AddFull(_startup);
        AddRow("Popup style:", _popupStyle);
        AddRow("Theme:", _theme);
        AddFull(Hint("System follows Windows (Settings → Personalization → Colors → app mode)."));
        AddRow("Popup font size:", _fontSize);
        AddRow("Synonyms per group:", _maxSynonyms);

        AddFull(Heading("Converter"));
        AddFull(_autoConvert);
        AddRow("Home currency:", _homeCurrency);
        AddFull(Hint("Prices are converted to the home currency (and from it to US dollars). Rates update daily; use “Update rates” in the converter to refresh now."));

        AddFull(Heading("Translation sources"));
        AddRow("Main source:", _provider);
        AddRow("Azure key:", _azureKey);
        var regionRow = new StackPanel { Orientation = Orientation.Horizontal };
        regionRow.Children.Add(_azureRegion);
        regionRow.Children.Add(_testAzure);
        AddRow("Azure region:", regionRow);
        AddFull(Hint("Optional. A free Azure Translator resource (F0 tier: 2 million characters a month) gives Milon a quota of its own. "
            + "In the Azure portal create a “Translator” resource, then copy a key and the location from “Keys and Endpoint”. "
            + "The key is stored encrypted for your Windows user."));
        AddRow("MyMemory e-mail:", _myMemoryEmail);
        AddFull(Hint("When Google Translate limits requests, Milon switches automatically to Azure (if a key is set), then to Wiktionary and MyMemory. "
            + "An e-mail address (optional) raises MyMemory's free limit from 5,000 to 50,000 characters a day."));

        AddFull(Hint($"Settings file: {settingsPath}"));

        var save = new Button { Content = "Save", IsDefault = true, MinWidth = 84, Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
        save.Click += (_, _) => OnSave();
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 84, Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
        var defaults = new Button { Content = "Restore defaults", Padding = new Thickness(10, 3, 10, 3) };
        defaults.Click += (_, _) => LoadValues(new AppSettings());

        var buttons = new DockPanel { Margin = new Thickness(0, 14, 0, 0), LastChildFill = false };
        DockPanel.SetDock(defaults, Dock.Left);
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(save, Dock.Right);
        buttons.Children.Add(defaults);
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);
        AddFull(buttons);

        // Scrolls on small screens now that the window has more sections.
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = SystemParameters.WorkArea.Height - 60,
            Content = new Border { Padding = new Thickness(18, 12, 18, 16), Child = grid },
        };
    }

    public AppSettings Result { get; private set; }

    private void LoadValues(AppSettings s)
    {
        _translateKey.Text = s.TranslateHotkey;
        _thesaurusKey.Text = s.ThesaurusHotkey;
        _translateMouse.Text = string.IsNullOrWhiteSpace(s.TranslateMouse) ? None : s.TranslateMouse;
        _thesaurusMouse.Text = string.IsNullOrWhiteSpace(s.ThesaurusMouse) ? None : s.ThesaurusMouse;
        _mouseEnabled.IsChecked = s.MouseTriggersEnabled;
        _doubleClick.IsChecked = s.UseDoubleClickFallback;
        _restoreClipboard.IsChecked = s.RestoreClipboard;
        _closeOutside.IsChecked = s.CloseWhenClickingOutside;
        _startup.IsChecked = s.StartWithWindows;
        _theme.SelectedItem = ThemeHelper.Normalize(s.Theme);
        SelectPopupStyle(s.PopupStyle);
        _autoConvert.IsChecked = s.AutoConvertNumbers;
        SelectHomeCurrency(s.HomeCurrency);
        _fontSize.SelectedItem = (int)Math.Round(s.PopupFontSize);
        _maxSynonyms.SelectedItem = s.MaxSynonymsPerGroup;
        // The Azure key, region and e-mail are credentials, not preferences, so "Restore defaults" keeps them.
        SelectProvider(s.TranslationProvider);
    }

    private void OnSave()
    {
        var translateKey = _translateKey.Text.Trim();
        var thesaurusKey = _thesaurusKey.Text.Trim();
        var translateMouse = NormalizeMouse(_translateMouse.Text);
        var thesaurusMouse = NormalizeMouse(_thesaurusMouse.Text);

        var e1 = ValidateHotkey("Translate shortcut", translateKey, out var k1);
        var e2 = ValidateHotkey("Thesaurus shortcut", thesaurusKey, out var k2);
        var e3 = ValidateMouse("Translate mouse shortcut", translateMouse, out var m1);
        var e4 = ValidateMouse("Thesaurus mouse shortcut", thesaurusMouse, out var m2);
        var error = e1 ?? e2 ?? e3 ?? e4;

        if (error == null && k1 != null && k1 == k2)
        {
            error = "Translate and Thesaurus cannot use the same keyboard shortcut.";
        }

        if (error == null && m1 != null && m1 == m2)
        {
            error = "Translate and Thesaurus cannot use the same mouse shortcut.";
        }

        var provider = TranslationProviders.Normalize((_provider.SelectedItem as ComboBoxItem)?.Tag as string);
        var azureKey = _azureKey.Password.Trim();
        var email = _myMemoryEmail.Text.Trim();
        if (error == null && provider == TranslationProviders.Azure && azureKey.Length == 0)
        {
            error = "Enter an Azure Translator key to use Azure as the main source, or choose Google Translate.";
        }

        if (error == null && email.Length > 0 && (!email.Contains('@') || email.Contains(' ')))
        {
            error = $"\"{email}\" is not a valid e-mail address.";
        }

        if (error != null)
        {
            MessageBox.Show(this, error, "Milon", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var result = _original.Clone();
        result.TranslateHotkey = k1?.ToString() ?? "";
        result.ThesaurusHotkey = k2?.ToString() ?? "";
        result.TranslateMouse = m1?.ToString() ?? "";
        result.ThesaurusMouse = m2?.ToString() ?? "";
        result.MouseTriggersEnabled = _mouseEnabled.IsChecked == true;
        result.UseDoubleClickFallback = _doubleClick.IsChecked == true;
        result.RestoreClipboard = _restoreClipboard.IsChecked == true;
        result.CloseWhenClickingOutside = _closeOutside.IsChecked == true;
        result.StartWithWindows = _startup.IsChecked == true;
        result.Theme = ThemeHelper.Normalize(_theme.SelectedItem as string);
        result.PopupStyle = PopupStyles.Parse((_popupStyle.SelectedItem as ComboBoxItem)?.Tag as string).ToString();
        result.AutoConvertNumbers = _autoConvert.IsChecked == true;
        result.HomeCurrency = (_homeCurrency.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
        result.PopupFontSize = _fontSize.SelectedItem is int size ? size : 14;
        result.MaxSynonymsPerGroup = _maxSynonyms.SelectedItem is int max ? max : 15;
        result.TranslationProvider = provider;
        result.AzureTranslatorKey = azureKey;
        result.AzureTranslatorRegion = _azureRegion.Text.Trim();
        result.MyMemoryEmail = email;
        Result = result;
        DialogResult = true;
    }

    private void SelectProvider(string? value)
    {
        var wanted = TranslationProviders.Normalize(value);
        _provider.SelectedItem = _provider.Items.OfType<ComboBoxItem>().First(i => (i.Tag as string) == wanted);
    }

    private async Task TestAzureAsync()
    {
        var key = _azureKey.Password.Trim();
        if (key.Length == 0)
        {
            MessageBox.Show(this, "Enter the Azure Translator key first.", "Milon", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var label = _testAzure.Content;
        _testAzure.IsEnabled = false;
        _testAzure.Content = "Testing…";
        try
        {
            using var http = HttpFactory.Create();
            var error = await new AzureTranslatorClient(http).TestAsync(key, _azureRegion.Text.Trim(), CancellationToken.None);
            MessageBox.Show(this, error ?? "The Azure Translator key works.", "Milon", MessageBoxButton.OK,
                error == null ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        finally
        {
            _testAzure.Content = label;
            _testAzure.IsEnabled = true;
        }
    }

    private void SelectPopupStyle(string? value)
    {
        var wanted = PopupStyles.Parse(value).ToString();
        _popupStyle.SelectedItem = _popupStyle.Items.OfType<ComboBoxItem>().First(i => (i.Tag as string) == wanted);
    }

    private void SelectHomeCurrency(string? code)
    {
        var wanted = (code ?? "").Trim().ToUpperInvariant();
        _homeCurrency.SelectedItem = _homeCurrency.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as string) == wanted)
            ?? _homeCurrency.Items[0];
    }

    private static string? ValidateHotkey(string name, string text, out HotkeyCombo? combo)
    {
        combo = null;
        if (text.Length == 0)
        {
            return null;
        }

        if (!HotkeyCombo.TryParse(text, out var parsed))
        {
            return $"{name}: \"{text}\" is not a valid key combination.";
        }

        if (!parsed.IsSafe)
        {
            return $"{name}: add Ctrl, Alt, Shift or Win to \"{text}\" (only F-keys may be used alone).";
        }

        combo = parsed;
        return null;
    }

    private static string? ValidateMouse(string name, string text, out MouseTrigger? trigger)
    {
        trigger = null;
        if (text.Length == 0)
        {
            return null;
        }

        if (!MouseTrigger.TryParse(text, out var parsed))
        {
            return $"{name}: \"{text}\" is not valid. Example: Ctrl+RightClick.";
        }

        if (!parsed.IsSafe)
        {
            return $"{name}: a plain left/right click would break normal mouse use; add Ctrl, Alt, Shift or Win.";
        }

        trigger = parsed;
        return null;
    }

    private static string NormalizeMouse(string? text)
    {
        var t = (text ?? "").Trim();
        return t.Equals(None, StringComparison.OrdinalIgnoreCase) ? "" : t;
    }

    private static ComboBox MouseCombo(string value)
    {
        var combo = new ComboBox { IsEditable = true };
        foreach (var preset in MousePresets)
        {
            combo.Items.Add(preset);
        }

        combo.Text = string.IsNullOrWhiteSpace(value) ? None : value;
        return combo;
    }

    private static ComboBox NumberCombo(int[] values, int selected)
    {
        var combo = new ComboBox { Width = 90, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var v in values)
        {
            combo.Items.Add(v);
        }

        if (!values.Contains(selected))
        {
            combo.Items.Add(selected);
        }

        combo.SelectedItem = selected;
        return combo;
    }

    private static CheckBox Check(string text, bool value) => new()
    {
        Content = text,
        IsChecked = value,
        Margin = new Thickness(0, 4, 0, 4),
    };

    private static TextBlock Heading(string text) => new()
    {
        Text = text,
        FontWeight = FontWeights.SemiBold,
        Margin = new Thickness(0, 12, 0, 4),
    };

    private static TextBlock Hint(string text) => new()
    {
        Text = text,
        Foreground = Brushes.Gray,
        FontSize = 11.5,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 2, 0, 4),
    };
}

/// <summary>Read-only text box that records the key combination pressed while it has focus.</summary>
internal sealed class HotkeyBox : TextBox
{
    public HotkeyBox(string initial)
    {
        Text = initial;
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        Padding = new Thickness(4, 2, 4, 2);
        ToolTip = "Click here and press the key combination. Backspace or Delete clears it.";
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key,
        };
        var modifiers = Keyboard.Modifiers;

        // Let dialog navigation keys through when pressed without modifiers.
        if (modifiers == ModifierKeys.None && key is Key.Tab or Key.Enter or Key.Escape)
        {
            return;
        }

        e.Handled = true;
        if (modifiers == ModifierKeys.None && key is Key.Back or Key.Delete)
        {
            Text = "";
            return;
        }

        if (key == Key.None || HotkeyCombo.IsModifierKey(key))
        {
            return;
        }

        Text = new HotkeyCombo(modifiers, key).ToString();
    }
}
