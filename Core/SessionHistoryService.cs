// ═══════════════════════════════════════════════════════════════
// File        : SessionHistoryService.cs (.cs)
// Description : Persists the last game sessions (start, duration, outcome) as JSON.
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

public sealed class SessionRecord
{
    public DateTime StartedAt { get; set; }
    public int DurationSeconds { get; set; }
    public string Outcome { get; set; } = "completed";
    public bool Restored { get; set; }
}

/// <summary>JSON-backed session history (%LOCALAPPDATA%\GtaVPlayApp\history.json), newest first, capped.</summary>
public sealed class SessionHistoryService
{
    private const int MaxRecords = 60;

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _filePath;
    private readonly List<SessionRecord> _records;

    public SessionHistoryService()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GtaVPlayApp");
        _filePath = Path.Combine(directory, "history.json");
        _records = Load();
    }

    public IReadOnlyList<SessionRecord> Records => _records;

    public void Add(SessionRecord record)
    {
        _records.Insert(0, record);
        while (_records.Count > MaxRecords)
        {
            _records.RemoveAt(_records.Count - 1);
        }

        Save();
    }

    public void Clear()
    {
        _records.Clear();
        Save();
    }

    private List<SessionRecord> Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return [];
            }

            return JsonSerializer.Deserialize<List<SessionRecord>>(File.ReadAllText(_filePath), JsonOptions) ?? [];
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"[GtaVPlayApp] History load failed: {ex.Message}");
            return [];
        }
    }

    private void Save()
    {
        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = _filePath + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(_records, JsonOptions));
            File.Move(tempPath, _filePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // History is best-effort — never block the launcher because of it.
            Trace.WriteLine($"[GtaVPlayApp] History save failed: {ex.Message}");
        }
    }
}
