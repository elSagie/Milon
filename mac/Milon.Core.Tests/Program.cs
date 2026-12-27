using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Milon;
using Milon.Mac;

var failures = 0;
var count = 0;

void Check(bool condition, string what, [CallerArgumentExpression(nameof(condition))] string? expression = null)
{
    count++;
    if (!condition)
    {
        failures++;
        Console.WriteLine($"FAIL {what}: {expression}");
    }
}

// Secrets: AES-GCM with the app's key (the Keychain on a Mac) instead of DPAPI.
var key = RandomNumberGenerator.GetBytes(32);
SecretProtector.MasterKey = () => key;
var encrypted = SecretProtector.Protect(" my-azure-key ");
Check(SecretProtector.Unprotect(encrypted) == "my-azure-key", "secret round trip");
Check(!encrypted.Contains("my-azure-key") && encrypted != SecretProtector.Protect("my-azure-key"), "secret is encrypted with a fresh nonce");
Check(SecretProtector.Protect("  ") == "" && SecretProtector.Unprotect("") == "", "empty secret");
var settings = new AppSettings { AzureTranslatorKey = "k1" };
Check(settings.HasAzureKey && settings.AzureTranslatorKey == "k1", "settings keep the key encrypted");
SecretProtector.MasterKey = null;

// Data folder.
if (OperatingSystem.IsMacOS())
{
    Check(AppPaths.DataFolder.EndsWith(Path.Combine("Library", "Application Support", "Milon"), StringComparison.Ordinal), "Mac data folder");
}

// UI strings are embedded in Milon.Core.
Check(L.Available.Count >= 21, "UI languages embedded");
L.Use("he");
Check(L.Language == Lang.Hebrew && L.IsRtl && L.T("Translate") != "Translate", "Hebrew UI strings");
L.Use("en");
Check(L.T("Translate") == "Translate", "English UI strings");

// Settings round trip without Windows types.
var json = SettingsStore.Serialize(new AppSettings { TranslateHotkey = MacDefaults.TranslateHotkey, MyLanguage = "fr", OtherLanguage = "en" });
var loaded = SettingsStore.Deserialize(json)!;
Check(loaded.TranslateHotkey == "Ctrl+Option+T" && loaded.My.Code == "fr", "settings round trip");

// Keyboard shortcuts.
Check(MacHotkey.TryParse("Ctrl+Option+T", out var translate) && translate.KeyCode == 0x11 && translate.CarbonModifiers == 0x1800, "Ctrl+Option+T");
Check(translate.ToString() == "Ctrl+Option+T" && translate.Display == "⌃⌥T", "hotkey text");
Check(MacHotkey.TryParse("cmd + shift + 5", out var five) && five.KeyCode == 0x17 && five.ToString() == "Shift+Cmd+5", "normalized hotkey");
Check(MacHotkey.TryParse("F13", out var f13) && f13.KeyCode == 0x69 && f13.IsSafe, "F13 alone is safe");
Check(MacHotkey.TryParse("T", out var plain) && !plain.IsSafe, "a letter alone is not safe");
Check(!MacHotkey.TryParse("Ctrl+Foo", out _) && !MacHotkey.TryParse("Ctrl+A+B", out _) && !MacHotkey.TryParse("Ctrl", out _), "invalid hotkeys");
Check(MacHotkey.TryParse(MacDefaults.ThesaurusHotkey, out var thesaurus) && thesaurus.IsSafe && thesaurus != translate, "default hotkeys");

// Mouse shortcuts.
Check(MacMouseTrigger.TryParse(MacDefaults.TranslateMouse, out var mouse) && mouse == new MacMouseTrigger(MacModifiers.Option, MacMouseButton.Right), "Option+RightClick");
Check(MacMouseTrigger.TryParse(MacDefaults.ThesaurusMouse, out var mouse2) && mouse2.IsSafe && mouse2 != mouse, "default mouse shortcuts");
Check(MacMouseTrigger.TryParse("RightClick", out var bare) && !bare.IsSafe, "a plain right-click is not safe");
Check(MacMouseTrigger.TryParse("MiddleClick", out var middle) && middle.IsSafe && middle.ToString() == "MiddleClick", "middle click");

// The word under the pointer.
Check(WordFinder.At("Hello world", 7) == "world", "word in the middle");
Check(WordFinder.At("Hello world", 5) == "Hello", "just past a word");
Check(WordFinder.At("don't stop", 2) == "don't", "apostrophe");
Check(WordFinder.At("שלום עולם", 1) == "שלום", "Hebrew");
Check(WordFinder.At("it costs $25 today", 10) == "$25", "price keeps its currency");
Check(WordFinder.At("run 5 km now", 4) == "5 km", "number keeps its unit");
Check(WordFinder.At("a, b", 1) == "a" && WordFinder.At("  ", 1) == null && WordFinder.At("", 0) == null, "no word");

Console.WriteLine(failures == 0 ? $"All {count} checks passed." : $"{failures} of {count} checks failed.");
return failures == 0 ? 0 : 1;
