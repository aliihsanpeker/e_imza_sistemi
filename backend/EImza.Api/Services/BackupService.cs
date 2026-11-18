using System.Diagnostics;
using EImza.Api.Data;
using Npgsql;

namespace EImza.Api.Services;

/// <summary>
/// Her gün belirli saatte PostgreSQL yedeği alır (pg_dump, özel/sıkıştırılmış biçim),
/// eski yedekleri saklama süresine göre siler ve işlemi activity_log'a 'system' olarak yazar.
/// DB çökse bile verinin geri alınabilmesi için. Ayarlar: appsettings.json → "Backup".
/// </summary>
public class BackupService(IServiceProvider services, IConfiguration config, ILogger<BackupService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var section = config.GetSection("Backup");
        if (!section.GetValue("Enabled", true))
        {
            logger.LogInformation("Yedekleme kapalı (Backup:Enabled=false).");
            return;
        }

        var hour = section.GetValue("Hour", 2);
        var retentionDays = section.GetValue("RetentionDays", 14);
        var directory = section.GetValue<string>("Directory") ?? "backups";
        var pgDumpPath = section.GetValue<string>("PgDumpPath") ?? "pg_dump";
        var connectionString = config.GetConnectionString("Default");

        Directory.CreateDirectory(directory);
        logger.LogInformation("Yedekleme servisi aktif. Günlük saat {Hour}:00, saklama {Days} gün, klasör {Dir}.",
            hour, retentionDays, directory);

        while (!stoppingToken.IsCancellationRequested)
        {
            var now = DateTimeOffset.Now;
            var next = now.Date.AddHours(hour);
            if (next <= now) next = next.AddDays(1);

            try { await Task.Delay(next - now, stoppingToken); }
            catch (TaskCanceledException) { break; }

            await RunBackupAsync(connectionString, directory, pgDumpPath, retentionDays, stoppingToken);
        }
    }

    private async Task RunBackupAsync(string? connectionString, string directory, string pgDumpPath,
        int retentionDays, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            logger.LogWarning("Yedekleme atlandı: bağlantı dizesi yok.");
            return;
        }

        try
        {
            var csb = new NpgsqlConnectionStringBuilder(connectionString);
            var file = Path.Combine(directory, $"eimza-{DateTime.Now:yyyyMMdd-HHmmss}.dump");

            var psi = new ProcessStartInfo
            {
                FileName = pgDumpPath,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-h"); psi.ArgumentList.Add(csb.Host ?? "localhost");
            psi.ArgumentList.Add("-p"); psi.ArgumentList.Add((csb.Port == 0 ? 5432 : csb.Port).ToString());
            psi.ArgumentList.Add("-U"); psi.ArgumentList.Add(csb.Username ?? "postgres");
            psi.ArgumentList.Add("-d"); psi.ArgumentList.Add(csb.Database ?? "eimza");
            psi.ArgumentList.Add("-F"); psi.ArgumentList.Add("c");  // custom/compressed
            psi.ArgumentList.Add("-f"); psi.ArgumentList.Add(file);
            psi.Environment["PGPASSWORD"] = csb.Password ?? "";

            using var proc = Process.Start(psi);
            if (proc is null) { logger.LogError("pg_dump başlatılamadı: {Path}", pgDumpPath); return; }

            var stderr = await proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct);

            if (proc.ExitCode != 0)
            {
                logger.LogError("Yedekleme başarısız (çıkış {Code}): {Err}", proc.ExitCode, stderr);
                await LogAsync("backup_failed", file, $"{{\"exitCode\":{proc.ExitCode}}}");
                return;
            }

            var size = new FileInfo(file).Length;
            logger.LogInformation("Yedek alındı: {File} ({Size} bayt).", file, size);
            CleanupOldBackups(directory, retentionDays);
            await LogAsync("backup", file, $"{{\"sizeBytes\":{size}}}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Yedekleme sırasında hata.");
            await LogAsync("backup_failed", null, $"{{\"error\":\"{ex.GetType().Name}\"}}");
        }
    }

    private static void CleanupOldBackups(string directory, int retentionDays)
    {
        var cutoff = DateTime.Now.AddDays(-retentionDays);
        foreach (var f in Directory.GetFiles(directory, "eimza-*.dump"))
            if (File.GetLastWriteTime(f) < cutoff)
                File.Delete(f);
    }

    private async Task LogAsync(string action, string? target, string detail)
    {
        try
        {
            using var scope = services.CreateScope();
            var log = scope.ServiceProvider.GetRequiredService<IActivityLogger>();
            await log.WriteAsync("system", null, action, target: target, detail: detail);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Yedekleme kaydı activity_log'a yazılamadı.");
        }
    }
}
