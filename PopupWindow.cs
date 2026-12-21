using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using static Milon.NativeMethods;
using Shapes = System.Windows.Shapes;

namespace Milon;

/// <summary>
/// Borderless, topmost result card shown next to the mouse cursor.
/// The looked-up word and its translation (or amount and result) sit in a divided frame
/// drawn in one of three styles (<see cref="PopupStyle"/>), each in light or dark.
/// </summary>
internal sealed class PopupWindow : Window
{
    private const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";
    private const double PopupWidth = 520;

    // Translucent gray reads as a hover highlight on every style, light or dark.
    private static readonly SolidColorBrush HoverBg = MakeBrush(0x38, 0x80, 0x80, 0x80);
    private static readonly Dictionary<double, ControlTemplate> FlatTemplates = new();
    private static readonly ControlTemplate BareTemplate = CreateBareTemplate();
    // An explicit (empty) style keeps implicit Fluent text-box styling off the large headword boxes.
    private static readonly Style PlainTextBoxStyle = new(typeof(TextBox));

    private Skin _skin = Skin.Get(PopupStyle.Bridge, dark: false);

    private readonly List<Button> _iconButtons = new();
    private readonly Border _header;
    private readonly DockPanel _headerPanel;
    private readonly Border _brandMark;
    private readonly TextBlock _brandMarkText;
    private readonly TextBlock _brandText;
    private readonly Border _footerBorder;
    private readonly Border _shadow;
    private readonly Border _card;
    private readonly DropShadowEffect _shadowEffect;
    private Action? _rerender;

    private readonly TranslationService _service;
    private readonly Func<AppSettings> _settings;
    private readonly Action _openSettings;
    private readonly TextBox _queryBox;
    private readonly TextBlock _queryHint;
    private readonly Grid _queryHost;
    private readonly Button _back;
    private readonly Button _pin;
    private readonly (Button Button, LookupMode Mode, string Text)[] _tabs;
    private readonly ConverterEngine _engine;
    private readonly Action<UnitCategory, string, string> _converterChanged;
    private readonly StackPanel _body;
    private readonly TextBlock _footer;
    private readonly Stack<(string Text, LookupMode Mode, Lang? From, Lang? To)> _history = new();

    private CancellationTokenSource? _cts;
    private LookupResult? _current;
    private string _currentText = "";
    private LookupMode _mode = LookupMode.Translate;
    private Lang _sourceLang = Lang.English;
    // Languages picked in the popup for the current text (null = automatic).
    private Lang? _from;
    private Lang? _to;
    private POINT _anchor;
    private bool _pinned;
    private bool _userMoved;
    private bool _allowClose;

    // Converter state and the controls updated while typing.
    private ConverterState? _conv;
    private TextBlock? _convResult;
    private TextBlock? _convRate;
    private TextBlock? _convReverseRate;
    private ComboBox? _convFrom;
    private ComboBox? _convTo;
    private WrapPanel? _convOthers;
    private FrameParts? _convParts;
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
        Width = PopupWidth;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = -10000;
        Top = -10000;
        FontSize = 13;
        UseLayoutRounding = true;
        // Hebrew, Arabic and Urdu UIs mirror the whole card: the source half is on the right.
        FlowDirection = L.Flow;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        // Header: [back] [מ Milon] ........ [Translate Thesaurus Convert] [pin copy settings close]
        _back = IconButton(L.IsRtl ? "\uE72A" : "\uE72B", L.T("Back (Alt+Left)"), (_, _) => GoBack());
        _brandMarkText = new TextBlock
        {
            Text = "מ",
            FontWeight = FontWeights.Bold,
            FontSize = 13.5,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, -1, 0, 0),
        };
        _brandMark = new Border
        {
            Width = 22,
            Height = 22,
            Child = _brandMarkText,
            Margin = new Thickness(4, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        _brandText = new TextBlock
        {
            Text = "Milon",
            FontWeight = FontWeights.SemiBold,
            FontSize = 13,
            VerticalAlignment = VerticalAlignment.Center,
        };

        _tabs = new[]
        {
            (TextButton("", (_, _) => SwitchMode(LookupMode.Translate)), LookupMode.Translate, L.T("Translate")),
            (TextButton(L.T("Synonyms in the same language"), (_, _) => SwitchMode(LookupMode.Thesaurus)), LookupMode.Thesaurus, L.T("Thesaurus")),
            (TextButton(L.T("Currency and unit converter (like Windows Calculator)"), (_, _) => SwitchMode(LookupMode.Convert)), LookupMode.Convert, L.T("Convert")),
        };
        _pin = IconButton("\uE718", L.T("Pin: keep the window open"), (_, _) => TogglePin());

        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var tab in _tabs)
        {
            right.Children.Add(tab.Button);
        }

        right.Children.Add(new Border { Width = 8 });
        right.Children.Add(_pin);
        right.Children.Add(IconButton("\uE8C8", L.T("Copy result (Ctrl+C)"), (_, _) => CopyTranslation()));
        right.Children.Add(IconButton("\uE713", L.T("Settings"), (_, _) => _openSettings()));
        right.Children.Add(IconButton("\uE8BB", L.T("Close (Esc)"), (_, _) => Hide()));

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(_back);
        left.Children.Add(_brandMark);
        left.Children.Add(_brandText);

        var headerPanel = new DockPanel { LastChildFill = true };
        _headerPanel = headerPanel;
        DockPanel.SetDock(right, Dock.Right);
        headerPanel.Children.Add(right);
        headerPanel.Children.Add(left);

        _header = new Border
        {
            CornerRadius = new CornerRadius(11, 11, 0, 0),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(4, 4, 6, 4),
            Child = headerPanel,
            Cursor = Cursors.SizeAll,
        };
        _header.MouseLeftButtonDown += (_, e) =>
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

        // The editable source headword: lives in the left half of the frame and is moved into each new frame.
        _queryBox = new TextBox
        {
            Style = PlainTextBoxStyle,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            TextWrapping = TextWrapping.Wrap,
            MinWidth = 60,
            FocusVisualStyle = null,
            ToolTip = L.T("Type a word or sentence and press Enter"),
        };
        _queryHint = new TextBlock
        {
            Text = L.T("Type a word…"),
            IsHitTestVisible = false,
            VerticalAlignment = VerticalAlignment.Top,
            FlowDirection = L.Flow,
        };
        _queryHost = new Grid();
        _queryHost.Children.Add(_queryHint);
        _queryHost.Children.Add(_queryBox);
        _queryBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                var text = TextUtil.Clean(_queryBox.Text);
                if (text.Length > 0)
                {
                    Navigate(text, _mode == LookupMode.Convert ? LookupMode.Translate : _mode);
                }
            }
        };
        _queryBox.TextChanged += (_, _) => StyleQueryBox();

        // Body + footer
        _body = new StackPanel { Margin = new Thickness(12, 8, 12, 10) };
        var scroll = new ScrollViewer
        {
            Content = _body,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            MaxHeight = 500,
        };

        _footer = new TextBlock
        {
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(14, 6, 14, 8),
        };
        _footerBorder = new Border
        {
            BorderThickness = new Thickness(0, 1, 0, 0),
            CornerRadius = new CornerRadius(0, 0, 11, 11),
            Child = _footer,
        };

        var dock = new DockPanel();
        DockPanel.SetDock(_header, Dock.Top);
        DockPanel.SetDock(_footerBorder, Dock.Bottom);
        dock.Children.Add(_header);
        dock.Children.Add(_footerBorder);
        dock.Children.Add(scroll);

        // The shadow lives on a separate layer so text keeps crisp ClearType rendering.
        _shadowEffect = new DropShadowEffect { BlurRadius = 18, ShadowDepth = 4, Opacity = 0.25, Color = Colors.Black };
        _shadow = new Border { CornerRadius = new CornerRadius(12), Effect = _shadowEffect };
        _card = new Border
        {
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Child = dock,
        };

        var root = new Grid { Margin = new Thickness(10) };
        root.Children.Add(_shadow);
        root.Children.Add(_card);
        Content = root;

        StyleChrome();
    }

    public bool IsPinned => _pinned;

    public bool IsDarkTheme => _skin.Dark;

    private SolidColorBrush Accent => _skin.Accent;
    private SolidColorBrush Ink => _skin.Ink;
    private SolidColorBrush Muted => _skin.Muted;
    private SolidColorBrush ErrorBrush => _skin.Error;
    private SolidColorBrush Line => _skin.Line;

    private double Base => Math.Clamp(_settings().PopupFontSize, 10, 28);

    private double ConverterSize => _skin.Style == PopupStyle.Classic ? Base + 6 : Base + 12;

    /// <summary>Switches the popup style and light/dark palette and redraws the current content.</summary>
    public void ApplyTheme(PopupStyle style, bool dark)
    {
        _skin = Skin.Get(style, dark);
        StyleChrome();
        if (_rerender != null)
        {
            _rerender();
        }
        else
        {
            SetFooter(_current);
        }
    }

    public static string UsageText(AppSettings s)
    {
        static string Or(string v) => string.IsNullOrWhiteSpace(v) ? L.T("(off)") : v;
        var mouse = s.MouseTriggersEnabled;
        return (mouse
                ? L.F("Translate: select text and press {0}, or {1} on a word.", Or(s.TranslateHotkey), Or(s.TranslateMouse))
                : L.F("Translate: select text and press {0}.", Or(s.TranslateHotkey)))
            + Environment.NewLine
            + (mouse
                ? L.F("Thesaurus: {0}, or {1}.", Or(s.ThesaurusHotkey), Or(s.ThesaurusMouse))
                : L.F("Thesaurus: {0}.", Or(s.ThesaurusHotkey)))
            + Environment.NewLine
            + (s.AutoConvertNumbers
                ? L.T("Convert: the same shortcuts on a number, price or measurement (e.g. $25, 5 km, 72°F).")
                : L.T("Convert: open the Convert tab."))
            + Environment.NewLine
            + L.T("You can also type a word in the frame above and press Enter.");
    }

    public void ShowLookup(string text, LookupMode mode, POINT anchor)
    {
        _history.Clear();
        PrepareShow(anchor);
        StartLookup(text, mode, null, null);
    }

    public void ShowPrompt(POINT anchor, string? message)
    {
        _history.Clear();
        _cts?.Cancel();
        _current = null;
        _currentText = "";
        _from = null;
        _to = null;
        if (_mode == LookupMode.Convert)
        {
            _mode = LookupMode.Translate;
        }

        PrepareShow(anchor);
        _queryBox.Text = "";
        RenderPrompt(message);
        FocusQuery();
        ScheduleReposition();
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
            _history.Push((_currentText, _mode, _from, _to));
        }

        StartLookup(text, mode, null, null);
    }

    private void GoBack()
    {
        if (_history.Count > 0)
        {
            var (text, mode, from, to) = _history.Pop();
            StartLookup(text, mode, from, to);
        }
    }

    private void SwitchMode(LookupMode mode)
    {
        var text = _currentText.Length > 0 ? _currentText : _queryBox.Text.Trim();
        if (mode == LookupMode.Convert || text.Length > 0)
        {
            StartLookup(text, mode, _from, _to);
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

    private async void StartLookup(string text, LookupMode mode, Lang? from, Lang? to)
    {
        _cts?.Cancel();
        _from = from;
        _to = to;
        if (mode == LookupMode.Convert)
        {
            _cts = null;
            _mode = mode;
            _current = null;
            _currentText = QuantityParser.NormalizeInput(text);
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
        RenderPending(mode == LookupMode.Translate ? L.T("Translating…") : L.T("Looking up…"), null);
        ScheduleReposition();

        try
        {
            // The translation is shown as soon as it's known; synonyms and definitions fill in when they arrive.
            var finished = false;
            var progress = new Progress<LookupResult>(partial =>
            {
                if (!finished && _cts == cts)
                {
                    _current = partial;
                    Render(partial);
                    ScheduleReposition();
                }
            });
            var result = await _service.LookupAsync(text, mode, cts.Token, from, to, progress);
            finished = true;
            if (_cts != cts)
            {
                return;
            }

            _current = result;
            Render(result);
        }
        catch (OperationCanceledException)
        {
            if (_cts == cts && _current is { ExtrasPending: true } shown)
            {
                // The translation is already on screen; only the extras didn't make it.
                _current = shown.Snapshot(extrasPending: false);
                Render(_current);
            }
            else if (_cts == cts)
            {
                RenderPending("—", L.T("The lookup timed out. Check your internet connection and try again."));
            }
        }
        catch (TranslationException ex)
        {
            if (_cts == cts)
            {
                RenderPending("—", ex.Message);
            }
        }
        catch (Exception ex)
        {
            AppPaths.Log("Lookup failed.", ex);
            if (_cts == cts)
            {
                RenderPending("—", L.F("Unexpected error: {0}", ex.Message));
            }
        }

        ScheduleReposition();
    }

    /// <summary>The direction the current text will be translated in (before the lookup answers).</summary>
    private (Lang Source, Lang Target) Direction(string text)
    {
        var settings = _settings();
        var (source, target) = DirectionResolver.Resolve(text, settings.My, settings.Other);
        if (_from != null)
        {
            source = _from;
            target = _from == settings.My ? settings.Other : settings.My;
        }

        if (_to != null)
        {
            target = _to;
        }

        return (source, target);
    }

    // ---- translate / thesaurus rendering ----

    private void RenderPrompt(string? message)
    {
        _rerender = () => RenderPrompt(message);
        _body.Children.Clear();
        var (source, target) = Direction(_queryBox.Text);
        _sourceLang = source;

        _body.Children.Add(Frame(
            SourceSpec(source, null, null),
            TargetSpec(target, Pending(L.T("Press Enter"))),
            stacked: false,
            ArrowBadge(source, target, stacked: false),
            out _));

        if (message != null)
        {
            _body.Children.Add(Para(message, Ink));
        }

        _body.Children.Add(Para(UsageText(_settings()), Muted));
        SetFooter(null);
        UpdateChrome();
    }

    /// <summary>Frame with the source word and a placeholder translation (loading or error).</summary>
    private void RenderPending(string placeholder, string? error)
    {
        _rerender = () => RenderPending(placeholder, error);
        _body.Children.Clear();
        var (source, target) = Direction(_currentText);
        _sourceLang = source;
        var stacked = IsStacked(_currentText, "");

        _body.Children.Add(Frame(
            SourceSpec(source, null, null),
            TargetSpec(target, Pending(placeholder)),
            stacked,
            ArrowBadge(source, target, stacked),
            out _));

        if (error != null)
        {
            _body.Children.Add(Para(error, ErrorBrush));
        }

        SetFooter(null);
        UpdateChrome();
    }

    private void Render(LookupResult r)
    {
        _rerender = () => Render(r);
        _body.Children.Clear();
        _sourceLang = r.Source;
        _queryBox.Text = r.Query;

        // A misspelled word has no translation; its box stays empty and the suggestion explains why.
        var misspelled = r.SpellingSuggestion != null && string.IsNullOrWhiteSpace(r.Translation);
        var translation = misspelled ? "" : string.IsNullOrWhiteSpace(r.Translation) ? "—" : r.Translation;
        var alts = r.Dictionary
            .SelectMany(g => g.Terms)
            .Select(t => t.Word)
            .Where(w => TextUtil.ComparisonKey(w) != TextUtil.ComparisonKey(translation))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();
        var stacked = IsStacked(r.Query, translation);

        _body.Children.Add(Frame(
            SourceSpec(r.Source, r.SourceTransliteration, null),
            TargetSpec(r.Target, TargetHeadword(translation, r.Target), r.TargetTransliteration, alts.Count > 0 ? alts : null),
            stacked,
            ArrowBadge(r.Source, r.Target, stacked),
            out _));

        if (r.SpellingSuggestion is { } suggestion)
        {
            var empty = !misspelled ? null
                : r.Mode == LookupMode.Translate ? L.T("No dictionary entries for this text.")
                : L.T("No synonyms found for this text.");
            _body.Children.Add(SpellingSuggestionLine(suggestion, r.Source, empty));
        }

        // When misspelled, the empty-result note is part of the suggestion line and there is nothing else to show.
        if (!misspelled && r.Mode == LookupMode.Translate)
        {
            RenderDictionary(r, compact: false);
            if (r.ExtrasPending)
            {
                _body.Children.Add(Small(L.T("Loading synonyms…"), italic: true));
            }

            RenderSynonyms(L.F("Synonyms · {0}", r.Source.DisplayName()), r.SourceSynonyms, r.Source, null);
            if (r.TargetSynonymsFor != null)
            {
                RenderSynonyms(
                    L.F("Synonyms of “{0}” · {1}", r.TargetSynonymsFor, r.Target.DisplayName()),
                    r.TargetSynonyms, r.Target, null);
            }

            if (r.IsShortText && !r.ExtrasPending && r.Dictionary.Count == 0 && r.SourceSynonyms.Count == 0)
            {
                _body.Children.Add(Small(L.T("No dictionary entries for this text."), italic: true));
            }
        }
        else if (!misspelled)
        {
            if (r.ExtrasPending)
            {
                _body.Children.Add(SectionTitle(L.F("Synonyms · {0}", r.Source.DisplayName())));
                _body.Children.Add(Small(L.T("Loading synonyms…"), italic: true));
            }
            else
            {
                RenderSynonyms(
                    L.F("Synonyms · {0}", r.Source.DisplayName()), r.SourceSynonyms, r.Source,
                    r.IsShortText ? L.T("No synonyms found for this text.") : null);
            }

            if (r.Antonyms.Count > 0)
            {
                _body.Children.Add(SectionTitle(L.T("Antonyms")));
                _body.Children.Add(Chips(r.Antonyms, r.Source, null, neutral: true));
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

    /// <summary>"Did you mean: …" – the corrected spelling, which looks itself up when clicked.</summary>
    /// <param name="prefix">Shown before it, e.g. "No dictionary entries for this text." when the word wasn't translated.</param>
    private TextBlock SpellingSuggestionLine(string suggestion, Lang lang, string? prefix)
    {
        var line = new TextBlock
        {
            Foreground = Muted,
            FontSize = Base - 0.5,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(2, 6, 2, 2),
        };
        if (prefix != null)
        {
            line.Inlines.Add(new Run(prefix + " "));
        }

        line.Inlines.Add(new Run(L.T("Did you mean:") + " "));
        var link = new Hyperlink(new Run(suggestion))
        {
            Foreground = Accent,
            Cursor = Cursors.Hand,
            TextDecorations = null,
            FontWeight = FontWeights.Bold,
            FontStyle = FontStyles.Italic,
            FlowDirection = Flow(lang),
            ToolTip = _mode == LookupMode.Translate ? L.T("Click to translate") : L.T("Click for synonyms"),
        };
        link.Click += (_, _) =>
        {
            if (_currentText.Length > 0)
            {
                _history.Push((_currentText, _mode, _from, _to));
            }

            StartLookup(suggestion, _mode, _from, _to);
        };
        line.Inlines.Add(link);
        return line;
    }

    private void RenderDictionary(LookupResult r, bool compact)
    {
        if (r.Dictionary.Count == 0)
        {
            return;
        }

        _body.Children.Add(SectionTitle(compact ? L.F("Translations · {0}", r.Target.DisplayName()) : L.T("Dictionary")));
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

        _body.Children.Add(SectionTitle(L.T("Definitions")));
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
            _footer.Inlines.Add(new Run(L.T("Esc closes · Enter looks up the typed text")));
            return;
        }

        var (source, target) = r == null ? Direction(text) : (r.Source, r.Target);
        var escaped = Uri.EscapeDataString(text);

        // Names the service(s) that answered: Google, the user's Azure key or the backup sources.
        var sources = r == null ? new List<string>() : r.Sources.ToList();
        if (sources.Count > 0)
        {
            _footer.Inlines.Add(new Run(sources.Count == 1 ? L.T("Translation source:") + " " : L.T("Translation sources:") + " "));
            for (var i = 0; i < sources.Count; i++)
            {
                if (i > 0)
                {
                    _footer.Inlines.Add(new Run(" · "));
                }

                if (sources[i] == SourceNames.Wiktionary)
                {
                    // Wiktionary content is CC BY-SA: credit it and link to the page.
                    var link = Link(SourceNames.Wiktionary, r!.WiktionaryUrl ?? $"https://en.wiktionary.org/wiki/{escaped}");
                    link.ToolTip = L.T("Dictionary data from Wiktionary (CC BY-SA 4.0), via freedictionaryapi.com");
                    _footer.Inlines.Add(link);
                }
                else
                {
                    _footer.Inlines.Add(new Run(sources[i]));
                }
            }

            _footer.Inlines.Add(new LineBreak());
        }

        var isShort = TextUtil.IsShort(text);
        _footer.Inlines.Add(new Run(L.T("Open in:") + " "));
        if (source == Lang.Hebrew || target == Lang.Hebrew)
        {
            _footer.Inlines.Add(Link("Morfix", $"https://www.morfix.co.il/{escaped}"));
            _footer.Inlines.Add(new Run("  ·  "));
        }

        _footer.Inlines.Add(Link(
            "Google Translate",
            $"https://translate.google.com/?sl={source.GoogleCode()}&tl={target.GoogleCode()}&text={escaped}&op=translate"));
        if (source == Lang.English && isShort)
        {
            _footer.Inlines.Add(new Run("  ·  "));
            _footer.Inlines.Add(Link("Thesaurus.com", $"https://www.thesaurus.com/browse/{escaped}"));
        }
        else if (isShort && !source.IsAuto && source != Lang.Hebrew && !sources.Contains(SourceNames.Wiktionary))
        {
            // English Wiktionary has entries for words of every language.
            _footer.Inlines.Add(new Run("  ·  "));
            _footer.Inlines.Add(Link("Wiktionary", $"https://en.wiktionary.org/wiki/{escaped}#{Uri.EscapeDataString(source.EnglishName.Split(' ')[0])}"));
        }
    }

    // ---- chrome (header, card, footer) ----

    private void StyleChrome()
    {
        FontFamily = _skin.UiFont;
        _card.Background = _skin.Bg;
        _card.BorderBrush = Line;
        _shadow.Background = _skin.Bg;
        _shadowEffect.Opacity = _skin.Dark ? 0.55 : 0.25;

        _header.Background = _skin.HeadBg;
        _header.BorderBrush = Line;
        _brandMark.Visibility = _skin.Style == PopupStyle.Classic ? Visibility.Collapsed : Visibility.Visible;
        _brandMark.Background = Accent;
        _brandMark.CornerRadius = new CornerRadius(_skin.MarkRadius);
        _brandMarkText.Foreground = _skin.MarkInk;
        _brandMarkText.FontFamily = _skin.HebrewFont;
        _brandText.Margin = _skin.Style == PopupStyle.Classic ? new Thickness(6, 0, 0, 0) : new Thickness(0);
        _brandText.Foreground = _skin.HeadInk;
        _brandText.FontFamily = _skin.UpperLabels ? _skin.LabelFont : _skin.UiFont;
        _brandText.Text = LabelText("Milon");

        foreach (var (button, _, text) in _tabs)
        {
            button.Content = LabelText(text);
            button.FontFamily = _skin.UpperLabels ? _skin.LabelFont : _skin.UiFont;
            button.FontSize = _skin.UpperLabels ? 11 : 12.5;
        }

        foreach (var button in _iconButtons)
        {
            button.Foreground = _skin.HeadMuted;
        }

        _footerBorder.Background = _skin.FootBg;
        _footerBorder.BorderBrush = Line;
        _footer.Foreground = Muted;
        _footer.FontFamily = _skin.UpperLabels ? _skin.LabelFont : _skin.UiFont;

        StyleQueryBox();
        UpdateChrome();
    }

    private void UpdateChrome()
    {
        _back.Visibility = _history.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        var settings = _settings();
        _tabs[0].Button.ToolTip = L.F("Translate ({0} ⇄ {1})", settings.My.DisplayName(), settings.Other.DisplayName());
        foreach (var (button, mode, _) in _tabs)
        {
            var on = mode == _mode;
            button.Background = on ? _skin.TabOn : Brushes.Transparent;
            button.Foreground = on ? _skin.TabOnInk : _skin.HeadMuted;
        }

        _pin.Background = _pinned ? _skin.TabOn : Brushes.Transparent;
        _pin.Foreground = _pinned ? _skin.TabOnInk : _skin.HeadMuted;
    }

    private void StyleQueryBox()
    {
        var text = _queryBox.Text;
        var script = ScriptDetector.Dominant(text);
        _queryBox.FlowDirection = ScriptDetector.IsRtl(script) ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        _queryBox.FontFamily = script == null ? _skin.HeadFont : _skin.FontFor(script.Value);
        _queryBox.FontSize = HeadwordSize(text);
        _queryBox.FontWeight = _skin.HeadWeight;
        _queryBox.Foreground = _skin.SrcInk;
        _queryBox.CaretBrush = _skin.SrcInk;
        _queryBox.SelectionBrush = Accent;

        _queryHint.Visibility = text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        _queryHint.FontFamily = _skin.HeadFont;
        _queryHint.FontSize = Base + 6;
        _queryHint.Foreground = Muted;
    }

    private void FocusQuery() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() =>
        {
            if (IsVisible && _queryHost.Parent != null)
            {
                _queryBox.Focus();
                Keyboard.Focus(_queryBox);
                _queryBox.CaretIndex = _queryBox.Text.Length;
            }
        }));

    // ---- the divided frame ----

    private sealed record SideSpec(
        string Code,
        string Name,
        UIElement Headword,
        FlowDirection Flow,
        string? Note = null,
        IReadOnlyList<string>? Alts = null,
        UIElement? Extra = null,
        Lang? Lang = null,
        Action<FrameworkElement>? PickLanguage = null);

    /// <summary>Language tag and name blocks of a frame, so the converter can update them in place.</summary>
    private sealed record FrameParts(TextBlock SourceCode, TextBlock SourceName, TextBlock TargetCode, TextBlock TargetName);

    private SideSpec SourceSpec(Lang lang, string? note, IReadOnlyList<string>? alts)
    {
        // The query box moves from the previous frame into the new one.
        switch (_queryHost.Parent)
        {
            case Panel panel:
                panel.Children.Remove(_queryHost);
                break;
            case Decorator decorator:
                decorator.Child = null;
                break;
        }

        StyleQueryBox();
        return new SideSpec(lang.Tag, lang.DisplayName(), _queryHost, Flow(lang), note, alts,
            Lang: lang, PickLanguage: anchor => ShowLanguageMenu(anchor, source: true));
    }

    private SideSpec TargetSpec(Lang lang, UIElement headword, string? note = null, IReadOnlyList<string>? alts = null) =>
        new(lang.Tag, lang.DisplayName(), headword, Flow(lang), note, alts,
            Lang: lang, PickLanguage: anchor => ShowLanguageMenu(anchor, source: false));

    /// <summary>
    /// Lets the user correct the detected language or translate into another one: My and Other language first,
    /// then every language. The lookup runs again with the choice (one request).
    /// </summary>
    private void ShowLanguageMenu(FrameworkElement anchor, bool source)
    {
        var settings = _settings();
        var menu = new ContextMenu
        {
            PlacementTarget = anchor,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
            FlowDirection = L.Flow,
        };
        if (FluentResources() is { } fluent)
        {
            menu.Resources.MergedDictionaries.Add(fluent);
        }

        void Pick(Lang? lang)
        {
            var text = _currentText.Length > 0 ? _currentText : TextUtil.Clean(_queryBox.Text);
            if (text.Length == 0)
            {
                (_from, _to) = source ? (lang, _to) : (_from, lang);
                RenderPrompt(null);
                return;
            }

            if (_currentText.Length > 0)
            {
                _history.Push((_currentText, _mode, _from, _to));
            }

            StartLookup(text, _mode == LookupMode.Convert ? LookupMode.Translate : _mode, source ? lang : _from, source ? _to : lang);
        }

        MenuItem Item(Lang lang, string? suffix = null)
        {
            var item = new MenuItem { Header = lang.NativeName == lang.EnglishName || lang.IsAuto ? lang.DisplayName() : $"{lang.NativeName} – {lang.EnglishName}" };
            if (suffix != null)
            {
                item.InputGestureText = suffix;
            }

            item.Click += (_, _) => Pick(lang);
            return item;
        }

        menu.Items.Add(new MenuItem { Header = source ? L.T("Translate from") : L.T("Translate to"), IsEnabled = false });
        if (source)
        {
            var auto = new MenuItem { Header = L.T("Detect automatically") };
            auto.Click += (_, _) => Pick(null);
            menu.Items.Add(auto);
        }

        menu.Items.Add(Item(settings.My, L.T("My language")));
        menu.Items.Add(Item(settings.Other, L.T("Other language")));

        var all = new MenuItem { Header = L.T("All languages") };
        foreach (var lang in Lang.All.OrderBy(l => l.EnglishName, StringComparer.Ordinal))
        {
            all.Items.Add(Item(lang));
        }

        menu.Items.Add(new Separator());
        foreach (var lang in Lang.FullySupported.Where(l => l != settings.My && l != settings.Other).OrderBy(l => l.EnglishName, StringComparer.Ordinal))
        {
            menu.Items.Add(Item(lang));
        }

        menu.Items.Add(new Separator());
        menu.Items.Add(all);
        menu.IsOpen = true;
    }

    /// <summary>
    /// Source | target in one frame, side by side (or stacked for long text), with a badge on the divider.
    /// Bridge: two colored tiles. Dictionary: double rule with a thin divider. Ticket: stub with a dashed divider and notches.
    /// </summary>
    private FrameworkElement Frame(SideSpec source, SideSpec target, bool stacked, FrameworkElement badge, out FrameParts parts)
    {
        var style = _skin.Style;
        if (style == PopupStyle.Classic)
        {
            return ClassicFrame(source, target, badge, out parts);
        }

        var sourceSide = Side(source, isSource: true, out var sourceCode, out var sourceName);
        var targetSide = Side(target, isSource: false, out var targetCode, out var targetName);
        parts = new FrameParts(sourceCode, sourceName, targetCode, targetName);

        var gap = style switch { PopupStyle.Bridge => 14.0, PopupStyle.Ticket => 2.0, _ => 1.0 };
        var grid = new Grid();
        if (stacked)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(gap) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        }
        else
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(gap) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        Track(grid, sourceSide, 0, stacked);
        Track(grid, targetSide, 2, stacked);

        FrameworkElement? divider = style switch
        {
            PopupStyle.Dictionary => new Border { Background = Line },
            PopupStyle.Ticket => DashedRule(vertical: !stacked),
            _ => null,
        };
        if (divider != null)
        {
            Track(grid, divider, 1, stacked);
        }

        FrameworkElement framed = style switch
        {
            PopupStyle.Dictionary => new Border
            {
                // A "double rule": two thin accent borders with a small gap.
                BorderBrush = Accent,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(2),
                Child = new Border
                {
                    BorderBrush = Accent,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(2),
                    Background = _skin.Src,
                    Child = grid,
                },
            },
            PopupStyle.Ticket => new Border
            {
                Background = _skin.Src,
                BorderBrush = Line,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Child = grid,
            },
            _ => grid,
        };

        var overlay = new Grid { Margin = new Thickness(2, 4, 2, 8) };
        overlay.Children.Add(framed);

        if (style == PopupStyle.Ticket)
        {
            // Half-circle cut-outs at both ends of the perforation.
            foreach (var first in new[] { true, false })
            {
                var notch = new Shapes.Ellipse { Width = 20, Height = 20, Fill = _skin.Bg, IsHitTestVisible = false };
                if (stacked)
                {
                    notch.VerticalAlignment = VerticalAlignment.Center;
                    notch.HorizontalAlignment = first ? HorizontalAlignment.Left : HorizontalAlignment.Right;
                    notch.Margin = first ? new Thickness(-11, 0, 0, 0) : new Thickness(0, 0, -11, 0);
                }
                else
                {
                    notch.HorizontalAlignment = HorizontalAlignment.Center;
                    notch.VerticalAlignment = first ? VerticalAlignment.Top : VerticalAlignment.Bottom;
                    notch.Margin = first ? new Thickness(0, -11, 0, 0) : new Thickness(0, 0, 0, -11);
                }

                Panel.SetZIndex(notch, 1);
                overlay.Children.Add(notch);
            }
        }

        badge.HorizontalAlignment = HorizontalAlignment.Center;
        badge.VerticalAlignment = VerticalAlignment.Center;
        Panel.SetZIndex(badge, 2);
        overlay.Children.Add(badge);
        return overlay;
    }

    /// <summary>Classic (1.0-like) layout: source above target, a thin rule between them, no tiles or tags.</summary>
    private FrameworkElement ClassicFrame(SideSpec source, SideSpec target, FrameworkElement badge, out FrameParts parts)
    {
        var panel = new StackPanel { Margin = new Thickness(2, 0, 2, 4) };
        panel.Children.Add(Side(source, isSource: true, out var sourceCode, out var sourceName));
        if (badge is Button)
        {
            // The converter's swap button sits between the two halves.
            badge.HorizontalAlignment = HorizontalAlignment.Left;
            badge.Margin = new Thickness(-4, 4, 0, 4);
            panel.Children.Add(badge);
        }
        else
        {
            panel.Children.Add(new Border { Height = 1, Background = Line, Margin = new Thickness(0, 8, 0, 8) });
        }

        panel.Children.Add(Side(target, isSource: false, out var targetCode, out var targetName));
        parts = new FrameParts(sourceCode, sourceName, targetCode, targetName);
        return panel;
    }

    private Border Side(SideSpec spec, bool isSource, out TextBlock codeBlock, out TextBlock nameBlock)
    {
        var classic = _skin.Style == PopupStyle.Classic;
        var fill = isSource ? _skin.Src : _skin.Tgt;
        var ink = isSource ? _skin.SrcInk : _skin.TgtInk;

        codeBlock = new TextBlock
        {
            Text = spec.Code,
            FontSize = 9.5,
            FontWeight = FontWeights.Bold,
            Foreground = fill,
            FontFamily = _skin.LabelFont,
            FlowDirection = FlowDirection.LeftToRight,
        };
        var tag = new Border
        {
            Background = ink,
            CornerRadius = new CornerRadius(_skin.TagRadius),
            Padding = new Thickness(5, 1, 5, 2),
            Child = codeBlock,
            VerticalAlignment = VerticalAlignment.Center,
            Visibility = classic ? Visibility.Collapsed : Visibility.Visible,
        };
        nameBlock = new TextBlock
        {
            Text = LabelText(spec.Name),
            FontSize = 11,
            Foreground = Muted,
            FontFamily = _skin.UpperLabels ? _skin.LabelFont : _skin.UiFont,
            Margin = classic ? new Thickness(0) : new Thickness(6, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        var langRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, classic ? 2 : 6) };
        langRow.Children.Add(tag);
        langRow.Children.Add(nameBlock);
        if (spec.PickLanguage is { } pick)
        {
            // Click the language tag or name to choose another language.
            langRow.Background = Brushes.Transparent;
            langRow.Cursor = Cursors.Hand;
            langRow.ToolTip = isSource ? L.T("Change the source language") : L.T("Translate into another language");
            langRow.MouseLeftButtonUp += (_, e) =>
            {
                e.Handled = true;
                pick(langRow);
            };
            nameBlock.Text += " ▾";
        }

        var panel = new StackPanel { FlowDirection = spec.Flow };
        panel.Children.Add(langRow);
        panel.Children.Add(spec.Headword);

        if (!string.IsNullOrWhiteSpace(spec.Note))
        {
            panel.Children.Add(new TextBlock
            {
                Text = spec.Note,
                Foreground = Muted,
                FontSize = Base - 1.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0),
            });
        }

        if (spec.Alts is { Count: > 0 })
        {
            var alts = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                FontSize = Base - 1.5,
                Foreground = Ink,
                Margin = new Thickness(0, 7, 0, 0),
            };
            // "also:" in the language of the words next to it ("גם:" for Hebrew), like the rest of that half.
            var also = spec.Lang is { IsAuto: false } sideLang ? L.In(sideLang, "also:") : L.T("also:");
            alts.Inlines.Add(new Run(also + " ") { Foreground = Muted });
            for (var i = 0; i < spec.Alts.Count; i++)
            {
                if (i > 0)
                {
                    alts.Inlines.Add(new Run(" · ") { Foreground = Muted });
                }

                var word = spec.Alts[i];
                var link = new Hyperlink(new Run(word))
                {
                    Foreground = ink,
                    TextDecorations = null,
                    Cursor = Cursors.Hand,
                    ToolTip = L.T("Click to translate"),
                };
                link.Click += (_, _) => Navigate(word, LookupMode.Translate);
                alts.Inlines.Add(link);
            }

            panel.Children.Add(alts);
        }

        if (spec.Extra is FrameworkElement extra)
        {
            extra.Margin = new Thickness(0, 8, 0, 0);
            panel.Children.Add(extra);
        }

        var border = new Border { Padding = classic ? new Thickness(0) : new Thickness(14, 11, 14, 12), Child = panel };
        if (_skin.Style == PopupStyle.Bridge)
        {
            border.Background = fill;
            border.CornerRadius = new CornerRadius(14);
        }

        return border;
    }

    /// <summary>Divider badge: arrow (or swap button in the converter); a tilted stamp in the Ticket style.</summary>
    private FrameworkElement Badge(string text, Action? click, string? tooltip)
    {
        FrameworkElement visual = _skin.Style switch
        {
            PopupStyle.Classic => new Border
            {
                Padding = new Thickness(6, 2, 6, 2),
                Background = Brushes.Transparent,
                Child = Glyph(text, Accent, 15),
            },
            PopupStyle.Ticket => new Border
            {
                CornerRadius = new CornerRadius(4),
                Background = Accent,
                Padding = new Thickness(6, 2, 6, 3),
                RenderTransform = new RotateTransform(-7),
                RenderTransformOrigin = new Point(0.5, 0.5),
                Child = new TextBlock
                {
                    Text = text,
                    FontFamily = _skin.LabelFont,
                    FontWeight = FontWeights.Bold,
                    FontSize = 10,
                    Foreground = _skin.MarkInk,
                    FlowDirection = FlowDirection.LeftToRight,
                },
            },
            PopupStyle.Dictionary => new Border
            {
                Width = 28,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = _skin.Bg,
                BorderBrush = Accent,
                BorderThickness = new Thickness(1.5),
                Child = Glyph(text, Accent, 14),
            },
            _ => new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Background = Accent,
                BorderBrush = _skin.Bg,
                BorderThickness = new Thickness(4),
                Child = Glyph(text, _skin.MarkInk, 15),
            },
        };

        if (click == null)
        {
            visual.IsHitTestVisible = false;
            return visual;
        }

        var button = new Button
        {
            Template = BareTemplate,
            Content = visual,
            Cursor = Cursors.Hand,
            Focusable = false,
            ToolTip = tooltip,
        };
        button.Click += (_, _) => click();
        return button;
    }

    private FrameworkElement ArrowBadge(Lang source, Lang target, bool stacked) =>
        Badge(_skin.Style == PopupStyle.Ticket
                ? L.IsRtl ? $"{target.Tag} ← {source.Tag}" : $"{source.Tag} → {target.Tag}"
                : stacked ? "↓" : L.IsRtl ? "←" : "→",
            null, null);

    private static TextBlock Glyph(string text, Brush brush, double size) => new()
    {
        Text = text,
        Foreground = brush,
        FontSize = size,
        FontWeight = FontWeights.Bold,
        FontFamily = new FontFamily("Segoe UI Symbol, Segoe UI"),
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(0, -2, 0, 0),
    };

    private TextBox TargetHeadword(string text, Lang lang) => new()
    {
        Style = PlainTextBoxStyle,
        Text = text,
        IsReadOnly = true,
        Background = Brushes.Transparent,
        BorderThickness = new Thickness(0),
        Padding = new Thickness(0),
        TextWrapping = TextWrapping.Wrap,
        FontFamily = FontFor(lang),
        FontSize = HeadwordSize(text),
        FontWeight = _skin.HeadWeight,
        Foreground = _skin.TgtInk,
        SelectionBrush = Accent,
        FlowDirection = Flow(lang),
        FocusVisualStyle = null,
    };

    private TextBlock Pending(string text) => new()
    {
        Text = text,
        FontSize = Base + 4,
        FontStyle = FontStyles.Italic,
        Foreground = Muted,
        TextWrapping = TextWrapping.Wrap,
    };

    private FrameworkElement DashedRule(bool vertical)
    {
        var line = new Shapes.Line
        {
            Stroke = Line,
            StrokeThickness = 1.5,
            StrokeDashArray = new DoubleCollection { 3, 2.5 },
            Stretch = Stretch.Fill,
            SnapsToDevicePixels = true,
        };

        if (vertical)
        {
            line.Y2 = 1;
            line.HorizontalAlignment = HorizontalAlignment.Center;
        }
        else
        {
            line.X2 = 1;
            line.VerticalAlignment = VerticalAlignment.Center;
        }

        return line;
    }

    private static void Track(Grid grid, UIElement element, int index, bool stacked)
    {
        if (stacked)
        {
            Grid.SetRow(element, index);
        }
        else
        {
            Grid.SetColumn(element, index);
        }

        grid.Children.Add(element);
    }

    private FontFamily FontFor(Lang lang) => _skin.FontFor(lang);

    /// <summary>Big for single words, smaller as the text gets longer.</summary>
    private double HeadwordSize(string? text)
    {
        var length = text?.Length ?? 0;
        if (_skin.Style == PopupStyle.Classic)
        {
            return length <= 30 ? Base + 6 : Base + 2;
        }

        return length <= 14 ? Base + 14 : length <= 30 ? Base + 8 : Base + 3;
    }

    /// <summary>Long text is easier to read with source above target than in two narrow columns.</summary>
    private static bool IsStacked(string source, string target) =>
        Math.Max(source.Length, target.Length) > 26
        || TextUtil.WordCount(source) > 3
        || TextUtil.WordCount(target) > 3;

    private string LabelText(string text) => _skin.UpperLabels ? text.ToUpper(CultureInfo.CurrentCulture) : text;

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

    private TextBox? _convAmount;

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
        _convReverseRate = null;
        _convFrom = null;
        _convTo = null;
        _convOthers = null;
        _convParts = null;
        _convCopyText = null;

        // Native Windows 11 combo boxes, in the current light/dark variant.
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
            Margin = new Thickness(2, 0, 0, 6),
            ToolTip = L.T("Conversion type"),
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
                    ? L.T("Downloading exchange rates…")
                    : L.T("Exchange rates have not been downloaded yet. Check the internet connection and click “Update rates” below."),
                Muted));
            SetFooter(null);
            UpdateChrome();
            return;
        }

        EnsureUnits(state, units);
        var from = _engine.Find(state.Category, state.FromId) ?? units[0];
        var to = _engine.Find(state.Category, state.ToId) ?? units[0];

        var amount = new TextBox
        {
            Style = PlainTextBoxStyle,
            Text = state.Amount,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontFamily = _skin.HeadFont,
            FontSize = ConverterSize,
            FontWeight = _skin.HeadWeight,
            Foreground = _skin.SrcInk,
            CaretBrush = _skin.SrcInk,
            SelectionBrush = Accent,
            FlowDirection = FlowDirection.LeftToRight,
            FocusVisualStyle = null,
            MinWidth = 40,
            ToolTip = L.T("Amount to convert. You can also type e.g. “5 km” or “$20” and press Enter."),
        };
        amount.TextChanged += (_, _) =>
        {
            state.Amount = amount.Text;
            UpdateConversion();
        };
        amount.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && QuantityParser.TryParse(amount.Text) is { UnitId: not null })
            {
                e.Handled = true;
                OpenConverter(amount.Text);
            }
        };

        var fromBox = UnitCombo(units, state.FromId, L.T("Convert from"));
        fromBox.SelectionChanged += (_, _) =>
        {
            if (fromBox.SelectedItem is UnitDef unit && unit.Id != state.FromId)
            {
                state.FromId = unit.Id;
                UnitsChanged(state);
            }
        };

        var result = new TextBlock
        {
            FontFamily = _skin.HeadFont,
            FontSize = ConverterSize,
            FontWeight = _skin.HeadWeight,
            Foreground = _skin.TgtInk,
            TextWrapping = TextWrapping.Wrap,
            FlowDirection = FlowDirection.LeftToRight,
        };
        // One rate line on each side ("1 USD = 3.3244 ILS" | "1 ILS = 0.3008 USD"), kept to a single line
        // so the two unit pickers below them stay aligned.
        TextBlock RateLine() => new()
        {
            Foreground = Muted,
            FontSize = Base - 1.5,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 4, 0, 0),
        };
        var rate = RateLine();
        var reverseRate = RateLine();
        var toBox = UnitCombo(units, state.ToId, L.T("Convert to"));
        toBox.SelectionChanged += (_, _) =>
        {
            if (toBox.SelectedItem is UnitDef unit && unit.Id != state.ToId)
            {
                state.ToId = unit.Id;
                UnitsChanged(state);
            }
        };

        var resultStack = new StackPanel();
        resultStack.Children.Add(result);
        resultStack.Children.Add(rate);
        var amountStack = new StackPanel();
        amountStack.Children.Add(amount);
        amountStack.Children.Add(reverseRate);

        var swapText = _skin.Style switch { PopupStyle.Ticket => L.T("SWAP") + " ⇄", PopupStyle.Classic => "⇅", _ => "⇄" };
        var swap = Badge(swapText, () =>
        {
            (state.FromId, state.ToId) = (state.ToId, state.FromId);
            _converterChanged(state.Category, state.FromId, state.ToId);
            RenderConverter();
        }, L.T("Swap units"));

        host.Children.Add(Frame(
            new SideSpec(UnitCode(from), from.DisplayName, amountStack, FlowDirection.LeftToRight, Extra: fromBox),
            new SideSpec(UnitCode(to), to.DisplayName, resultStack, FlowDirection.LeftToRight, Extra: toBox),
            stacked: false,
            swap,
            out var parts));

        var others = new WrapPanel { FlowDirection = FlowDirection.LeftToRight };
        host.Children.Add(SectionTitle(state.Category == UnitCategory.Currency
            ? L.T("Other currencies")
            : L.F("All units · {0}", state.Category.DisplayName())));
        host.Children.Add(others);

        _convAmount = amount;
        _convResult = result;
        _convRate = rate;
        _convReverseRate = reverseRate;
        _convFrom = fromBox;
        _convTo = toBox;
        _convOthers = others;
        _convParts = parts;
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

        if (_convParts != null)
        {
            _convParts.SourceCode.Text = UnitCode(from);
            _convParts.SourceName.Text = LabelText(from.DisplayName);
            _convParts.TargetCode.Text = UnitCode(to);
            _convParts.TargetName.Text = LabelText(to.DisplayName);
        }

        var category = state.Category;
        var rateLine = $"1 {from.ShortLabel} = {ConverterEngine.FormatRate(ConverterEngine.Convert(1, from, to))} {to.ShortLabel}";
        var reverseLine = $"1 {to.ShortLabel} = {ConverterEngine.FormatRate(ConverterEngine.Convert(1, to, from))} {from.ShortLabel}";
        _convRate.Text = rateLine;
        _convRate.ToolTip = rateLine;
        if (_convReverseRate != null)
        {
            _convReverseRate.Text = reverseLine;
            _convReverseRate.ToolTip = reverseLine;
        }

        _convResult.Inlines.Clear();
        if (!QuantityParser.TryParseNumber(state.Amount, out var amount))
        {
            _convResult.Inlines.Add(new Run("—"));
            if (_convReverseRate != null)
            {
                // The hint goes under the amount box, where the number is typed.
                _convReverseRate.Text = L.T("Type a number to convert.");
                _convReverseRate.ToolTip = _convReverseRate.Text;
            }

            return;
        }

        var formatted = ConverterEngine.Format(ConverterEngine.Convert(amount, from, to), category);
        _convCopyText = formatted;
        _convResult.Inlines.Add(new Run(formatted));
        _convResult.Inlines.Add(new Run(" " + to.ShortLabel) { FontSize = Base + 2, Foreground = Muted });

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

    private static string UnitCode(UnitDef unit) =>
        unit.Category == UnitCategory.Currency || unit.Symbol.Length == 0
            ? unit.Id.Replace('_', ' ').ToUpperInvariant()
            : unit.Symbol;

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
            _footer.Inlines.Add(new Run(L.T("Units and conversion factors as in Windows Calculator · Esc closes")));
            return;
        }

        var currency = _engine.Currency;
        var snapshot = currency.Current;
        if (currency.IsRefreshing)
        {
            _footer.Inlines.Add(new Run(L.T("Updating rates…")));
        }
        else
        {
            if (snapshot != null)
            {
                var updated = snapshot.UpdatedUtc == default ? snapshot.FetchedUtc : snapshot.UpdatedUtc;
                _footer.Inlines.Add(new Run(L.F("Updated {0}", updated.ToLocalTime().ToString("d MMM yyyy HH:mm", L.Culture))));
            }
            else
            {
                _footer.Inlines.Add(new Run(L.T("Rates not downloaded")));
            }

            _footer.Inlines.Add(new Run("  ·  "));
            _footer.Inlines.Add(ActionLink(L.T("Update rates"), RefreshRates));
            if (currency.LastError != null)
            {
                _footer.Inlines.Add(new Run("  ·  " + L.F("Last update failed: {0}", currency.LastError)) { Foreground = ErrorBrush });
            }
        }

        if (snapshot != null)
        {
            _footer.Inlines.Add(new Run("  ·  "));
            Inline source = snapshot.Source == "ExchangeRate-API"
                ? Link(L.T("Rates by Exchange Rate API"), "https://www.exchangerate-api.com")
                : new Run(L.F("Source: {0}", snapshot.Source));
            _footer.Inlines.Add(source);
        }
    }

    private ComboBox UnitCombo(IReadOnlyList<UnitDef> units, string selectedId, string tooltip) => new()
    {
        ItemsSource = units,
        SelectedItem = units.FirstOrDefault(u => u.Id == selectedId),
        MaxDropDownHeight = 340,
        IsTextSearchEnabled = true,
        HorizontalAlignment = HorizontalAlignment.Stretch,
        ToolTip = tooltip,
    };

    private Button ConvChip(string text, string tooltip, Action click)
    {
        var button = ChipButton(text, FlowDirection.LeftToRight, ChipRole.Neutral, L.F("{0} – click to convert to this", tooltip));
        button.Click += (_, _) => click();
        return button;
    }

    private Hyperlink ActionLink(string text, Action action)
    {
        var link = new Hyperlink(new Run(text)) { Foreground = Accent, Cursor = Cursors.Hand };
        link.Click += (_, _) => action();
        return link;
    }

    private ResourceDictionary? FluentResources()
    {
        if (_fluentFailed)
        {
            return null;
        }

        try
        {
            if (_skin.Dark)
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

    // ---- self-test ----

    /// <summary>
    /// Renders every style in light and dark off-screen (prompt, translate, thesaurus, convert),
    /// optionally saving PNG snapshots. Returns one line per render: "style/theme/view: WxH".
    /// </summary>
    internal IReadOnlyList<string> RenderSnapshots(
        LookupResult translate, LookupResult longTranslate, LookupResult thesaurus, string? snapshotFolder)
    {
        var lines = new List<string>();
        foreach (var style in Enum.GetValues<PopupStyle>())
        {
            foreach (var dark in new[] { false, true })
            {
                ApplyTheme(style, dark);
                var name = $"{style}-{(dark ? "dark" : "light")}";

                _mode = LookupMode.Translate;
                _queryBox.Text = "";
                RenderPrompt(null);
                lines.Add(Snapshot(name, "prompt", snapshotFolder));

                _mode = LookupMode.Translate;
                _current = translate;
                Render(translate);
                lines.Add(Snapshot(name, "translate", snapshotFolder));

                _current = longTranslate;
                Render(longTranslate);
                lines.Add(Snapshot(name, "translate-long", snapshotFolder));

                _mode = LookupMode.Thesaurus;
                _current = thesaurus;
                Render(thesaurus);
                lines.Add(Snapshot(name, "thesaurus", snapshotFolder));

                _mode = LookupMode.Convert;
                _current = null;
                _conv = null;
                OpenConverter("$1,200");
                lines.Add(Snapshot(name, "convert", snapshotFolder));
                if (style != PopupStyle.Classic && _convFrom != null && _convTo != null)
                {
                    // Side by side, the two unit pickers must line up (each half has one rate line).
                    var root = (FrameworkElement)Content;
                    var fromY = _convFrom.TransformToAncestor(root).Transform(default).Y;
                    var toY = _convTo.TransformToAncestor(root).Transform(default).Y;
                    lines.Add($"ALIGN {name}/convert: unit pickers at {fromY:0.#} and {toY:0.#} px");
                }
            }
        }

        return lines;
    }

    /// <summary>Renders one translation in the current UI language (Bridge and Ticket, light), plus the prompt and converter.</summary>
    internal IReadOnlyList<string> RenderLanguageSnapshots(string name, LookupResult translate, string? snapshotFolder)
    {
        var lines = new List<string>();
        void Layout(string prefix, string view)
        {
            // Long UI strings must not push the header buttons together or out of the card.
            var needed = _headerPanel.Children.OfType<FrameworkElement>().Sum(c => c.DesiredSize.Width);
            var problems = LayoutCheck.OutOfBounds((FrameworkElement)Content);
            if (needed > _headerPanel.ActualWidth + 1)
            {
                problems.Insert(0, $"header needs {needed:0} of {_headerPanel.ActualWidth:0} px");
            }

            if (problems.Count > 0)
            {
                lines.Add($"LAYOUT {prefix}/{view}: {string.Join("; ", problems.Take(3))}");
            }
        }

        foreach (var style in new[] { PopupStyle.Bridge, PopupStyle.Ticket })
        {
            ApplyTheme(style, dark: false);
            var prefix = $"{name}-{style}";
            _mode = LookupMode.Translate;
            _queryBox.Text = "";
            RenderPrompt(null);
            lines.Add(Snapshot(prefix, "prompt", snapshotFolder));
            Layout(prefix, "prompt");

            _current = translate;
            Render(translate);
            lines.Add(Snapshot(prefix, "translate", snapshotFolder));
            Layout(prefix, "translate");

            _mode = LookupMode.Convert;
            _current = null;
            _conv = null;
            OpenConverter("5 km");
            lines.Add(Snapshot(prefix, "convert", snapshotFolder));
            Layout(prefix, "convert");
        }

        return lines;
    }

    private string Snapshot(string name, string view, string? folder)
    {
        // Off-screen there is no layout pass, so force a full measure like the shown window would get.
        var root = (FrameworkElement)Content;
        InvalidateTree(root);
        root.Measure(new Size(PopupWidth, double.PositiveInfinity));
        root.Arrange(new Rect(0, 0, PopupWidth, root.DesiredSize.Height));
        root.UpdateLayout();
        // Include the outer margin that holds the drop shadow.
        var size = new Size(
            root.ActualWidth + root.Margin.Left + root.Margin.Right,
            root.ActualHeight + root.Margin.Top + root.Margin.Bottom);

        if (folder != null)
        {
            var dpi = 120.0;
            var bitmap = new RenderTargetBitmap(
                (int)Math.Ceiling(size.Width * dpi / 96), (int)Math.Ceiling(size.Height * dpi / 96), dpi, dpi, PixelFormats.Pbgra32);
            bitmap.Render(root);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            Directory.CreateDirectory(folder);
            using var stream = File.Create(System.IO.Path.Combine(folder, $"{name}-{view}.png"));
            encoder.Save(stream);
        }

        return $"{name}/{view}: {size.Width:0}x{size.Height:0}";
    }

    private static void InvalidateTree(DependencyObject element)
    {
        if (element is UIElement ui)
        {
            ui.InvalidateMeasure();
        }

        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
        {
            InvalidateTree(VisualTreeHelper.GetChild(element, i));
        }
    }

    // ---- element factories ----

    private FrameworkElement SectionTitle(string text)
    {
        var upper = _skin.Style is PopupStyle.Bridge or PopupStyle.Ticket;
        var title = new TextBlock
        {
            Text = upper ? text.ToUpper(CultureInfo.CurrentCulture) : text,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0),
        };

        switch (_skin.Style)
        {
            case PopupStyle.Dictionary:
                title.FontFamily = _skin.HeadFont;
                title.FontSize = Base - 0.5;
                title.Foreground = Accent;
                break;
            case PopupStyle.Classic:
                // 1.0 look: accent title without a rule.
                title.FontSize = Base - 1;
                title.FontWeight = FontWeights.SemiBold;
                title.Foreground = Accent;
                return new Border { Margin = new Thickness(0, 10, 0, 2), Child = title };
            case PopupStyle.Ticket:
                title.FontFamily = _skin.LabelFont;
                title.FontSize = Base - 3.5;
                title.FontWeight = FontWeights.SemiBold;
                title.Foreground = Ink;
                break;
            default:
                title.FontSize = Base - 3.5;
                title.FontWeight = FontWeights.SemiBold;
                title.Foreground = Muted;
                break;
        }

        FrameworkElement rule = _skin.Style == PopupStyle.Ticket
            ? DashedRule(vertical: false)
            : new Border { Height = 1, Background = Line, VerticalAlignment = VerticalAlignment.Center };

        var dock = new DockPanel { Margin = new Thickness(0, 12, 0, 4), LastChildFill = true };
        DockPanel.SetDock(title, Dock.Left);
        dock.Children.Add(title);
        dock.Children.Add(rule);
        return dock;
    }

    private TextBlock PosLabel(string pos) => new()
    {
        Text = L.PartOfSpeech(pos),
        FontStyle = FontStyles.Italic,
        Foreground = Muted,
        FontSize = Base - 1.5,
        Margin = new Thickness(0, 4, 0, 2),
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
        Margin = new Thickness(2, 4, 2, 4),
    };

    private enum ChipRole
    {
        Neutral,
        Source,
        Target,
    }

    private WrapPanel Chips(IEnumerable<string> words, Lang lang, LookupMode? mode, bool neutral = false)
    {
        var panel = new WrapPanel { FlowDirection = Flow(lang) };
        foreach (var word in words)
        {
            panel.Children.Add(Chip(word, lang, mode, null, neutral));
        }

        return panel;
    }

    /// <summary>A clickable word, colored like the half of the frame its language belongs to.</summary>
    private Button Chip(string word, Lang lang, LookupMode? mode, string? tooltip, bool neutral = false)
    {
        var target = mode ?? _mode;
        var role = neutral || _skin.Style == PopupStyle.Classic ? ChipRole.Neutral
            : lang == _sourceLang ? ChipRole.Source
            : ChipRole.Target;
        var button = ChipButton(word, Flow(lang), role,
            tooltip ?? (target == LookupMode.Translate ? L.T("Click to translate") : L.T("Click for synonyms")));
        button.Click += (_, _) => Navigate(word, target);
        return button;
    }

    private Button ChipButton(string text, FlowDirection flow, ChipRole role, string tooltip)
    {
        var (background, foreground, border) = role switch
        {
            ChipRole.Source => (_skin.SrcChip, _skin.SrcInk, _skin.SrcLine),
            ChipRole.Target => (_skin.TgtChip, _skin.TgtInk, _skin.TgtLine),
            _ => (_skin.Chip, _skin.Ink, _skin.Chip),
        };

        return new Button
        {
            Content = new TextBlock { Text = text, FlowDirection = flow, FontSize = Base - 0.5 },
            Template = FlatTemplate(_skin.ChipRadius),
            Background = background,
            Foreground = foreground,
            BorderBrush = border,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(9, 2, 9, 3),
            Margin = new Thickness(0, 2, 5, 2),
            Cursor = Cursors.Hand,
            Focusable = false,
            ToolTip = tooltip,
        };
    }

    private static string? BackTooltip(DictionaryTerm term) =>
        term.BackTranslations.Count == 0 ? null : L.T("Means:") + " " + string.Join(", ", term.BackTranslations);

    private Hyperlink Link(string text, string url)
    {
        var link = new Hyperlink(new Run(text)) { Foreground = Accent, Cursor = Cursors.Hand, TextDecorations = null };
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
            Template = FlatTemplate(6),
            Background = Brushes.Transparent,
            Padding = new Thickness(7, 6, 7, 6),
            Margin = new Thickness(1, 0, 1, 0),
            ToolTip = tooltip,
            Focusable = false,
            Cursor = Cursors.Hand,
        };
        button.Click += click;
        _iconButtons.Add(button);
        return button;
    }

    private static Button TextButton(string tooltip, RoutedEventHandler click)
    {
        var button = new Button
        {
            Template = FlatTemplate(6),
            Background = Brushes.Transparent,
            Padding = new Thickness(9, 4, 9, 5),
            Margin = new Thickness(1, 0, 1, 0),
            ToolTip = tooltip,
            Focusable = false,
            Cursor = Cursors.Hand,
        };
        button.Click += click;
        return button;
    }

    private static SolidColorBrush MakeBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    /// <summary>Flat button with rounded corners, a hover highlight and the button's own background/border.</summary>
    private static ControlTemplate FlatTemplate(double radius)
    {
        lock (FlatTemplates)
        {
            if (FlatTemplates.TryGetValue(radius, out var cached))
            {
                return cached;
            }

            var border = new FrameworkElementFactory(typeof(Border), "bd");
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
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
            FlatTemplates[radius] = template;
            return template;
        }
    }

    /// <summary>Button that draws only its content (used for the swap badge).</summary>
    private static ControlTemplate CreateBareTemplate()
    {
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        var template = new ControlTemplate(typeof(Button)) { VisualTree = presenter };
        template.Seal();
        return template;
    }
}
