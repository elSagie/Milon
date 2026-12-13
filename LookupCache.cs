using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Milon;

/// <summary>
/// Remembers lookups (in memory and in %APPDATA%\Milon\cache.json) so repeated words don't call the
/// online services again. Least-recently-used entries are dropped above the capacity; entries expire after the TTL.
/// </summary>
public sealed class LookupCache
{
    private static readonly JsonSerializerOptions Options = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly object _gate = new();
    private readonly string? _filePath;
    private readonly int _capacity;
    private readonly TimeSpan _ttl;
    private Dictionary<string, Entry>? _entries;
    private bool _dirty;
    private bool _saveScheduled;
    private DateTime _lastStamp;

    /// <param name="filePath">Null keeps the cache in memory only.</param>
    public LookupCache(string? filePath, int capacity = 1500, TimeSpan? ttl = null)
    {
        _filePath = filePath;
        _capacity = Math.Max(10, capacity);
        _ttl = ttl ?? TimeSpan.FromDays(30);
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return Entries.Count;
            }
        }
    }

    private Dictionary<string, Entry> Entries => _entries ??= Load();

    /// <summary>Strictly increasing, so the least-recently-used order has no ties.</summary>
    private DateTime Stamp()
    {
        var now = DateTime.UtcNow;
        _lastStamp = now > _lastStamp ? now : _lastStamp.AddTicks(1);
        return _lastStamp;
    }

    public bool TryGet(string key, out ProviderLookup lookup)
    {
        lock (_gate)
        {
            if (Entries.TryGetValue(key, out var entry) && entry.Value != null && DateTime.UtcNow < entry.Expires)
            {
                entry.Used = Stamp();
                lookup = entry.Value;
                return true;
            }
        }

        lookup = null!;
        return false;
    }

    /// <param name="ttl">How long the entry is valid; the cache's default when null.</param>
    public void Set(string key, ProviderLookup lookup, TimeSpan? ttl = null)
    {
        lock (_gate)
        {
            var now = Stamp();
            Entries[key] = new Entry { Value = lookup, Expires = DateTime.UtcNow + (ttl ?? _ttl), Used = now };
            if (Entries.Count > _capacity)
            {
                // Drop the least recently used tenth in one go.
                foreach (var old in Entries.OrderBy(e => e.Value.Used).Take(Entries.Count - _capacity * 9 / 10).Select(e => e.Key).ToList())
                {
                    Entries.Remove(old);
                }
            }

            _dirty = true;
            if (_filePath == null || _saveScheduled)
            {
                return;
            }

            _saveScheduled = true;
        }

        // Batches the writes of a burst of lookups into one.
        _ = Task.Delay(TimeSpan.FromSeconds(5)).ContinueWith(_ => Flush(), TaskScheduler.Default);
    }

    public void Flush()
    {
        string json;
        lock (_gate)
        {
            _saveScheduled = false;
            if (!_dirty || _filePath == null || _entries == null)
            {
                return;
            }

            json = JsonSerializer.Serialize(_entries, Options);
            _dirty = false;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            var temp = _filePath + ".tmp";
            File.WriteAllText(temp, json);
            File.Move(temp, _filePath, overwrite: true);
        }
        catch (Exception ex)
        {
            AppPaths.Log("Saving the lookup cache failed.", ex);
        }
    }

    private Dictionary<string, Entry> Load()
    {
        if (_filePath != null)
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    var loaded = JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(_filePath), Options);
                    if (loaded != null)
                    {
                        var now = DateTime.UtcNow;
                        foreach (var expired in loaded.Where(e => e.Value?.Value == null || now >= e.Value.Expires).Select(e => e.Key).ToList())
                        {
                            loaded.Remove(expired);
                        }

                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                AppPaths.Log("The lookup cache could not be read; starting empty.", ex);
            }
        }

        return new Dictionary<string, Entry>();
    }

    private sealed class Entry
    {
        public ProviderLookup? Value { get; set; }
        public DateTime Expires { get; set; }
        public DateTime Used { get; set; }
    }
}
