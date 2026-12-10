// ═══════════════════════════════════════════════════════════════
// File        : RestoreState.cs (.cs)
// Description : Crash-safe snapshot of the pre-change clock state plus its JSON persistence store.
// ───────────────────────────────────────────────────────────────
// Author      : DeZ4p
// Telegram    : https://t.me/DeZ4p
// GitHub      : https://github.com/DeZ4p
// Email       : babak.inj3ct0r@gmail.com
// ═══════════════════════════════════════════════════════════════
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace GtaVPlayApp.Core;

/// <summary>
/// Everything required to put the machine back exactly as it was found.
/// Captured BEFORE any mutation so a crash mid-launch can still be recovered.
/// </summary>
public sealed class RestoreSnapshot
{
    /// <summary>Real local time at capture moment (before the date was spoofed).</summary>
    public DateTime OriginalLocalTime { get; set; }

    /// <summary>Monotonic tick counter at capture — immune to the date change itself.</summary>
    public long CapturedTickCountMs { get; set; }

    /// <summary>True UTC at capture (also pre-change, kept for diagnostics).</summary>
    public DateTime CapturedAtUtc { get; set; }

    /// <summary>Raw value of HKLM\SYSTEM\CurrentControlSet\Services\w32time\Start.</summary>
    public int OriginalW32TimeStart { get; set; }

    /// <summary>Whether the Windows Time service was running when captured.</summary>
    public bool WasServiceRunning { get; set; }

    public static RestoreSnapshot Capture(int originalW32TimeStart, bool wasServiceRunning)
    {
        return new RestoreSnapshot
        {
            OriginalLocalTime = DateTime.Now,
            CapturedTickCountMs = Environment.TickCount64,
            CapturedAtUtc = DateTime.UtcNow,
            OriginalW32TimeStart = originalW32TimeStart,
            WasServiceRunning = wasServiceRunning,
        };
    }

    /// <summary>
    /// Best estimate of the real local time right now: original time plus monotonic elapsed time.
    /// Falls back to the raw original value if the tick delta is impossible (e.g. across reboots).
    /// </summary>
    public DateTime EstimateOriginalLocalTimeNow()
    {
        long elapsedMs = Environment.TickCount64 - CapturedTickCountMs;
        if (elapsedMs < 0 || elapsedMs > TimeSpan.FromDays(7).TotalMilliseconds)
        {
            elapsedMs = 0;
        }

        return OriginalLocalTime.AddMilliseconds(elapsedMs);
    }
}

/// <summary>JSON file store for the pending-restore snapshot (%LOCALAPPDATA%\GtaVPlayApp\restore-state.json).</summary>
public sealed class RestoreStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;

    public RestoreStateStore()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GtaVPlayApp");
        _filePath = Path.Combine(directory, "restore-state.json");
    }

    public bool HasPending => File.Exists(_filePath);

    public RestoreSnapshot? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            return JsonSerializer.Deserialize<RestoreSnapshot>(File.ReadAllText(_filePath), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"[GtaVPlayApp] Restore state load failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>Atomic write — the pending flag must hit disk before the clock is touched.</summary>
    public void Save(RestoreSnapshot snapshot)
    {
        string? directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(snapshot, JsonOptions));
        File.Move(tempPath, _filePath, overwrite: true);
    }

    public void Clear()
    {
        // File.Delete is a no-op when the file is already absent.
        File.Delete(_filePath);
    }
}
