using System.Runtime.InteropServices;

namespace Milon.Mac;

[StructLayout(LayoutKind.Sequential)]
internal struct CGPointD
{
    public double X;
    public double Y;

    public CGPointD(double x, double y)
    {
        X = x;
        Y = y;
    }
}

[StructLayout(LayoutKind.Sequential)]
internal struct CFRangeL
{
    public nint Location;
    public nint Length;

    public CFRangeL(nint location, nint length)
    {
        Location = location;
        Length = length;
    }
}

/// <summary>The C APIs Milon needs that have no (or no stable) .NET binding: Carbon hotkeys, event taps, Accessibility.</summary>
internal static unsafe class Native
{
    private const string Carbon = "/System/Library/Frameworks/Carbon.framework/Carbon";
    private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
    private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    private const string ApplicationServices = "/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices";

    // ---- Carbon hotkeys -------------------------------------------------------------------------------------------

    public const uint KEventClassKeyboard = 0x6B657962; // 'keyb'
    public const uint KEventHotKeyPressed = 5;
    public const uint KEventParamDirectObject = 0x2D2D2D2D; // '----'
    public const uint TypeEventHotKeyID = 0x686B6964; // 'hkid'

    [StructLayout(LayoutKind.Sequential)]
    public struct EventTypeSpec
    {
        public uint EventClass;
        public uint EventKind;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct EventHotKeyID
    {
        public uint Signature;
        public uint Id;
    }

    [DllImport(Carbon)]
    public static extern IntPtr GetApplicationEventTarget();

    [DllImport(Carbon)]
    public static extern int InstallEventHandler(IntPtr target, IntPtr handler, uint numTypes, EventTypeSpec* list, IntPtr userData, out IntPtr handlerRef);

    [DllImport(Carbon)]
    public static extern int RemoveEventHandler(IntPtr handlerRef);

    [DllImport(Carbon)]
    public static extern int RegisterEventHotKey(uint keyCode, uint modifiers, EventHotKeyID id, IntPtr target, uint options, out IntPtr hotKeyRef);

    [DllImport(Carbon)]
    public static extern int UnregisterEventHotKey(IntPtr hotKeyRef);

    [DllImport(Carbon)]
    public static extern int GetEventParameter(IntPtr evt, uint name, uint desiredType, IntPtr actualType, nuint bufferSize, IntPtr actualSize, EventHotKeyID* data);

    // ---- CoreGraphics events ---------------------------------------------------------------------------------------

    public const uint KCGHIDEventTap = 0;
    public const uint KCGSessionEventTap = 1;
    public const uint KCGHeadInsertEventTap = 0;
    public const uint KCGEventTapOptionDefault = 0;
    public const int KCGEventSourceStateHIDSystemState = 1;

    public const uint KCGEventLeftMouseDown = 1;
    public const uint KCGEventLeftMouseUp = 2;
    public const uint KCGEventRightMouseDown = 3;
    public const uint KCGEventRightMouseUp = 4;
    public const uint KCGEventOtherMouseDown = 25;
    public const uint KCGEventOtherMouseUp = 26;
    public const uint KCGEventTapDisabledByTimeout = 0xFFFFFFFE;
    public const uint KCGEventTapDisabledByUserInput = 0xFFFFFFFF;

    public const uint KCGMouseEventClickState = 1;
    public const uint KCGMouseEventButtonNumber = 3;

    public const ulong FlagShift = 0x00020000;
    public const ulong FlagControl = 0x00040000;
    public const ulong FlagOption = 0x00080000;
    public const ulong FlagCommand = 0x00100000;

    [DllImport(CoreGraphics)]
    public static extern IntPtr CGEventTapCreate(uint tap, uint place, uint options, ulong eventsOfInterest, IntPtr callback, IntPtr userInfo);

    [DllImport(CoreGraphics)]
    public static extern void CGEventTapEnable(IntPtr tap, byte enable);

    [DllImport(CoreGraphics)]
    public static extern ulong CGEventGetFlags(IntPtr evt);

    [DllImport(CoreGraphics)]
    public static extern void CGEventSetFlags(IntPtr evt, ulong flags);

    [DllImport(CoreGraphics)]
    public static extern CGPointD CGEventGetLocation(IntPtr evt);

    [DllImport(CoreGraphics)]
    public static extern long CGEventGetIntegerValueField(IntPtr evt, uint field);

    [DllImport(CoreGraphics)]
    public static extern void CGEventSetIntegerValueField(IntPtr evt, uint field, long value);

    [DllImport(CoreGraphics)]
    public static extern IntPtr CGEventCreateKeyboardEvent(IntPtr source, ushort virtualKey, byte keyDown);

    [DllImport(CoreGraphics)]
    public static extern IntPtr CGEventCreateMouseEvent(IntPtr source, uint mouseType, CGPointD position, uint mouseButton);

    [DllImport(CoreGraphics)]
    public static extern void CGEventPost(uint tap, IntPtr evt);

    [DllImport(CoreGraphics)]
    public static extern ulong CGEventSourceFlagsState(int stateId);

    // ---- CoreFoundation -------------------------------------------------------------------------------------------

    [DllImport(CoreFoundation)]
    public static extern void CFRelease(IntPtr cf);

    [DllImport(CoreFoundation)]
    public static extern nuint CFGetTypeID(IntPtr cf);

    [DllImport(CoreFoundation)]
    public static extern nuint CFStringGetTypeID();

    [DllImport(CoreFoundation)]
    public static extern nint CFStringGetLength(IntPtr str);

    [DllImport(CoreFoundation)]
    public static extern void CFStringGetCharacters(IntPtr str, CFRangeL range, char* buffer);

    [DllImport(CoreFoundation)]
    public static extern IntPtr CFStringCreateWithCharacters(IntPtr alloc, char* chars, nint numChars);

    [DllImport(CoreFoundation)]
    public static extern nuint CFNumberGetTypeID();

    [DllImport(CoreFoundation)]
    public static extern byte CFNumberGetValue(IntPtr number, nint theType, long* valuePtr);

    [DllImport(CoreFoundation)]
    public static extern IntPtr CFMachPortCreateRunLoopSource(IntPtr allocator, IntPtr port, nint order);

    [DllImport(CoreFoundation)]
    public static extern IntPtr CFRunLoopGetMain();

    [DllImport(CoreFoundation)]
    public static extern void CFRunLoopAddSource(IntPtr runLoop, IntPtr source, IntPtr mode);

    [DllImport(CoreFoundation)]
    public static extern void CFRunLoopRemoveSource(IntPtr runLoop, IntPtr source, IntPtr mode);

    [DllImport(CoreFoundation)]
    public static extern void CFMachPortInvalidate(IntPtr port);

    private static readonly Lazy<IntPtr> CommonModes = new(() => ReadGlobal(CoreFoundation, "kCFRunLoopCommonModes"));
    private static readonly Lazy<IntPtr> BooleanTrue = new(() => ReadGlobal(CoreFoundation, "kCFBooleanTrue"));

    public static IntPtr RunLoopCommonModes => CommonModes.Value;

    public static IntPtr CFTrue => BooleanTrue.Value;

    /// <summary>The value of an exported global (e.g. a CFStringRef constant).</summary>
    private static IntPtr ReadGlobal(string library, string symbol)
    {
        var handle = NativeLibrary.Load(library);
        return Marshal.ReadIntPtr(NativeLibrary.GetExport(handle, symbol));
    }

    /// <summary>A new CFString (release it with CFRelease).</summary>
    public static IntPtr CreateCFString(string text)
    {
        fixed (char* chars = text)
        {
            return CFStringCreateWithCharacters(IntPtr.Zero, chars, text.Length);
        }
    }

    /// <summary>The text of a CFString; null for anything else.</summary>
    public static string? StringFrom(IntPtr cf)
    {
        if (cf == IntPtr.Zero || CFGetTypeID(cf) != CFStringGetTypeID())
        {
            return null;
        }

        var length = CFStringGetLength(cf);
        if (length == 0)
        {
            return "";
        }

        var buffer = new char[length];
        fixed (char* p = buffer)
        {
            CFStringGetCharacters(cf, new CFRangeL(0, length), p);
        }

        return new string(buffer);
    }

    public static long? NumberFrom(IntPtr cf)
    {
        if (cf == IntPtr.Zero || CFGetTypeID(cf) != CFNumberGetTypeID())
        {
            return null;
        }

        long value;
        const nint kCFNumberSInt64Type = 4;
        return CFNumberGetValue(cf, kCFNumberSInt64Type, &value) != 0 ? value : null;
    }

    // ---- Accessibility --------------------------------------------------------------------------------------------

    public const int KAXErrorSuccess = 0;
    public const int KAXValueCGPointType = 1;
    public const int KAXValueCFRangeType = 4;

    [DllImport(ApplicationServices)]
    public static extern byte AXIsProcessTrusted();

    [DllImport(ApplicationServices)]
    public static extern byte AXIsProcessTrustedWithOptions(IntPtr options);

    [DllImport(ApplicationServices)]
    public static extern IntPtr AXUIElementCreateSystemWide();

    [DllImport(ApplicationServices)]
    public static extern IntPtr AXUIElementCreateApplication(int pid);

    [DllImport(ApplicationServices)]
    public static extern int AXUIElementGetPid(IntPtr element, out int pid);

    [DllImport(ApplicationServices)]
    public static extern int AXUIElementCopyAttributeValue(IntPtr element, IntPtr attribute, out IntPtr value);

    [DllImport(ApplicationServices)]
    public static extern int AXUIElementSetAttributeValue(IntPtr element, IntPtr attribute, IntPtr value);

    [DllImport(ApplicationServices)]
    public static extern int AXUIElementCopyParameterizedAttributeValue(IntPtr element, IntPtr attribute, IntPtr parameter, out IntPtr value);

    [DllImport(ApplicationServices)]
    public static extern int AXUIElementCopyElementAtPosition(IntPtr application, float x, float y, out IntPtr element);

    [DllImport(ApplicationServices)]
    public static extern int AXUIElementSetMessagingTimeout(IntPtr element, float timeoutInSeconds);

    [DllImport(ApplicationServices)]
    public static extern IntPtr AXValueCreate(int type, void* value);

    [DllImport(ApplicationServices)]
    public static extern byte AXValueGetValue(IntPtr value, int type, void* valuePtr);
}
