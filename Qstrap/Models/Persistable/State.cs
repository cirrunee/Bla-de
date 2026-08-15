using System.Windows.Forms;

namespace Qstrap.Models.Persistable
{
    public class State
    {
        public bool TestModeWarningShown { get; set; } = false;

        public bool ShowBloxshadeWarning { get; set; } = false;

        public bool IgnoreOutdatedChannel { get; set; } = false;

        public bool WatcherRunning { get; set; } = false;

        public bool PromptWebView2Install { get; set; } = true;

        public int LastPage { get; set; } = 0;

        /// <summary>
        /// Which round of the stutter-flag cleanup has already run. Kept as a stamp
        /// so the cleanup is a one-off migration and never fights flags the user
        /// deliberately sets in the flag editor afterwards.
        /// </summary>
        public int FlagCleanupVersion { get; set; } = 0;

        /// <summary>
        /// Whether the existing install has been moved onto Blade's own loading
        /// screen. Runs once so a user who deliberately picks another style keeps it.
        /// </summary>
        public bool BladeStyleMigrated { get; set; } = false;

        public AppState Player { get; set; } = new();

        public AppState Studio { get; set; } = new();

        public WindowState SettingsWindow { get; set; } = new();

        public List<string> ModManifest { get; set; } = new();
    }
}