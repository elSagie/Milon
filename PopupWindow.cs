using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using static Milon.NativeMethods;

namespace Milon;

/// <summary>Borderless, topmost result card shown next to the mouse cursor.</summary>
internal sealed class PopupWindow : Window
{
    private const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";

    // Translucent gray reads as a hover highlight on both light and dark backgrounds.
    private static readonly SolidColorBrush HoverBg = MakeBrush(0x38, 0x80, 0x80, 0x80);
    private static readonly ControlTemplate FlatTemplate = CreateFlatTemplate();

    // Current palette (replaced by ApplyTheme).
    private SolidColorBrush Accent = Palette.Light.Accent;
    private SolidColorBrush Ink = Palette.Light.Ink;
    private SolidColorBrush Muted = Palette.Light.Muted;
    private SolidColorBrush ErrorBrush = Palette.Light.Error;
    private SolidColorBrush Line = Palette.Light.Line;
    private SolidColorBrush HeaderBg = Palette.Light.HeaderBg;
    private SolidColorBrush CardBg = Palette.Light.CardBg;
    private SolidColorBrush ChipBg = Palette.Light.ChipBg;
    private SolidColorBrush ActiveBg = Palette.Light.ActiveBg;

    private readonly List<Button> _chromeButtons = new();
    private readonly Border _header;
    private readonly Border _footerBorder;
    private readonly Border _shadow;
    private readonly Border _card;
    private readonly DropShadowEffect _shadowEffect;
    private Action? _rerender;
    private bool _isDark;

    private readonly TranslationService _service;
    private readonly Func<AppSettings> _settings;
    private readonly Action _openSettings;
    private readonly TextBox _queryBox;
    private readonly TextBlock _langLabel;
    private readonly Button _back;
    private readonly Button _pin;
    private readonly Button _translateTab;
    private readonly Button _thesaurusTab;
    private readonly Button _convertTab;
    private readonly ConverterEngine _engine;
    private readonly Action<UnitCategory, string, string> _converterChanged;
    private readonly StackPanel _body;
    private readonly TextBlock _footer;
    private readonly Stack<(string Text, LookupMode Mode)> _history = new();

    private CancellationTokenSource? _cts;
    private LookupResult? _current;
    private string _currentText = "";
    private LookupMode _mode = LookupMode.Translate;
    private POINT _anchor;
    private bool _pinned;
    private bool _userMoved;
    private bool _allowClose;

    // Converter state and the controls updated while typing.
    private ConverterState? _conv;
    private TextBox? _convAmount;
    private TextBlock? _convResult;
    private TextBlock? _convRate;
    private ComboBox? _convTo;
    private WrapPanel? _convOthers;
    private string? _convCopyText;
    private ResourceDictionary? _fluentLight;
    private ResourceDictionary? _fluentDark;
    private bool _fluentFailed;

    public PopupWindow(
        TranslationService service,
        ConverterEngine engine,
        Func<AppSettings> settings,
        Action openSettings,
        Action<UnitCategory, string, string> converterChanged,
        ImageSource? icon)
    {
        _service = service;
        _engine = engine;
        _settings = settings;
        _openSettings = openSettings;
        _converterChanged = converterChanged;

        Title = "Milon";
        if (icon != null)
        {
            Icon = icon;
        }

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        Topmost = true;
        ShowInTaskbar = false;
        SizeToContent = SizeToContent.Height;
        Width = 520;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -10000;
        Top = -10000;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 13;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        // Header
        _back = IconButton("\uE72B", "Back (Alt+Left)", (_, _) => GoBack());
        _langLabel = new TextBlock
        {
            Foreground = Muted,
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 4, 0),
            TextTrimming = TextTrimming.CharacterEllipsis,
        };
        _translateTab = TextButton("Translate", "Translate (Hebrew ⇄ English)", (_, _) => SwitchMode(LookupMode.Translate));
        _thesaurusTab = TextButton("Thesaurus", "Synonyms in the same language", (_, _) => SwitchMode(LookupMode.Thesaurus));
        _convertTab = TextButton("Convert", "Currency and unit converter (like Windows Calculator)", (_, _) => SwitchMode(LookupMode.Convert));
        _pin = IconButton("\uE718", "Pin: keep the window open", (_, _) => TogglePin());

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        right.Children.Add(_translateTab);
        right.Children.Add(_thesaurusTab);
        right.Children.Add(_convertTab);
        right.Children.Add(new Border { Width = 8 });
        right.Children.Add(_pin);
        right.Children.Add(IconButton("\uE8C8", "Copy result (Ctrl+C)", (_, _) => CopyTranslation()));
        right.Children.Add(IconButton("\uE713", "Settings", (_, _) => _openSettings()));
        right.Children.Add(IconButton("\uE8BB", "Close (Esc)", (_, _) => Hide()));

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(_back);
        left.Children.Add(_langLabel);

        var headerPanel = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(right, Dock.Right);
        headerPanel.Children.Add(right);
        headerPanel.Children.Add(left);

        var header = _header = new Border
        {
            Background = HeaderBg,
            CornerRadius = new CornerRadius(8, 8, 0, 0),
            Padding = new Thickness(4, 3, 4, 3),
            Child = headerPanel,
            Cursor = Cursors.SizeAll,
        };
        header.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState != MouseButtonState.Pressed)
            {
                return;
            }

            try
            {
                DragMove();
                _userMoved = true;
            }
            catch (InvalidOperationException)
            {
                // DragMove throws if the button was released already.
            }
        };

        // Query box (also used for manual lookups)
        _queryBox = new TextBox
        {
            FontSize = 15,
            BorderThickness = new Thickness(0, 0, 0, 1),
            BorderBrush = Line,
            Padding = new Thickness(10, 6, 10, 6),
            Background = CardBg,
            Foreground = Ink,
            CaretBrush = Ink,
            ToolTip = "Type a word or sentence and press Enter",
        };
        _queryBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                // Edge punctuation can be meaningful for conversions (5' = feet, 3" = inches).
                var text = _mode == LookupMode.Convert ? _queryBox.Text.Trim() : TextUtil.Clean(_queryBox.Text);
                if (text.Length > 0)
                {
                    Navigate(text, _mode);
                }
            }
        };
        _queryBox.TextChanged += (_, _) =>
            _queryBox.FlowDirection = Flow(LanguageDetector.Detect(_queryBox.Text));

        // Body + footer
        _body = new StackPanel { Margin = new Thickness(12, 8, 12, 10) };
        var scroll = new ScrollViewer
        {
            Content = _body,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 460,
        };

        _footer = new TextBlock
        {
            FontSize = 11.5,
            Foreground = Muted,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(12, 5, 12, 7),
        };
        var footerBorder = _footerBorder = new Border
        {
            BorderBrush = Line,
            BorderThickness = new Thickness(0, 1, 0, 0),
            Child = _footer,
        };

        var dock = new DockPanel();
        DockPanel.SetDock(header, Dock.Top);
        DockPanel.SetDock(_queryBox, Dock.Top);
        DockPanel.SetDock(footerBorder, Dock.Bottom);
        dock.Children.Add(header);
        dock.Children.Add(_queryBox);
        dock.Children.Add(footerBorder);
        dock.Children.Add(scroll);

        // The shadow lives on a separate layer so text keeps crisp ClearType rendering.
        _shadowEffect = new DropShadowEffect { BlurRadius = 16, ShadowDepth = 3, Opacity = 0.28, Color = Colors.Black };
        _shadow = new Border
        {
            Background = CardBg,
            CornerRadius = new CornerRadius(8),
            Effect = _shadowEffect,
        };
        _card = new Border
        {
            Background = CardBg,
            BorderBrush = Line,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = dock,
        };

        var root = new Grid { Margin = new Thickness(10) };
        root.Children.Add(_shadow);
        root.Children.Add(_card);
        Content = root;

        UpdateChrome();
    }

    public bool IsPinned => _pinned;

    /// <summary>Switches between the light and dark palettes and redraws the current content.</summary>
    public void ApplyTheme(bool dark)
    {
        _isDark = dark;
        var p = dark ? Palette.Dark : Palette.Light;
        Accent = p.Accent;
        Ink = p.Ink;
        Muted = p.Muted;
        ErrorBrush = p.Error;
        Line = p.Line;
        HeaderBg = p.HeaderBg;
        CardBg = p.CardBg;
        ChipBg = p.ChipBg;
        ActiveBg = p.ActiveBg;

        _header.Background = HeaderBg;
        _card.Background = CardBg;
        _card.BorderBrush = Line;
        _shadow.Background = CardBg;
        _shadowEffect.Opacity = dark ? 0.55 : 0.28;
        _queryBox.Background = CardBg;
        _queryBox.Foreground = Ink;
        _queryBox.CaretBrush = Ink;
        _queryBox.BorderBrush = Line;
        _footerBorder.BorderBrush = Line;
        _footer.Foreground = Muted;
        _langLabel.Foreground = Muted;
        foreach (var button in _chromeButtons)
        {
            button.Foreground = Ink;
        }

        UpdateChrome();
        _rerender?.Invoke();
        if (_rerender == null)
        {
            SetFooter(_current);
        }
    }

    public bool IsDarkTheme => _isDark;

    private double Base => Math.Clamp(_settings().PopupFontSize, 10, 28);

    public static string UsageText(AppSettings s)
    {
        static string Or(string v) => string.IsNullOrWhiteSpace(v) ? "(off)" : v;
        var mouse = s.MouseTriggersEnabled;
        return $"Translate: select text and press {Or(s.TranslateHotkey)}"
            + (mouse ? $", or {Or(s.TranslateMouse)} on a word." : ".")
            + Environment.NewLine
            + $"Thesaurus: {Or(s.ThesaurusHotkey)}"
            + (mouse ? $", or {Or(s.ThesaurusMouse)}." : ".")
            + Environment.NewLine
            + (s.AutoConvertNumbers
                ? "Convert: the same shortcuts on a number, price or measurement (e.g. $25, 5 km, 72°F)."
                : "Convert: open the Convert tab.")
            + Environment.NewLine
            + "You can also type in the box above and press Enter.";
    }

    public void ShowLookup(string text, LookupMode mode, POINT anchor)
    {
        _history.Clear();
        PrepareShow(anchor);
        StartLookup(text, mode);
    }

    public void ShowPrompt(POINT anchor, string? message)
    {
        _history.Clear();
        _cts?.Cancel();
        _current = null;
        _currentText = "";
        if (_mode == LookupMode.Convert)
        {
            _mode = LookupMode.Translate;
        }

        PrepareShow(anchor);
        _queryBox.Text = "";
        RenderPrompt(message);
        _queryBox.Focus();
        Keyboard.Focus(_queryBox);
        ScheduleReposition();
    }

    private void RenderPrompt(string? message)
    {
        _rerender = () => RenderPrompt(message);
        _langLabel.Text = "Milon";
        _body.Children.Clear();
        if (message != null)
        {
            _body.Children.Add(Para(message, Ink));
        }

        _body.Children.Add(Para(UsageText(_settings()), Muted));
        SetFooter(null);
        UpdateChrome();
    }

    /// <summary>Global mouse-down from the hook: close when the user clicks elsewhere.</summary>
    public void OnGlobalMouseDown(POINT pt)
    {
        if (!IsVisible || _pinned || !_settings().CloseWhenClickingOutside)
        {
            return;
        }

        // Drop-down lists of the converter's combo boxes are separate windows of this process.
        if (IsOwnProcessWindowAt(pt))
        {
            return;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var rc))
        {
            return;
        }

        if (pt.X < rc.Left || pt.X >= rc.Right || pt.Y < rc.Top || pt.Y >= rc.Bottom)
        {
            Hide();
        }
    }

    public void ForceClose()
    {
        _allowClose = true;
        _cts?.Cancel();
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (!_pinned && _settings().CloseWhenClickingOutside && IsVisible)
        {
            Hide();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape)
        {
            e.Handled = true;
            Hide();
            return;
        }

        if ((key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt) || key == Key.BrowserBack)
        {
            e.Handled = true;
            GoBack();
            return;
        }

        if (key == Key.C && Keyboard.Modifiers == ModifierKeys.Control
            && !(Keyboard.FocusedElement is TextBox box && box.SelectionLength > 0))
        {
            e.Handled = true;
            CopyTranslation();
            return;
        }

        base.OnPreviewKeyDown(e);
    }

    private void PrepareShow(POINT anchor)
    {
        _anchor = anchor;
        _userMoved = false;
        InputSender.GrantForeground();
        if (!IsVisible)
        {
            Show();
        }

        Activate();
        Reposition();
    }

    private void Navigate(string text, LookupMode mode)
    {
        if (_currentText.Length > 0)
        {
            _history.Push((_currentText, _mode));
        }

        StartLookup(text, mode);
    }

    private void GoBack()
    {
        if (_history.Count > 0)
        {
            var (text, mode) = _history.Pop();
            StartLookup(text, mode);
        }
    }

    private void SwitchMode(LookupMode mode)
    {
        var text = _currentText.Length > 0 ? _currentText : _queryBox.Text.Trim();
        if (mode == LookupMode.Convert || text.Length > 0)
        {
            StartLookup(text, mode);
            return;
        }

        _mode = mode;
        RenderPrompt(null);
    }

    private void TogglePin()
    {
        _pinned = !_pinned;
        UpdateChrome();
    }

    private void CopyTranslation()
    {
        if (_mode == LookupMode.Convert)
        {
            if (!string.IsNullOrWhiteSpace(_convCopyText))
            {
                ClipboardHelper.TrySetText(_convCopyText);
            }

            return;
        }

        var text = _current == null
            ? null
            : string.IsNullOrWhiteSpace(_current.Translation) ? _current.Query : _current.Translation;
        if (!string.IsNullOrWhiteSpace(text))
        {
            ClipboardHelper.TrySetText(text);
        }
    }

    private async void StartLookup(string text, LookupMode mode)
    {
        _cts?.Cancel();
        if (mode == LookupMode.Convert)
        {
            _cts = null;
            _mode = mode;
            _current = null;
            _currentText = QuantityParser.NormalizeInput(text);
            _queryBox.Text = _currentText;
            OpenConverter(_currentText);
            ScheduleReposition();
            return;
        }

        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
        _cts = cts;
        _mode = mode;
        _currentText = TextUtil.Clean(text);
        _current = null;
        _queryBox.Text = _currentText;
        RenderLoading(mode);
        ScheduleReposition();

        try
        {
            var result = await _service.LookupAsync(text, mode, cts.Token);
            if (_cts != cts)
            {
                return;
            }

            _current = result;
            Render(result);
        }
        catch (OperationCanceledException)
        {
            if (_cts == cts)
            {
                ShowError("The lookup timed out. Check your internet connection and try again.");
            }
        }
        catch (TranslationException ex)
        {
            if (_cts == cts)
            {
                ShowError(ex.Message);
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Lookup failed.", ex);
            if (_cts == cts)
            {
                ShowError("Unexpected error: " + ex.Message);
            }
        }

        ScheduleReposition();
    }

    private void RenderLoading(LookupMode mode)
    {
        _rerender = () => RenderLoading(mode);
        _langLabel.Text = "";
        _body.Children.Clear();
        _body.Children.Add(Para(mode == LookupMode.Translate ? "Translating…" : "Looking up synonyms…", Muted));
        SetFooter(null);
        UpdateChrome();
    }

    private void ShowError(string message)
    {
        _rerender = () => ShowError(message);
        _body.Children.Clear();
        _body.Children.Add(Para(message, ErrorBrush));
        SetFooter(null);
        UpdateChrome();
    }

    private void Render(LookupResult r)
    {
        _rerender = () => Render(r);
        _body.Children.Clear();
        _queryBox.Text = r.Query;
        _langLabel.Text = r.Mode == LookupMode.Translate
            ? $"{r.Source.DisplayName()}  →  {r.Target.DisplayName()}"
            : $"Thesaurus · {r.Source.DisplayName()}";

        if (r.Mode == LookupMode.Translate)
        {
            _body.Children.Add(MainText(r.Translation, r.Target));
            if (!string.IsNullOrWhiteSpace(r.Transliteration))
            {
                _body.Children.Add(Small(r.Transliteration!, italic: true));
            }

            RenderDictionary(r, compact: false);
            RenderSynonyms($"Synonyms · {r.Source.DisplayName()}", r.SourceSynonyms, r.Source, null);
            if (r.TargetSynonymsFor != null)
            {
                RenderSynonyms(
                    $"Synonyms of “{r.TargetSynonymsFor}” · {r.Target.DisplayName()}",
                    r.TargetSynonyms, r.Target, null);
            }

            if (r.IsShortText && r.Dictionary.Count == 0 && r.SourceSynonyms.Count == 0)
            {
                _body.Children.Add(Small("No dictionary entries for this text.", italic: true));
            }
        }
        else
        {
            _body.Children.Add(MainText(r.Query, r.Source));
            if (!string.IsNullOrWhiteSpace(r.Translation))
            {
                var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) };
                var label = Small($"{r.Target.DisplayName()}:", italic: false);
                label.VerticalAlignment = VerticalAlignment.Center;
                label.Margin = new Thickness(0, 0, 6, 0);
                row.Children.Add(label);
                row.Children.Add(Chip(r.Translation, r.Target, LookupMode.Thesaurus, "Show synonyms of the translation"));
                _body.Children.Add(row);
            }

            RenderSynonyms(
                $"Synonyms · {r.Source.DisplayName()}", r.SourceSynonyms, r.Source,
                r.IsShortText ? "No synonyms found for this text." : null);

            if (r.Antonyms.Count > 0)
            {
                _body.Children.Add(SectionTitle("Antonyms"));
                _body.Children.Add(Chips(r.Antonyms, r.Source, null));
            }

            RenderDefinitions(r);
            RenderDictionary(r, compact: true);
        }

        foreach (var note in r.Notes.ToList())
        {
            _body.Children.Add(Small(note, italic: true));
        }

        SetFooter(r);
        UpdateChrome();
    }

    private void RenderDictionary(LookupResult r, bool compact)
    {
        if (r.Dictionary.Count == 0)
        {
            return;
        }

        _body.Children.Add(SectionTitle(compact ? $"Translations · {r.Target.DisplayName()}" : "Dictionary"));
        foreach (var group in r.Dictionary)
        {
            _body.Children.Add(PosLabel(group.PartOfSpeech));
            if (compact)
            {
                _body.Children.Add(Chips(group.Terms.Select(t => t.Word).Take(8), r.Target, LookupMode.Translate));
                continue;
            }

            foreach (var term in group.Terms.Take(6))
            {
                var row = new DockPanel { FlowDirection = Flow(r.Target), Margin = new Thickness(0, 1, 0, 1) };
                var chip = Chip(term.Word, r.Target, null, BackTooltip(term));
                DockPanel.SetDock(chip, Dock.Left);
                row.Children.Add(chip);
                row.Children.Add(new TextBlock
                {
                    Text = string.Join(", ", term.BackTranslations.Take(6)),
                    Foreground = Muted,
                    FontSize = Base - 1,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center,
                    FlowDirection = Flow(r.Source),
                    Margin = new Thickness(6, 0, 6, 0),
                });
                _body.Children.Add(row);
            }
        }
    }

    private void RenderSynonyms(string title, IReadOnlyList<WordGroup> groups, Lang lang, string? emptyNote)
    {
        if (groups.Count == 0)
        {
            if (emptyNote != null)
            {
                _body.Children.Add(SectionTitle(title));
                _body.Children.Add(Small(emptyNote, italic: true));
            }

            return;
        }

        _body.Children.Add(SectionTitle(title));
        foreach (var group in groups)
        {
            if (groups.Count > 1 || group.PartOfSpeech != "other")
            {
                _body.Children.Add(PosLabel(group.PartOfSpeech));
            }

            _body.Children.Add(Chips(group.Words, lang, null));
        }
    }

    private void RenderDefinitions(LookupResult r)
    {
        if (r.Definitions.Count == 0)
        {
            return;
        }

        _body.Children.Add(SectionTitle("Definitions"));
        foreach (var group in r.Definitions)
        {
            _body.Children.Add(PosLabel(group.PartOfSpeech));
            var i = 1;
            foreach (var entry in group.Entries.Take(4))
            {
                var tb = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = Base - 0.5,
                    Foreground = Ink,
                    Margin = new Thickness(0, 1, 0, 3),
                };
                tb.Inlines.Add(new Run($"{i++}. ") { Foreground = Muted });
                tb.Inlines.Add(new Run(entry.Gloss));
                if (entry.Example != null)
                {
                    tb.Inlines.Add(new LineBreak());
                    tb.Inlines.Add(new Run($"“{entry.Example}”") { FontStyle = FontStyles.Italic, Foreground = Muted });
                }

                _body.Children.Add(tb);
            }
        }
    }

    private void SetFooter(LookupResult? r)
    {
        _footer.Inlines.Clear();
        if (_mode == LookupMode.Convert)
        {
            SetConverterFooter();
            return;
        }

        var text = r?.Query ?? TextUtil.Clean(_queryBox.Text);
        if (text.Length == 0)
        {
            _footer.Inlines.Add(new Run("Esc closes · Enter looks up the typed text"));
            return;
        }

        var source = r?.Source ?? LanguageDetector.Detect(text);
        var target = source.Other();
        var escaped = Uri.EscapeDataString(text);
        _footer.Inlines.Add(new Run("Open in: "));
        _footer.Inlines.Add(Link("Morfix", $"https://www.morfix.co.il/{escaped}"));
        _footer.Inlines.Add(new Run("  ·  "));
        _footer.Inlines.Add(Link(
            "Google Translate",
            $"https://translate.google.com/?sl={source.GoogleCode()}&tl={target.GoogleCode()}&text={escaped}&op=translate"));
        if (source == Lang.English && TextUtil.IsShort(text))
        {
            _footer.Inlines.Add(new Run("  ·  "));
            _footer.Inlines.Add(Link("Thesaurus.com", $"https://www.thesaurus.com/browse/{escaped}"));
        }
    }

    private void UpdateChrome()
    {
        _back.Visibility = _history.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        _pin.Background = _pinned ? ActiveBg : Brushes.Transparent;
        _translateTab.Background = _mode == LookupMode.Translate ? ActiveBg : Brushes.Transparent;
        _thesaurusTab.Background = _mode == LookupMode.Thesaurus ? ActiveBg : Brushes.Transparent;
        _convertTab.Background = _mode == LookupMode.Convert ? ActiveBg : Brushes.Transparent;
    }

    // ---- converter (Windows Calculator style) ----

    private sealed class ConverterState
    {
        public UnitCategory Category { get; set; }
        public string FromId { get; set; } = "";
        public string ToId { get; set; } = "";
        public string Amount { get; set; } = "1";
    }

    private string Home => CurrencyCatalog.Home(_settings().HomeCurrency);

    /// <summary>Called when an exchange-rate download finished (successfully or not).</summary>
    public void OnRatesRefreshed()
    {
        if (IsVisible && _mode == LookupMode.Convert && _conv?.Category == UnitCategory.Currency)
        {
            RenderConverter();
        }
    }

    private void OpenConverter(string text)
    {
        var settings = _settings();
        var quantity = QuantityParser.TryParse(text) ?? QuantityParser.Extract(text, null);
        var state = new ConverterState { Amount = _conv?.Amount ?? "1" };

        if (quantity?.Category is { } category && quantity.UnitId is { } unitId)
        {
            state.Category = category;
            state.FromId = unitId;
            var last = LastUnits(category);
            state.ToId = last.From == unitId && last.To != unitId
                ? last.To
                : _engine.TargetFor(category, unitId, Home) ?? "";
        }
        else
        {
            state.Category = Enum.TryParse<UnitCategory>(settings.LastConvertCategory, out var lastCategory)
                ? lastCategory
                : UnitCategory.Currency;
            (state.FromId, state.ToId) = LastUnits(state.Category);
        }

        if (quantity != null)
        {
            state.Amount = ConverterEngine.FormatInput(quantity.Value);
        }

        _conv = state;
        RenderConverter();
        FocusAmount();

        if (state.Category == UnitCategory.Currency && _engine.Currency.IsStale)
        {
            RefreshRates();
        }
    }

    private (string From, string To) LastUnits(UnitCategory category)
    {
        if (_settings().LastUnits.TryGetValue(category.ToString(), out var pair) && pair is { Length: 2 })
        {
            return (pair[0], pair[1]);
        }

        if (category == UnitCategory.Currency)
        {
            var home = Home;
            return home == "USD" ? ("USD", "EUR") : ("USD", home);
        }

        return UnitCatalog.DefaultPair(category);
    }

    private void EnsureUnits(ConverterState state, IReadOnlyList<UnitDef> units)
    {
        if (!units.Any(u => u.Id == state.FromId))
        {
            var (from, _) = LastUnits(state.Category);
            state.FromId = units.Any(u => u.Id == from) ? from
                : state.Category == UnitCategory.Currency && units.Any(u => u.Id == "USD") ? "USD"
                : units[0].Id;
        }

        if (state.ToId == state.FromId || !units.Any(u => u.Id == state.ToId))
        {
            state.ToId = _engine.TargetFor(state.Category, state.FromId, Home) ?? units[0].Id;
        }
    }

    private void RenderConverter()
    {
        var state = _conv;
        if (state == null)
        {
            return;
        }

        _rerender = RenderConverter;
        _body.Children.Clear();
        _convAmount = null;
        _convResult = null;
        _convRate = null;
        _convTo = null;
        _convOthers = null;
        _convCopyText = null;
        _langLabel.Text = $"Convert · {state.Category.DisplayName()}";

        // Native Windows 11 combo boxes and text box, in the current light/dark variant.
        var host = new StackPanel();
        if (FluentResources() is { } fluent)
        {
            host.Resources.MergedDictionaries.Add(fluent);
        }

        _body.Children.Add(host);

        var categories = new ComboBox
        {
            MinWidth = 200,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 8),
            ToolTip = "Conversion type",
        };
        foreach (var category in UnitCatalog.Categories)
        {
            categories.Items.Add(category.DisplayName());
        }

        categories.SelectedIndex = UnitCatalog.Categories.ToList().IndexOf(state.Category);
        categories.SelectionChanged += (_, _) =>
        {
            if (categories.SelectedIndex >= 0 && UnitCatalog.Categories[categories.SelectedIndex] is var picked && picked != state.Category)
            {
                // Rebuild after the combo box finished handling the selection.
                Dispatcher.BeginInvoke(new Action(() => ChangeCategory(picked)));
            }
        };
        host.Children.Add(categories);

        var units = _engine.Units(state.Category);
        if (units.Count == 0)
        {
            host.Children.Add(Para(
                _engine.Currency.IsRefreshing
                    ? "Downloading exchange rates…"
                    : "Exchange rates have not been downloaded yet. Check the internet connection and click “Update rates” below.",
                Muted));
            SetFooter(null);
            UpdateChrome();
            return;
        }

        EnsureUnits(state, units);

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
        for (var i = 0; i < 3; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        var amount = new TextBox
        {
            Text = state.Amount,
            FontSize = Base + 4,
            FlowDirection = FlowDirection.LeftToRight,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = "Amount to convert",
        };
        amount.TextChanged += (_, _) =>
        {
            state.Amount = amount.Text;
            UpdateConversion();
        };
        Place(grid, amount, 0, 0);

        var fromBox = UnitCombo(units, state.FromId, "Convert from");
        fromBox.SelectionChanged += (_, _) =>
        {
            if (fromBox.SelectedItem is UnitDef unit && unit.Id != state.FromId)
            {
                state.FromId = unit.Id;
                UnitsChanged(state);
            }
        };
        Place(grid, fromBox, 0, 2);

        var swap = new Button
        {
            Content = new TextBlock { Text = "\uE8AB", FontFamily = new FontFamily(IconFont), FontSize = 14 },
            Template = FlatTemplate,
            Background = Brushes.Transparent,
            Foreground = Ink,
            Padding = new Thickness(8, 4, 8, 4),
            Margin = new Thickness(0, 4, 0, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            ToolTip = "Swap units",
            Focusable = false,
            Cursor = Cursors.Hand,
        };
        swap.Click += (_, _) =>
        {
            (state.FromId, state.ToId) = (state.ToId, state.FromId);
            _converterChanged(state.Category, state.FromId, state.ToId);
            RenderConverter();
        };
        Place(grid, swap, 1, 0);

        var result = new TextBlock
        {
            FontSize = Base + 8,
            FontWeight = FontWeights.SemiBold,
            Foreground = Ink,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
            FlowDirection = FlowDirection.LeftToRight,
        };
        Place(grid, result, 2, 0);

        var toBox = UnitCombo(units, state.ToId, "Convert to");
        toBox.SelectionChanged += (_, _) =>
        {
            if (toBox.SelectedItem is UnitDef unit && unit.Id != state.ToId)
            {
                state.ToId = unit.Id;
                UnitsChanged(state);
            }
        };
        Place(grid, toBox, 2, 2);
        host.Children.Add(grid);

        var rate = new TextBlock
        {
            Foreground = Muted,
            FontSize = Base - 1.5,
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            FlowDirection = FlowDirection.LeftToRight,
        };
        host.Children.Add(rate);

        host.Children.Add(SectionTitle(state.Category == UnitCategory.Currency
            ? "Other currencies"
            : $"All {state.Category.DisplayName().ToLowerInvariant()} units"));
        var others = new WrapPanel { FlowDirection = FlowDirection.LeftToRight };
        host.Children.Add(others);

        _convAmount = amount;
        _convResult = result;
        _convRate = rate;
        _convTo = toBox;
        _convOthers = others;
        UpdateConversion();
        SetFooter(null);
        UpdateChrome();
    }

    private void ChangeCategory(UnitCategory category)
    {
        if (_conv == null)
        {
            return;
        }

        _conv.Category = category;
        (_conv.FromId, _conv.ToId) = LastUnits(category);
        RenderConverter();
        _converterChanged(category, _conv.FromId, _conv.ToId);
        if (category == UnitCategory.Currency && _engine.Currency.IsStale)
        {
            RefreshRates();
        }
    }

    private void UnitsChanged(ConverterState state)
    {
        UpdateConversion();
        _converterChanged(state.Category, state.FromId, state.ToId);
    }

    private void UpdateConversion()
    {
        var state = _conv;
        if (state == null || _convResult == null || _convRate == null || _convOthers == null)
        {
            return;
        }

        _convOthers.Children.Clear();
        _convCopyText = null;
        var from = _engine.Find(state.Category, state.FromId);
        var to = _engine.Find(state.Category, state.ToId);
        if (from == null || to == null)
        {
            return;
        }

        if (!QuantityParser.TryParseNumber(state.Amount, out var amount))
        {
            _convResult.Text = "—";
            _convRate.Text = "Type a number to convert.";
            return;
        }

        var category = state.Category;
        var value = ConverterEngine.Convert(amount, from, to);
        var formatted = ConverterEngine.Format(value, category);
        _convCopyText = formatted;
        _convResult.Text = $"{formatted} {to.ShortLabel}";

        var line = $"{ConverterEngine.Format(amount, category)} {from.Name} = {formatted} {to.Name}";
        if (category == UnitCategory.Currency)
        {
            var unitRate = ConverterEngine.Convert(1, from, to);
            line += $"{Environment.NewLine}1 {from.Id} = {unitRate.ToString("#,0.####", CultureInfo.InvariantCulture)} {to.Id}";
        }

        _convRate.Text = line;

        IEnumerable<UnitDef> others = category == UnitCategory.Currency
            ? CurrencyCatalog.Popular.Select(code => _engine.Find(category, code)).OfType<UnitDef>()
            : _engine.Units(category);
        foreach (var unit in others.Where(u => u.Id != from.Id && u.Id != to.Id))
        {
            var converted = ConverterEngine.Format(ConverterEngine.Convert(amount, from, unit), category);
            var target = unit;
            _convOthers.Children.Add(ConvChip($"{converted} {unit.ShortLabel}", unit.ToString(), () =>
            {
                if (_convTo != null)
                {
                    _convTo.SelectedItem = target;
                }
            }));
        }
    }

    private void FocusAmount() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (_convAmount != null && IsVisible)
            {
                _convAmount.Focus();
                _convAmount.SelectAll();
            }
        }));

    private async void RefreshRates()
    {
        var task = _engine.Currency.RefreshAsync();
        if (_mode == LookupMode.Convert)
        {
            SetFooter(null);
        }

        try
        {
            await task; // RefreshCompleted → OnRatesRefreshed re-renders the converter.
        }
        catch (Exception ex)
        {
            AppPaths.Log("Updating exchange rates failed.", ex);
        }
    }

    private void SetConverterFooter()
    {
        if (_conv?.Category != UnitCategory.Currency)
        {
            _footer.Inlines.Add(new Run("Units and conversion factors as in Windows Calculator · Esc closes"));
            return;
        }

        var currency = _engine.Currency;
        var snapshot = currency.Current;
        if (currency.IsRefreshing)
        {
            _footer.Inlines.Add(new Run("Updating rates…"));
        }
        else
        {
            if (snapshot != null)
            {
                var updated = snapshot.UpdatedUtc == default ? snapshot.FetchedUtc : snapshot.UpdatedUtc;
                _footer.Inlines.Add(new Run($"Updated {updated.ToLocalTime().ToString("d MMM yyyy HH:mm", CultureInfo.InvariantCulture)}"));
            }
            else
            {
                _footer.Inlines.Add(new Run("Rates not downloaded"));
            }

            _footer.Inlines.Add(new Run("  ·  "));
            _footer.Inlines.Add(ActionLink("Update rates", RefreshRates));
            if (currency.LastError != null)
            {
                _footer.Inlines.Add(new Run($"  ·  Last update failed: {currency.LastError}") { Foreground = ErrorBrush });
            }
        }

        if (snapshot != null)
        {
            _footer.Inlines.Add(new Run("  ·  "));
            Inline source = snapshot.Source == "ExchangeRate-API"
                ? Link("Rates by Exchange Rate API", "https://www.exchangerate-api.com")
                : new Run($"Source: {snapshot.Source}");
            _footer.Inlines.Add(source);
        }
    }

    private ComboBox UnitCombo(IReadOnlyList<UnitDef> units, string selectedId, string tooltip) => new()
    {
        ItemsSource = units,
        SelectedItem = units.FirstOrDefault(u => u.Id == selectedId),
        MaxDropDownHeight = 340,
        IsTextSearchEnabled = true,
        VerticalAlignment = VerticalAlignment.Center,
        ToolTip = tooltip,
    };

    private Button ConvChip(string text, string tooltip, Action click)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = text, FontSize = Base - 0.5 },
            Template = FlatTemplate,
            Background = ChipBg,
            Foreground = Ink,
            Padding = new Thickness(8, 2, 8, 3),
            Margin = new Thickness(0, 2, 4, 2),
            Cursor = Cursors.Hand,
            Focusable = false,
            ToolTip = $"{tooltip} – click to convert to this",
        };
        button.Click += (_, _) => click();
        return button;
    }

    private Hyperlink ActionLink(string text, Action action)
    {
        var link = new Hyperlink(new Run(text)) { Foreground = Accent, Cursor = Cursors.Hand };
        link.Click += (_, _) => action();
        return link;
    }

    private static void Place(Grid grid, UIElement element, int row, int column)
    {
        Grid.SetRow(element, row);
        Grid.SetColumn(element, column);
        grid.Children.Add(element);
    }

    private ResourceDictionary? FluentResources()
    {
        if (_fluentFailed)
        {
            return null;
        }

        try
        {
            if (_isDark)
            {
                return _fluentDark ??= LoadFluent("Dark");
            }

            return _fluentLight ??= LoadFluent("Light");
        }
        catch (Exception ex)
        {
            _fluentFailed = true;
            AppPaths.Log("Loading the Fluent control styles failed; using the default control styles.", ex);
            return null;
        }
    }

    private static ResourceDictionary LoadFluent(string variant) => new()
    {
        Source = new Uri($"pack://application:,,,/PresentationFramework.Fluent;component/Themes/Fluent.{variant}.xaml", UriKind.Absolute),
    };

    private void ScheduleReposition() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(Reposition));

    private void Reposition()
    {
        if (!IsVisible || _userMoved)
        {
            return;
        }

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        UpdateLayout();
        if (!GetWindowRect(hwnd, out var rc))
        {
            return;
        }

        var width = rc.Right - rc.Left;
        var height = rc.Bottom - rc.Top;
        var area = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(_anchor.X, _anchor.Y)).WorkingArea;

        var x = _anchor.X + 8;
        var y = _anchor.Y + 18;
        if (y + height > area.Bottom)
        {
            y = _anchor.Y - height - 8; // flip above the cursor
        }

        x = Math.Max(area.Left, Math.Min(x, area.Right - width));
        y = Math.Max(area.Top, Math.Min(y, area.Bottom - height));
        SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
    }

    // ---- element factories ----

    private TextBox MainText(string text, Lang lang) => new()
    {
        Text = text,
        IsReadOnly = true,
        BorderThickness = new Thickness(0),
        Background = Brushes.Transparent,
        TextWrapping = TextWrapping.Wrap,
        FontSize = Base + 6,
        FontWeight = FontWeights.SemiBold,
        Foreground = Ink,
        FlowDirection = Flow(lang),
        Padding = new Thickness(0),
        Margin = new Thickness(0, 0, 0, 2),
    };

    private TextBlock SectionTitle(string text) => new()
    {
        Text = text,
        FontWeight = FontWeights.SemiBold,
        Foreground = Accent,
        FontSize = Base - 1,
        Margin = new Thickness(0, 10, 0, 2),
    };

    private TextBlock PosLabel(string pos) => new()
    {
        Text = pos,
        FontStyle = FontStyles.Italic,
        Foreground = Muted,
        FontSize = Base - 1.5,
        Margin = new Thickness(0, 3, 0, 0),
    };

    private TextBlock Small(string text, bool italic) => new()
    {
        Text = text,
        Foreground = Muted,
        FontSize = Base - 1.5,
        FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 2, 0, 2),
    };

    private TextBlock Para(string text, Brush brush) => new()
    {
        Text = text,
        Foreground = brush,
        FontSize = Base - 0.5,
        TextWrapping = TextWrapping.Wrap,
        Margin = new Thickness(0, 2, 0, 4),
    };

    private WrapPanel Chips(IEnumerable<string> words, Lang lang, LookupMode? mode)
    {
        var panel = new WrapPanel { FlowDirection = Flow(lang) };
        foreach (var word in words)
        {
            panel.Children.Add(Chip(word, lang, mode, null));
        }

        return panel;
    }

    private Button Chip(string word, Lang lang, LookupMode? mode, string? tooltip)
    {
        var target = mode ?? _mode;
        var button = new Button
        {
            Content = new TextBlock { Text = word, FlowDirection = Flow(lang), FontSize = Base - 0.5 },
            Template = FlatTemplate,
            Background = ChipBg,
            Foreground = Ink,
            Padding = new Thickness(8, 2, 8, 3),
            Margin = new Thickness(0, 2, 4, 2),
            Cursor = Cursors.Hand,
            Focusable = false,
            ToolTip = tooltip ?? (target == LookupMode.Translate ? "Click to translate" : "Click for synonyms"),
        };
        button.Click += (_, _) => Navigate(word, target);
        return button;
    }

    private static string? BackTooltip(DictionaryTerm term) =>
        term.BackTranslations.Count == 0 ? null : "Means: " + string.Join(", ", term.BackTranslations);

    private Hyperlink Link(string text, string url)
    {
        var link = new Hyperlink(new Run(text)) { Foreground = Accent, Cursor = Cursors.Hand };
        link.Click += (_, _) => OpenUrl(url);
        return link;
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

    private static FlowDirection Flow(Lang lang) => lang.IsRtl() ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    private Button IconButton(string glyph, string tooltip, RoutedEventHandler click)
    {
        var button = new Button
        {
            Content = new TextBlock { Text = glyph, FontFamily = new FontFamily(IconFont), FontSize = 12 },
            Template = FlatTemplate,
            Background = Brushes.Transparent,
            Foreground = Ink,
            Padding = new Thickness(7, 5, 7, 5),
            Margin = new Thickness(1, 0, 1, 0),
            ToolTip = tooltip,
            Focusable = false,
            Cursor = Cursors.Hand,
        };
        button.Click += click;
        _chromeButtons.Add(button);
        return button;
    }

    private Button TextButton(string text, string tooltip, RoutedEventHandler click)
    {
        var button = new Button
        {
            Content = text,
            Template = FlatTemplate,
            Background = Brushes.Transparent,
            Foreground = Ink,
            FontSize = 12,
            Padding = new Thickness(8, 3, 8, 4),
            Margin = new Thickness(1, 0, 1, 0),
            ToolTip = tooltip,
            Focusable = false,
            Cursor = Cursors.Hand,
        };
        button.Click += click;
        _chromeButtons.Add(button);
        return button;
    }

    private static SolidColorBrush MakeBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static ControlTemplate CreateFlatTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border), "bd");
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);

        var template = new ControlTemplate(typeof(Button)) { VisualTree = border };

        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(Border.BackgroundProperty, HoverBg, "bd"));
        template.Triggers.Add(hover);

        var disabled = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.4));
        template.Triggers.Add(disabled);

        template.Seal();
        return template;
    }
}
