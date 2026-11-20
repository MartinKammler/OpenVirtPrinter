using System.IO;
using OpenVirtPrinter.Capture;
using Path = System.IO.Path;

namespace OpenVirtPrinter.App;

/// <summary>
/// Takes over what this program left behind while it was called Open-LeanPrint.
/// <para>
/// Upgrading from it removes the old program, its service, its printer and its
/// machine-wide folder - the old uninstaller does that - but not what lives in
/// the user's own profile: the settings, and jobs the app itself captured that
/// nobody has collected. Without this, the first start after the update would
/// begin with default settings, and those jobs would never be seen again.
/// </para>
/// </summary>
internal static class LegacyData
{
    private const string OldName = "OpenLeanPrint";

    /// <summary>Runs once per start; does nothing when there is nothing old, or the new settings exist already.</summary>
    public static void Migrate()
    {
        try { MigrateSettings(); }
        catch (Exception ex) { App.Log($"could not take over the Open-LeanPrint settings: {ex.Message}"); }

        try { MigrateCapturedJobs(); }
        catch (Exception ex) { App.Log($"could not take over the Open-LeanPrint jobs: {ex.Message}"); }
    }

    private static void MigrateSettings()
    {
        string oldFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), OldName);
        string oldFile = Path.Combine(oldFolder, "settings.json");

        // The new file existing means this has run before, or the user has
        // already set things up afresh - either way, theirs wins.
        if (!File.Exists(oldFile) || File.Exists(AppSettings.FilePath)) return;

        Directory.CreateDirectory(Path.GetDirectoryName(AppSettings.FilePath)!);
        File.Copy(oldFile, AppSettings.FilePath);
        App.Log("took over the settings from Open-LeanPrint");
    }

    private static void MigrateCapturedJobs()
    {
        string oldFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), OldName, "captured");
        if (!Directory.Exists(oldFolder)) return;

        int moved = 0;
        foreach (string job in Directory.EnumerateFiles(oldFolder, "job-*.pdf"))
        {
            Directory.CreateDirectory(CaptureLocations.DefaultFolder);
            string target = Path.Combine(CaptureLocations.DefaultFolder, "job-legacy-" + Path.GetFileName(job)[4..]);
            if (File.Exists(target)) continue;
            File.Move(job, target);
            moved++;
        }

        if (moved > 0) App.Log($"took over {moved} uncollected job(s) from Open-LeanPrint");

        // Leave nothing behind if nothing is left in it.
        try
        {
            if (!Directory.EnumerateFileSystemEntries(oldFolder).Any())
            {
                Directory.Delete(oldFolder);
                string parent = Path.GetDirectoryName(oldFolder)!;
                if (!Directory.EnumerateFileSystemEntries(parent).Any()) Directory.Delete(parent);
            }
        }
        catch (Exception) { /* tidying only */ }
    }
}
