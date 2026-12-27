using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using Foundation;

namespace Milon.Mac;

/// <summary>A borderless floating panel that can take keyboard focus (for the search field) without activating Milon.</summary>
internal sealed class PopupPanel : NSPanel
{
    public PopupPanel(CGRect frame)
        : base(frame, NSWindowStyle.Borderless | NSWindowStyle.NonactivatingPanel, NSBackingStore.Buffered, false)
    {
    }

    public override bool CanBecomeKeyWindow => true;

    public override bool CanBecomeMainWindow => false;
}

/// <summary>
/// The result card shown next to the mouse: a search field, Translate / Thesaurus / Convert, the result (words are
/// links that look them up), back, pin, settings and close. Esc closes it, and so does a click outside unless pinned.
/// </summary>
internal sealed class PopupController : IDisposable
{
    private const double Width = 460;
    private const double Pad = 12;
    private const double ContentTop = 78;
    private const double MaxContentHeight = 460;

    private readonly TranslationService _service;
    private readonly Func<AppSettings> _settings;
    private readonly Action _openSettings;
    private readonly PopupPanel _panel;
    private readonly NSTextField _search;
    private readonly NSSegmentedControl _modes;
    private readonly NSButton _back;
    private readonly NSButton _pin;
    private readonly NSScrollView _scroll;
    private readonly NSTextView _text;
    private readonly ConverterView _converter;
    private readonly Stack<(string Text, LookupMode Mode)> _history = new();
    private readonly NSObject _outsideMonitor;
    private readonly NSObject _keyMonitor;
    private (string Text, LookupMode Mode)? _current;
    private CancellationTokenSource? _lookup;

    public PopupController(TranslationService service, ConverterEngine engine, Func<AppSettings> settings, Action openSettings, Action saveSettings)
    {
        _service = service;
        _settings = settings;
        _openSettings = openSettings;

        _panel = new PopupPanel(Ui.Rect(0, 0, Width, 300))
        {
            Level = NSWindowLevel.Floating,
            BackgroundColor = NSColor.Clear,
            HasShadow = true,
            HidesOnDeactivate = false,
            FloatingPanel = true,
            BecomesKeyOnlyIfNeeded = false,
            CollectionBehavior = NSWindowCollectionBehavior.CanJoinAllSpaces | NSWindowCollectionBehavior.FullScreenAuxiliary,
        };
        _panel.IsOpaque = false;

        var background = new NSVisualEffectView(Ui.Rect(0, 0, Width, 300))
        {
            Material = NSVisualEffectMaterial.Popover,
            BlendingMode = NSVisualEffectBlendingMode.BehindWindow,
            State = NSVisualEffectState.Active,
            WantsLayer = true,
        };
        background.Layer!.CornerRadius = 12;
        background.Layer.MasksToBounds = true;
        _panel.ContentView = background;

        var root = new FlippedView(Ui.Rect(0, 0, Width, 300)) { AutoresizingMask = NSViewResizingMask.WidthSizable | NSViewResizingMask.HeightSizable };
        background.AddSubview(root);

        // Row 1: back, search field, pin, settings, close.
        _back = IconButton("chevron.backward", "←", L.T("Back"), Back);
        _back.Frame = Ui.Rect(Pad - 4, 10, 26, 26);
        _search = new NSTextField(Ui.Rect(Pad + 26, 10, Width - 2 * Pad - 26 - 3 * 28, 26))
        {
            PlaceholderString = L.T("Look up…"),
            Font = NSFont.SystemFontOfSize(14)!,
            BezelStyle = NSTextFieldBezelStyle.Rounded,
        };
        _search.Activated += (_, _) =>
        {
            if (_search.StringValue.Trim() is { Length: > 0 } text)
            {
                Show(text, _current?.Mode is LookupMode.Thesaurus ? LookupMode.Thesaurus : AutoMode(text, LookupMode.Translate), remember: true);
            }
        };
        _pin = IconButton("pin", "📌", L.T("Pin: keep the window open"), () => { });
        _pin.SetButtonType(NSButtonType.PushOnPushOff);
        _pin.Frame = Ui.Rect(Width - Pad - 3 * 28 + 4, 10, 26, 26);
        var gear = IconButton("gearshape", "⚙", L.T("Settings…"), () => { Hide(); _openSettings(); });
        gear.Frame = Ui.Rect(Width - Pad - 2 * 28 + 4, 10, 26, 26);
        var close = IconButton("xmark", "✕", L.T("Close (Esc)"), Hide);
        close.Frame = Ui.Rect(Width - Pad - 28 + 4, 10, 26, 26);

        // Row 2: mode.
        _modes = new NSSegmentedControl(Ui.Rect(Pad, 44, Width - 2 * Pad, 24))
        {
            SegmentCount = 3,
            TrackingMode = NSSegmentSwitchTracking.SelectOne,
        };
        _modes.SetLabel(L.T("Translate"), 0);
        _modes.SetLabel(L.T("Thesaurus"), 1);
        _modes.SetLabel(L.T("Convert"), 2);
        for (var i = 0; i < 3; i++)
        {
            _modes.SetWidth((NFloat)((Width - 2 * Pad - 8) / 3), i);
        }

        _modes.Activated += (_, _) =>
        {
            var mode = (LookupMode)(int)_modes.SelectedSegment;
            var text = _current?.Text ?? _search.StringValue.Trim();
            Show(text, mode, remember: true);
        };

        // Content: the result text, or the converter.
        _text = new NSTextView(Ui.Rect(0, 0, Width - 2 * Pad, 100))
        {
            Editable = false,
            Selectable = true,
            DrawsBackground = false,
            VerticallyResizable = true,
            HorizontallyResizable = false,
            AutoresizingMask = NSViewResizingMask.WidthSizable,
            TextContainerInset = Ui.Size(0, 2),
            Delegate = new LinkDelegate(OnLink),
        };
        _text.TextContainer!.WidthTracksTextView = true;
        _scroll = new NSScrollView(Ui.Rect(Pad, ContentTop, Width - 2 * Pad, 100))
        {
            HasVerticalScroller = true,
            AutohidesScrollers = true,
            DrawsBackground = false,
            BorderType = NSBorderType.NoBorder,
            DocumentView = _text,
        };
        _converter = new ConverterView(Ui.Rect(Pad, ContentTop, Width - 2 * Pad, ConverterView.ViewHeight), engine, settings, saveSettings) { Hidden = true };

        foreach (var view in new NSView[] { _back, _search, _pin, gear, close, _modes, _scroll, _converter })
        {
            root.AddSubview(view);
        }

        // Clicks in other apps; clicks in this panel never reach a global monitor.
        _outsideMonitor = NSEvent.AddGlobalMonitorForEventsMatchingMask(
            NSEventMask.LeftMouseDown | NSEventMask.RightMouseDown | NSEventMask.OtherMouseDown,
            _ =>
            {
                if (_panel.IsVisible && _pin.State != NSCellStateValue.On && _settings().CloseWhenClickingOutside)
                {
                    Hide();
                }
            });

        _keyMonitor = NSEvent.AddLocalMonitorForEventsMatchingMask(NSEventMask.KeyDown, e =>
        {
            if (!_panel.IsKeyWindow)
            {
                return e;
            }

            const ushort escape = 0x35;
            const ushort leftArrow = 0x7B;
            if (e.KeyCode == escape)
            {
                Hide();
                return null!;
            }

            // ⌥← or ⌘[ goes back, as in browsers.
            if ((e.KeyCode == leftArrow && e.ModifierFlags.HasFlag(NSEventModifierMask.AlternateKeyMask))
                || (e.Characters == "[" && e.ModifierFlags.HasFlag(NSEventModifierMask.CommandKeyMask)))
            {
                Back();
                return null!;
            }

            return e;
        })!;
    }

    public bool IsVisible => _panel.IsVisible;

    /// <summary>Looks up the text next to the anchor (top-left coordinates).</summary>
    public void ShowLookup(string text, LookupMode mode, CGPointD anchor)
    {
        _history.Clear();
        Show(text, mode, remember: false);
        Place(anchor);
    }

    /// <summary>An empty card with the search field focused, optionally with a message.</summary>
    public void ShowPrompt(CGPointD anchor, string? message = null)
    {
        CancelLookup();
        _history.Clear();
        _current = null;
        _search.StringValue = "";
        _modes.SelectedSegment = 0;
        ShowText(ResultFormatter.Message(message ?? L.T("Type a word or phrase and press Return."), FontSize));
        Place(anchor);
        _panel.MakeFirstResponder(_search);
    }

    /// <summary>Exchange rates arrived: refresh the converter if it's showing.</summary>
    public void OnRatesRefreshed() => _converter.OnRatesRefreshed();

    public void Hide()
    {
        CancelLookup();
        _panel.OrderOut(null);
    }

    public void Dispose()
    {
        CancelLookup();
        NSEvent.RemoveMonitor(_outsideMonitor);
        NSEvent.RemoveMonitor(_keyMonitor);
        _panel.Close();
    }

    private double FontSize => Math.Clamp(_settings().PopupFontSize, 10, 24);

    private void Show(string text, LookupMode mode, bool remember)
    {
        if (remember && _current is { } current && current != (text, mode))
        {
            _history.Push(current);
        }

        _current = (text, mode);
        _search.StringValue = text;
        _modes.SelectedSegment = (int)mode;
        _back.Enabled = _history.Count > 0;
        CancelLookup();

        if (mode == LookupMode.Convert)
        {
            _scroll.Hidden = true;
            _converter.Hidden = false;
            _converter.Load(text);
            Resize(ConverterView.ViewHeight);
            return;
        }

        _converter.Hidden = true;
        _scroll.Hidden = false;
        ShowText(ResultFormatter.Message(L.T("Translating…"), FontSize));

        var cts = new CancellationTokenSource();
        _lookup = cts;
        var progress = new MainThreadProgress<LookupResult>(r =>
        {
            if (!cts.IsCancellationRequested)
            {
                ShowText(ResultFormatter.Build(r, FontSize));
            }
        });
        _ = RunLookupAsync(text, mode, cts, progress);
    }

    private async Task RunLookupAsync(string text, LookupMode mode, CancellationTokenSource cts, IProgress<LookupResult> progress)
    {
        try
        {
            var result = await _service.LookupAsync(text, mode, cts.Token, progress: progress);
            Ui.Run(() =>
            {
                if (!cts.IsCancellationRequested)
                {
                    ShowText(ResultFormatter.Build(result, FontSize));
                }
            });
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
        }
        catch (TranslationException ex)
        {
            Ui.Run(() => ShowText(ResultFormatter.Message(ex.Message, FontSize, error: true)));
        }
        catch (Exception ex)
        {
            AppPaths.Log("Lookup failed.", ex);
            Ui.Run(() => ShowText(ResultFormatter.Message(ex.Message, FontSize, error: true)));
        }
    }

    private void ShowText(NSAttributedString content)
    {
        _converter.Hidden = true;
        _scroll.Hidden = false;
        _text.TextStorage!.SetString(content);
        _text.Frame = Ui.Rect(0, 0, Width - 2 * Pad, 10);
        _text.SizeToFit();
        Resize(Math.Min((double)_text.Frame.Height + 4, MaxContentHeight));
        _text.ScrollRangeToVisible(new NSRange(0, 0));
    }

    /// <summary>Fits the panel to its content, keeping the top edge where it was.</summary>
    private void Resize(double contentHeight)
    {
        var height = ContentTop + contentHeight + Pad;
        var frame = _panel.Frame;
        var top = (double)frame.Y + (double)frame.Height;
        _scroll.Frame = Ui.Rect(Pad, ContentTop, Width - 2 * Pad, contentHeight);
        _panel.SetFrame(Ui.Rect((double)frame.X, top - height, Width, height), true);
    }

    /// <summary>Shows the panel below-right of the anchor, kept on the anchor's screen.</summary>
    private void Place(CGPointD anchor)
    {
        var point = Ui.ToAppKit(anchor);
        var screen = NSScreen.Screens.FirstOrDefault(s => s.Frame.Contains(point)) ?? NSScreen.MainScreen;
        var area = screen?.VisibleFrame ?? Ui.Rect(0, 0, 1440, 900);
        var height = (double)_panel.Frame.Height;

        var (left, bottom, right, top) = ((double)area.X, (double)area.Y, (double)area.GetMaxX(), (double)area.GetMaxY());

        var x = (double)point.X + 12;
        if (x + Width > right)
        {
            x = (double)point.X - 12 - Width;
        }

        var y = (double)point.Y - 12 - height;
        if (y < bottom)
        {
            y = (double)point.Y + 12;
        }

        x = Math.Clamp(x, left, Math.Max(left, right - Width));
        y = Math.Clamp(y, bottom, Math.Max(bottom, top - height));
        _panel.SetFrame(Ui.Rect(x, y, Width, height), true);
        _panel.MakeKeyAndOrderFront(null);
    }

    private void Back()
    {
        if (_history.Count > 0)
        {
            var (text, mode) = _history.Pop();
            _current = null;
            Show(text, mode, remember: false);
        }
    }

    private void OnLink(string link)
    {
        if (ResultFormatter.WordOf(link) is { Length: > 0 } word)
        {
            Show(word, AutoMode(word, _current?.Mode ?? LookupMode.Translate), remember: true);
        }
        else if (link.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            Ui.OpenUrl(link);
        }
    }

    private LookupMode AutoMode(string text, LookupMode mode) =>
        mode != LookupMode.Convert && _settings().AutoConvertNumbers && QuantityParser.LooksLikeQuantity(text) ? LookupMode.Convert : mode;

    private void CancelLookup()
    {
        _lookup?.Cancel();
        _lookup?.Dispose();
        _lookup = null;
    }

    private static NSButton IconButton(string symbol, string fallback, string tip, Action click)
    {
        var button = new NSButton(Ui.Rect(0, 0, 26, 26)) { Bordered = false, ToolTip = tip, Title = "" };
        if (NSImage.GetSystemSymbol(symbol, tip) is { } image)
        {
            button.Image = image;
            button.ImagePosition = NSCellImagePosition.ImageOnly;
        }
        else
        {
            button.Title = fallback;
        }

        button.Activated += (_, _) => click();
        return button;
    }

    private sealed class LinkDelegate : NSTextViewDelegate
    {
        private readonly Action<string> _onLink;

        public LinkDelegate(Action<string> onLink)
        {
            _onLink = onLink;
        }

        public override bool LinkClicked(NSTextView textView, NSObject link, nuint charIndex)
        {
            var url = link is NSUrl u ? u.AbsoluteString : link.ToString();
            _onLink(url ?? "");
            return true;
        }
    }
}

/// <summary>Reports progress on the main thread (whatever thread the lookup continues on).</summary>
internal sealed class MainThreadProgress<T> : IProgress<T>
{
    private readonly Action<T> _report;

    public MainThreadProgress(Action<T> report)
    {
        _report = report;
    }

    public void Report(T value) => Ui.Run(() => _report(value));
}
