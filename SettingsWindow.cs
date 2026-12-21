using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Milon;

internal sealed class SettingsWindow : Window
{
    private static string None => L.T("(none)");

    private static readonly string[] MousePresets =
    {
        "Ctrl+RightClick", "Ctrl+Shift+RightClick", "Ctrl+Alt+RightClick", "Ctrl+LeftClick",
        "Ctrl+MiddleClick", "MiddleClick", "X1Click", "X2Click", "",
    };

    private readonly AppSettings _original;
    private readonly ComboBox _myLanguage;
    private readonly ComboBox _otherLanguage;
    private readonly ComboBox _uiLanguage;
    private readonly HotkeyBox _translateKey;
    private readonly HotkeyBox _thesaurusKey;
    private readonly ComboBox _translateMouse;
    private readonly ComboBox _thesaurusMouse;
    private readonly ComboBox _theme;
    private readonly ComboBox _popupStyle;
    private readonly ComboBox _fontSize;
    private readonly ComboBox _maxSynonyms;
    private readonly CheckBox _mouseEnabled;
    private readonly CheckBox _ocr;
    private readonly CheckBox _doubleClick;
    private readonly CheckBox _restoreClipboard;
    private readonly CheckBox _closeOutside;
    private readonly CheckBox _startup;
    private readonly CheckBox _checkUpdates;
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

        Title = L.T("Milon – Settings");
        if (icon != null)
        {
            Icon = icon;
        }

        Width = 580;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 13;
        Topmost = true;
        FlowDirection = L.Flow;

        // Native Windows 11 look; "System" follows the Windows light/dark app mode live.
        ThemeMode = ThemeHelper.ToThemeMode(current.Theme);
        SourceInitialized += (_, _) => ThemeHelper.ApplyTitleBar(this, ThemeHelper.IsDark(current.Theme));

        // Tag holds the stored language code.
        _myLanguage = LanguageCombo(Lang.All);
        _otherLanguage = LanguageCombo(Lang.All);
        _uiLanguage = LanguageCombo(L.Available);
        _uiLanguage.Items.Insert(0, new ComboBoxItem { Content = L.T("Same as My language"), Tag = "" });
        SelectLanguages(current);

        _translateKey = new HotkeyBox(current.TranslateHotkey);
        _thesaurusKey = new HotkeyBox(current.ThesaurusHotkey);
        _translateMouse = MouseCombo(current.TranslateMouse);
        _thesaurusMouse = MouseCombo(current.ThesaurusMouse);
        _mouseEnabled = Check(L.T("Enable mouse shortcuts"), current.MouseTriggersEnabled);
        _ocr = Check(L.T("If the word can't be read directly, read it from the screen (OCR)"), current.UseOcrFallback);
        _doubleClick = Check(L.T("If the word can't be read directly, double-click it to select and copy it"), current.UseDoubleClickFallback);
        _restoreClipboard = Check(L.T("Restore the clipboard after copying the selection"), current.RestoreClipboard);
        _closeOutside = Check(L.T("Close the popup when clicking outside it"), current.CloseWhenClickingOutside);
        _startup = Check(L.T("Start with Windows"), current.StartWithWindows);
        _checkUpdates = Check(L.T("Tell me when a new version is available (checks GitHub once a day)"), current.CheckForUpdates);
        _autoConvert = Check(L.T("Open the converter when the shortcut is used on a number, price or measurement"), current.AutoConvertNumbers);

        // Tag holds the stored value: "" = follow the Windows region.
        _homeCurrency = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, MaxDropDownHeight = 360 };
        _homeCurrency.Items.Add(new ComboBoxItem { Content = L.F("Automatic (Windows region: {0})", CurrencyCatalog.Home(null)), Tag = "" });
        foreach (var info in CurrencyCatalog.All.Values.OrderBy(i => i.Code, StringComparer.Ordinal))
        {
            _homeCurrency.Items.Add(new ComboBoxItem { Content = $"{info.Code} – {info.Name}", Tag = info.Code });
        }

        SelectHomeCurrency(current.HomeCurrency);
        // Tag holds the stored value ("System", "Light", "Dark").
        _theme = new ComboBox { Width = 140, HorizontalAlignment = HorizontalAlignment.Left };
        foreach (var choice in ThemeHelper.Choices)
        {
            _theme.Items.Add(new ComboBoxItem { Content = ThemeHelper.DisplayName(choice), Tag = choice });
        }

        SelectTheme(current.Theme);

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
        _provider.Items.Add(new ComboBoxItem { Content = L.T("Google Translate (free, no key)"), Tag = TranslationProviders.Google });
        _provider.Items.Add(new ComboBoxItem { Content = L.T("Azure Translator (your key)"), Tag = TranslationProviders.Azure });
        SelectProvider(current.TranslationProvider);
        _azureKey = new PasswordBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, Password = current.AzureTranslatorKey, FlowDirection = FlowDirection.LeftToRight };
        _azureRegion = new TextBox { Width = 140, Text = current.AzureTranslatorRegion, FlowDirection = FlowDirection.LeftToRight, ToolTip = L.T("The resource's location, e.g. westeurope. Leave empty for a Global resource.") };
        _testAzure = new Button { Content = L.T("Test key"), Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 2, 10, 2) };
        _testAzure.Click += async (_, _) => await TestAzureAsync();
        _myMemoryEmail = new TextBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, Text = current.MyMemoryEmail, FlowDirection = FlowDirection.LeftToRight };

        var pages = new List<(string Header, Grid Page)>();
        Grid grid = null!;

        void NewPage(string header)
        {
            grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pages.Add((header, grid));
        }

        void AddRow(string label, FrameworkElement control)
        {
            var row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var text = new TextBlock
            {
                Text = label,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 12, 4),
                // Long translated labels wrap instead of pushing the controls out of the window.
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 190,
            };
            Grid.SetRow(text, row);
            grid.Children.Add(text);
            control.Margin = new Thickness(0, 4, 0, 4);
            Grid.SetRow(control, row);
            Grid.SetColumn(control, 1);
            grid.Children.Add(control);
        }

        void AddFull(FrameworkElement element)
        {
            var row = grid.RowDefinitions.Count;
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(element, row);
            Grid.SetColumnSpan(element, 2);
            grid.Children.Add(element);
        }

        void AddHeading(string text)
        {
            var heading = Heading(text);
            if (grid.RowDefinitions.Count == 0)
            {
                heading.Margin = new Thickness(0, 2, 0, 4);
            }

            AddFull(heading);
        }

        NewPage(L.T("Languages & shortcuts"));
        AddHeading(L.T("Languages"));
        AddRow(L.T("My language:"), _myLanguage);
        AddRow(L.T("Translate into:"), _otherLanguage);
        AddFull(Hint(L.T("Text in My language is translated into the other language. Text in any other language is translated into My language.")));
        AddRow(L.T("Milon's language:"), _uiLanguage);
        AddFull(Hint(L.T("The language of Milon's menus, popup and settings. UI translations other than English are machine-made and open to review.")));

        AddHeading(L.T("Keyboard shortcuts (select text, then press)"));
        AddRow(L.T("Translate:"), _translateKey);
        AddRow(L.T("Thesaurus:"), _thesaurusKey);
        AddFull(Hint(L.T("Click a box and press the new combination. Backspace clears it (disables the shortcut).")));

        AddHeading(L.T("Mouse shortcuts (point at a word, then click)"));
        AddFull(_mouseEnabled);
        AddRow(L.T("Translate:"), _translateMouse);
        AddRow(L.T("Thesaurus:"), _thesaurusMouse);
        AddFull(Hint(L.T("Format: [Ctrl+][Alt+][Shift+][Win+]LeftClick | RightClick | MiddleClick | X1Click | X2Click. Plain left/right clicks need a modifier.")));

        NewPage(L.T("Behavior & converter"));
        AddHeading(L.T("Behavior"));
        AddFull(_ocr);
        AddFull(_doubleClick);
        AddFull(_restoreClipboard);
        AddFull(_closeOutside);
        AddFull(_startup);
        if (UpdateChecker.IsAvailable)
        {
            // The Store package is updated by the Store.
            AddFull(_checkUpdates);
        }

        AddRow(L.T("Popup style:"), _popupStyle);
        AddRow(L.T("Theme:"), _theme);
        AddFull(Hint(L.T("System follows Windows (Settings → Personalization → Colors → app mode).")));
        AddRow(L.T("Popup font size:"), _fontSize);
        AddRow(L.T("Synonyms per group:"), _maxSynonyms);

        AddHeading(L.T("Converter"));
        AddFull(_autoConvert);
        AddRow(L.T("Home currency:"), _homeCurrency);
        AddFull(Hint(L.T("Prices are converted to the home currency (and from it to US dollars). Rates update daily; use “Update rates” in the converter to refresh now.")));

        NewPage(L.T("Translation sources"));
        AddRow(L.T("Main source:"), _provider);
        AddRow(L.T("Azure key:"), _azureKey);
        var regionRow = new StackPanel { Orientation = Orientation.Horizontal };
        regionRow.Children.Add(_azureRegion);
        regionRow.Children.Add(_testAzure);
        AddRow(L.T("Azure region:"), regionRow);
        AddFull(Hint(L.T("Optional. A free Azure Translator resource (F0 tier: 2 million characters a month) gives Milon a quota of its own. In the Azure portal create a “Translator” resource, then copy a key and the location from “Keys and Endpoint”. The key is stored encrypted for your Windows user.")));
        AddRow(L.T("MyMemory e-mail:"), _myMemoryEmail);
        AddFull(Hint(L.T("When Google Translate limits requests, Milon switches automatically to Azure (if a key is set), then to Wiktionary and MyMemory. An e-mail address (optional) raises MyMemory's free limit from 5,000 to 50,000 characters a day.")));

        NewPage(L.T("About"));
        AddFull(AboutHeader(icon));
        AddFull(LinkLine(
            (L.T("Project page"), AppInfo.ProjectUrl),
            (L.T("What's new"), AppInfo.ProjectUrl + "/blob/main/CHANGELOG.md"),
            (L.T("Report a problem"), AppInfo.ProjectUrl + "/issues")));

        AddHeading(L.T("Data sources"));
        AddFull(LinkLine(
            ("Google Translate", "https://translate.google.com"),
            ("Datamuse", "https://www.datamuse.com/api/"),
            ("Wiktionary (CC BY-SA 4.0)", "https://freedictionaryapi.com"),
            ("MyMemory", "https://mymemory.translated.net"),
            ("Azure Translator", "https://azure.microsoft.com/products/ai-services/ai-translator"),
            ("ExchangeRate-API", "https://www.exchangerate-api.com"),
            ("currency-api", "https://github.com/fawazahmed0/exchange-api")));
        AddFull(Hint(L.T("Milon sends the text you look up to these services, and their own terms apply. Screen captures used for OCR never leave this computer.")));

        AddHeading(L.T("This computer"));
        var ocrLanguages = OcrCapture.InstalledLanguages();
        AddRow("Windows:", Value(System.Runtime.InteropServices.RuntimeInformation.OSDescription));
        AddRow(L.T("Screen reading (OCR):"), Value(ocrLanguages.Count > 0 ? string.Join(", ", ocrLanguages) : L.T("not available")));
        var openFolder = new Button { Content = L.T("Open data folder"), Padding = new Thickness(10, 2, 10, 2) };
        openFolder.Click += (_, _) => AppController.OpenDataFolder();
        var copyDetails = new Button { Content = L.T("Copy details"), Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 2, 10, 2) };
        copyDetails.Click += (_, _) =>
        {
            if (ClipboardHelper.TrySetText(Details(current, ocrLanguages)))
            {
                copyDetails.Content = L.T("Copied");
            }
        };
        var aboutButtons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
        aboutButtons.Children.Add(openFolder);
        aboutButtons.Children.Add(copyDetails);
        aboutButtons.Margin = new Thickness(0, 6, 0, 2);
        AddFull(aboutButtons);
        AddFull(Hint(L.T("The data folder holds the settings, the lookup cache and error.log. When reporting a problem, paste the copied details.")));

        // All pages share one cell; the hidden ones still take part in layout, so the window is as tall as
        // the longest page and keeps its size when switching tabs. The host moves into the selected tab.
        var pageHost = new Grid { Margin = new Thickness(4, 10, 4, 4) };
        _pages = pages.Select(p => p.Page).ToArray();
        foreach (var page in _pages)
        {
            pageHost.Children.Add(page);
        }

        // Scrolls on small screens.
        _pageScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MaxHeight = Math.Max(300, SystemParameters.WorkArea.Height - 200),
            Content = pageHost,
        };

        _tabs = new TabControl();
        foreach (var (header, _) in pages)
        {
            _tabs.Items.Add(new TabItem { Header = header });
        }

        _tabs.SelectionChanged += (_, e) =>
        {
            // Combo boxes inside the pages raise the same routed event.
            if (ReferenceEquals(e.OriginalSource, _tabs))
            {
                ShowPage(_tabs.SelectedIndex);
            }
        };
        _tabs.SelectedIndex = 0;
        ShowPage(0);

        var save = new Button { Content = L.T("Save"), IsDefault = true, MinWidth = 84, Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
        save.Click += (_, _) => OnSave();
        var cancel = new Button { Content = L.T("Cancel"), IsCancel = true, MinWidth = 84, Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(10, 3, 10, 3) };
        var defaults = new Button { Content = L.T("Restore defaults"), Padding = new Thickness(10, 3, 10, 3) };
        defaults.Click += (_, _) => LoadValues(AppSettings.CreateNew());

        var buttons = new DockPanel { Margin = new Thickness(0, 10, 0, 0), LastChildFill = false };
        DockPanel.SetDock(defaults, Dock.Left);
        DockPanel.SetDock(cancel, Dock.Right);
        DockPanel.SetDock(save, Dock.Right);
        buttons.Children.Add(defaults);
        buttons.Children.Add(cancel);
        buttons.Children.Add(save);

        var footer = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
        footer.Children.Add(Hint(L.F("Settings file: {0}", settingsPath)));
        footer.Children.Add(buttons);

        var layout = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        layout.Children.Add(footer);
        layout.Children.Add(_tabs);
        Content = new Border { Padding = new Thickness(14, 12, 14, 14), Child = layout };
    }

    public AppSettings Result { get; private set; }

    private readonly TabControl _tabs;
    private readonly Grid[] _pages;
    private readonly ScrollViewer _pageScroll;

    internal int PageCount => _pages.Length;

    /// <summary>Selects a tab (also used by the self-test to lay out every page).</summary>
    internal void SelectPage(int index) => _tabs.SelectedIndex = index;

    /// <summary>Self-test: no scrolling, so the whole page is measured.</summary>
    internal void RemoveHeightLimit() => _pageScroll.MaxHeight = double.PositiveInfinity;

    private void ShowPage(int index)
    {
        if (index < 0)
        {
            return;
        }

        foreach (TabItem item in _tabs.Items)
        {
            if (item.Content != null && !item.IsSelected)
            {
                item.Content = null;
            }
        }

        for (var i = 0; i < _pages.Length; i++)
        {
            _pages[i].Visibility = i == index ? Visibility.Visible : Visibility.Hidden;
        }

        _pageScroll.ScrollToTop();
        ((TabItem)_tabs.Items[index]).Content = _pageScroll;
    }

    private void LoadValues(AppSettings s)
    {
        SelectLanguages(s);
        _translateKey.Text = s.TranslateHotkey;
        _thesaurusKey.Text = s.ThesaurusHotkey;
        _translateMouse.Text = string.IsNullOrWhiteSpace(s.TranslateMouse) ? None : s.TranslateMouse;
        _thesaurusMouse.Text = string.IsNullOrWhiteSpace(s.ThesaurusMouse) ? None : s.ThesaurusMouse;
        _mouseEnabled.IsChecked = s.MouseTriggersEnabled;
        _ocr.IsChecked = s.UseOcrFallback;
        _doubleClick.IsChecked = s.UseDoubleClickFallback;
        _restoreClipboard.IsChecked = s.RestoreClipboard;
        _closeOutside.IsChecked = s.CloseWhenClickingOutside;
        _startup.IsChecked = s.StartWithWindows;
        _checkUpdates.IsChecked = s.CheckForUpdates;
        SelectTheme(s.Theme);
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

        var e1 = ValidateHotkey(L.T("Translate shortcut"), translateKey, out var k1);
        var e2 = ValidateHotkey(L.T("Thesaurus shortcut"), thesaurusKey, out var k2);
        var e3 = ValidateMouse(L.T("Translate mouse shortcut"), translateMouse, out var m1);
        var e4 = ValidateMouse(L.T("Thesaurus mouse shortcut"), thesaurusMouse, out var m2);
        var error = e1 ?? e2 ?? e3 ?? e4;

        var my = (_myLanguage.SelectedItem as ComboBoxItem)?.Tag as string ?? "en";
        var other = (_otherLanguage.SelectedItem as ComboBoxItem)?.Tag as string ?? "he";
        if (error == null && my == other)
        {
            error = L.T("Choose two different languages.");
        }

        if (error == null && k1 != null && k1 == k2)
        {
            error = L.T("Translate and Thesaurus cannot use the same keyboard shortcut.");
        }

        if (error == null && m1 != null && m1 == m2)
        {
            error = L.T("Translate and Thesaurus cannot use the same mouse shortcut.");
        }

        var provider = TranslationProviders.Normalize((_provider.SelectedItem as ComboBoxItem)?.Tag as string);
        var azureKey = _azureKey.Password.Trim();
        var email = _myMemoryEmail.Text.Trim();
        // Errors above are on the first tab, the ones below on the Translation sources tab.
        var errorPage = 0;
        if (error == null && provider == TranslationProviders.Azure && azureKey.Length == 0)
        {
            error = L.T("Enter an Azure Translator key to use Azure as the main source, or choose Google Translate.");
            errorPage = 2;
        }

        if (error == null && email.Length > 0 && (!email.Contains('@') || email.Contains(' ')))
        {
            error = L.F("\"{0}\" is not a valid e-mail address.", email);
            errorPage = 2;
        }

        if (error != null)
        {
            SelectPage(errorPage);
            MessageBox.Show(this, error, "Milon", MessageBoxButton.OK, MessageBoxImage.Warning, MessageBoxResult.OK, L.BoxOptions);
            return;
        }

        var result = _original.Clone();
        result.MyLanguage = my;
        result.OtherLanguage = other;
        result.UiLanguage = (_uiLanguage.SelectedItem as ComboBoxItem)?.Tag as string ?? "";
        result.TranslateHotkey = k1?.ToString() ?? "";
        result.ThesaurusHotkey = k2?.ToString() ?? "";
        result.TranslateMouse = m1?.ToString() ?? "";
        result.ThesaurusMouse = m2?.ToString() ?? "";
        result.MouseTriggersEnabled = _mouseEnabled.IsChecked == true;
        result.UseOcrFallback = _ocr.IsChecked == true;
        result.UseDoubleClickFallback = _doubleClick.IsChecked == true;
        result.RestoreClipboard = _restoreClipboard.IsChecked == true;
        result.CloseWhenClickingOutside = _closeOutside.IsChecked == true;
        result.StartWithWindows = _startup.IsChecked == true;
        result.CheckForUpdates = _checkUpdates.IsChecked == true;
        result.Theme = ThemeHelper.Normalize((_theme.SelectedItem as ComboBoxItem)?.Tag as string);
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
            MessageBox.Show(this, L.T("Enter the Azure Translator key first."), "Milon", MessageBoxButton.OK, MessageBoxImage.Information, MessageBoxResult.OK, L.BoxOptions);
            return;
        }

        var label = _testAzure.Content;
        _testAzure.IsEnabled = false;
        _testAzure.Content = L.T("Testing…");
        try
        {
            using var http = HttpFactory.Create();
            var error = await new AzureTranslatorClient(http).TestAsync(key, _azureRegion.Text.Trim(), CancellationToken.None);
            MessageBox.Show(this, error ?? L.T("The Azure Translator key works."), "Milon", MessageBoxButton.OK,
                error == null ? MessageBoxImage.Information : MessageBoxImage.Warning, MessageBoxResult.OK, L.BoxOptions);
        }
        finally
        {
            _testAzure.Content = label;
            _testAzure.IsEnabled = true;
        }
    }

    private static ComboBox LanguageCombo(IEnumerable<Lang> languages)
    {
        var combo = new ComboBox { Width = 300, HorizontalAlignment = HorizontalAlignment.Left, MaxDropDownHeight = 360, IsTextSearchEnabled = true };
        foreach (var lang in languages.OrderBy(l => l.EnglishName, StringComparer.Ordinal))
        {
            // English name first, so typing a letter jumps to it; the native name helps when the UI is in another language.
            var text = lang.NativeName == lang.EnglishName ? lang.EnglishName : $"{lang.EnglishName} – {lang.NativeName}";
            combo.Items.Add(new ComboBoxItem { Content = text, Tag = lang.Code });
        }

        return combo;
    }

    private void SelectLanguages(AppSettings s)
    {
        Select(_myLanguage, s.My.Code);
        Select(_otherLanguage, s.Other.Code);
        var ui = string.IsNullOrWhiteSpace(s.UiLanguage) ? "" : Lang.Find(s.UiLanguage)?.Code ?? "en";
        Select(_uiLanguage, ui);
    }

    private static void Select(ComboBox combo, string tag) =>
        combo.SelectedItem = combo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as string) == tag)
            ?? combo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Tag as string) == "en")
            ?? combo.Items[0];

    private void SelectTheme(string? value) => Select(_theme, ThemeHelper.Normalize(value));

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
            return L.F("{0}: \"{1}\" is not a valid key combination.", name, text);
        }

        if (!parsed.IsSafe)
        {
            return L.F("{0}: add Ctrl, Alt, Shift or Win to \"{1}\" (only F-keys may be used alone).", name, text);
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
            return L.F("{0}: \"{1}\" is not valid. Example: Ctrl+RightClick.", name, text);
        }

        if (!parsed.IsSafe)
        {
            return L.F("{0}: a plain left/right click would break normal mouse use; add Ctrl, Alt, Shift or Win.", name);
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
        var combo = new ComboBox { IsEditable = true, FlowDirection = FlowDirection.LeftToRight };
        foreach (var preset in MousePresets)
        {
            combo.Items.Add(preset.Length == 0 ? None : preset);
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
        // Wraps, because translations are often much longer than the English text.
        Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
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

    // Version numbers, paths and language tags read left to right in every UI language.
    private static TextBlock Value(string text) => new()
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        FlowDirection = FlowDirection.LeftToRight,
        HorizontalAlignment = HorizontalAlignment.Left,
        VerticalAlignment = VerticalAlignment.Center,
    };

    private static FrameworkElement AboutHeader(ImageSource? icon)
    {
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = L.F("Milon {0}", AppInfo.Version), FontSize = 20, FontWeight = FontWeights.SemiBold });
        text.Children.Add(new TextBlock
        {
            Text = L.T("On-click translator for any language, thesaurus and unit/currency converter"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 2, 0, 0),
        });
        var copyright = new TextBlock { Foreground = Brushes.Gray, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
        copyright.Inlines.Add(new System.Windows.Documents.Run(AppInfo.Copyright + " · "));
        copyright.Inlines.Add(Link(L.T("MIT License"), AppInfo.ProjectUrl + "/blob/main/LICENSE"));
        text.Children.Add(copyright);

        var header = new DockPanel { Margin = new Thickness(0, 2, 0, 8) };
        if (icon != null)
        {
            var image = new System.Windows.Controls.Image { Source = icon, Width = 48, Height = 48, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Top };
            DockPanel.SetDock(image, Dock.Left);
            header.Children.Add(image);
        }

        header.Children.Add(text);
        return header;
    }

    private static TextBlock LinkLine(params (string Text, string Url)[] links)
    {
        var line = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 4), LineHeight = 20 };
        foreach (var (text, url) in links)
        {
            if (line.Inlines.Count > 0)
            {
                line.Inlines.Add(new System.Windows.Documents.Run("  ·  ") { Foreground = Brushes.Gray });
            }

            line.Inlines.Add(Link(text, url));
        }

        return line;
    }

    private static System.Windows.Documents.Hyperlink Link(string text, string url)
    {
        var link = new System.Windows.Documents.Hyperlink(new System.Windows.Documents.Run(text)) { NavigateUri = new Uri(url), ToolTip = url };
        link.RequestNavigate += (_, e) =>
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                AppPaths.Log("Opening a link failed.", ex);
            }

            e.Handled = true;
        };
        return link;
    }

    /// <summary>Version and environment, for bug reports (no settings values or keys).</summary>
    private static string Details(AppSettings settings, IReadOnlyList<string> ocrLanguages) => string.Join(Environment.NewLine,
        $"Milon {AppInfo.Version}",
        $"Windows: {System.Runtime.InteropServices.RuntimeInformation.OSDescription} ({System.Runtime.InteropServices.RuntimeInformation.OSArchitecture})",
        $".NET: {Environment.Version}",
        $"OCR: {(ocrLanguages.Count > 0 ? string.Join(", ", ocrLanguages) : "not available")}",
        $"Languages: {settings.My.Code} ⇄ {settings.Other.Code}, UI {settings.UiCode}",
        $"Screens: {System.Windows.Forms.Screen.AllScreens.Length}, {System.Windows.Forms.SystemInformation.VirtualScreen.Width}x{System.Windows.Forms.SystemInformation.VirtualScreen.Height} px");
}

/// <summary>Read-only text box that records the key combination pressed while it has focus.</summary>
internal sealed class HotkeyBox : TextBox
{
    public HotkeyBox(string initial)
    {
        Text = initial;
        IsReadOnly = true;
        IsReadOnlyCaretVisible = false;
        FlowDirection = FlowDirection.LeftToRight;
        Padding = new Thickness(4, 2, 4, 2);
        ToolTip = L.T("Click here and press the key combination. Backspace or Delete clears it.");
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
