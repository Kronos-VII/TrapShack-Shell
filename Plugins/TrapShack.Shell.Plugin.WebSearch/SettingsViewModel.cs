namespace TrapShack.Shell.Plugin.WebSearch
{
    public class SettingsViewModel
    {
        public SettingsViewModel(Settings settings)
        {
            Settings = settings;
        }

        public Settings Settings { get; }
    }
}
