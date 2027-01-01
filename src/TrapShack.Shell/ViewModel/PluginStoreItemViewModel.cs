using System;
using System.Threading.Tasks;
using System.Windows.Media;
using CommunityToolkit.Mvvm.DependencyInjection;
using CommunityToolkit.Mvvm.Input;
using TrapShack.Shell.Core.Plugin;
using TrapShack.Shell.Helper;
using TrapShack.Shell.Infrastructure.Image;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;
using Version = SemanticVersioning.Version;

namespace TrapShack.Shell.ViewModel
{
    public partial class PluginStoreItemViewModel : BaseModel
    {
        private readonly UserPlugin _newPlugin;
        private readonly PluginPair _oldPluginPair;

        public PluginStoreItemViewModel(UserPlugin plugin)
        {
            _newPlugin = plugin;
            _oldPluginPair = PluginManager.GetPluginForId(plugin.ID);
        }

        public string ID => _newPlugin.ID;
        public string Name => _newPlugin.Name;
        public string Description => _newPlugin.Description;
        public string Author => _newPlugin.Author;
        public string Version => _newPlugin.Version;
        public string Language => _newPlugin.Language;
        public string Website => _newPlugin.Website;
        public string UrlDownload => _newPlugin.UrlDownload;
        public string UrlSourceCode => _newPlugin.UrlSourceCode;

        private bool _imageRequested;
        private ImageSource _image = ImageLoader.LoadingImage;
        public ImageSource Image
        {
            get
            {
                if (!_imageRequested)
                {
                    _imageRequested = true;
                    _ = LoadImageAsync();
                }

                return _image;
            }
            private set
            {
                _image = value;
                OnPropertyChanged();
            }
        }

        private async Task LoadImageAsync()
        {
            // Not cached, because the store has hundreds of icons
            var image = await App.API.LoadImageAsync(_newPlugin.IcoPath, cacheImage: false);
            Image = AccentIcons.Apply(image, _newPlugin.IcoPath, Ioc.Default.GetRequiredService<Settings>().MatchAppIcons);
        }

        public DateTime? DateAdded => _newPlugin.DateAdded;
        public DateTime? UpdatedDate => _newPlugin.LatestReleaseDate;

        public bool LabelInstalled => _oldPluginPair != null;
        public bool LabelUpdate => LabelInstalled && new Version(_newPlugin.Version) > new Version(_oldPluginPair.Metadata.Version);

        internal const string None = "None";
        internal const string RecentlyUpdated = "RecentlyUpdated";
        internal const string NewRelease = "NewRelease";
        internal const string Installed = "Installed";

        public string InstallCategory => LabelInstalled ? Installed : None;

        public string DefaultCategory
        {
            get
            {
                string category = None;
                if (_newPlugin.LatestReleaseDate is not null && 
                    DateTime.Now - _newPlugin.LatestReleaseDate < TimeSpan.FromDays(7))
                {
                    category = RecentlyUpdated;
                }
                if (_newPlugin.DateAdded is not null && 
                    DateTime.Now - _newPlugin.DateAdded < TimeSpan.FromDays(7))
                {
                    category = NewRelease;
                }
                if (_oldPluginPair != null)
                {
                    category = Installed;
                }

                return category;
            }
        }

        [RelayCommand]
        private async Task ShowCommandQueryAsync(string action)
        {
            switch (action)
            {
                case "install":
                    await PluginInstaller.InstallPluginAndCheckRestartAsync(_newPlugin);
                    break;
                case "uninstall":
                    await PluginInstaller.UninstallPluginAndCheckRestartAsync(_oldPluginPair.Metadata);
                    break;
                case "update":
                    await PluginInstaller.UpdatePluginAndCheckRestartAsync(_newPlugin, _oldPluginPair.Metadata);
                    break;
                default:
                    break;
            }
        }
    }
}
