using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace MvcProjem.Services;

public sealed class AdminAuditService
{
    private readonly object gate = new();
    private readonly string logFile;
    private readonly List<AdminAuditEntry> entries = [];

    public AdminAuditService(IWebHostEnvironment environment)
    {
        logFile = Path.Combine(environment.ContentRootPath, "App_Data", "admin-audit.json");
        if (File.Exists(logFile))
            entries.AddRange(JsonSerializer.Deserialize<List<AdminAuditEntry>>(File.ReadAllText(logFile)) ?? []);
    }

    public void Record(string actor, string action, string? target = null)
    {
        lock (gate)
        {
            entries.Insert(0, new AdminAuditEntry(DateTime.UtcNow, actor, action, target));
            if (entries.Count > 500)
                entries.RemoveRange(500, entries.Count - 500);

            var directory = Path.GetDirectoryName(logFile)!;
            Directory.CreateDirectory(directory);
            var temporaryFile = logFile + ".tmp";
            File.WriteAllText(temporaryFile, JsonSerializer.Serialize(entries));
            File.Move(temporaryFile, logFile, true);
        }
    }

    public IReadOnlyList<AdminAuditEntry> GetRecent()
    {
        lock (gate)
            return entries.ToList();
    }
}

public sealed record AdminAuditEntry(DateTime CreatedAt, string Actor, string Action, string? Target);
