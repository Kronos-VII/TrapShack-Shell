using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TrapShack.Shell.Infrastructure;
using TrapShack.Shell.Infrastructure.Http;
using TrapShack.Shell.Plugin;
using Velopack;
using Velopack.Sources;

namespace TrapShack.Shell.Core
{
    public enum UpdateState
    {
        Idle,
        Checking,
        UpToDate,
        Downloading,
        ReadyToInstall,
        Failed
    }

    /// <summary>
    /// Gets new versions from the releases of the GitHub repository. A downloaded version is installed
    /// by <see cref="RestartToUpdate"/>, or else the next time the app starts.
    /// </summary>
    public class Updater : BaseModel
    {
        private static readonly string ClassName = nameof(Updater);

        private readonly IPublicAPI _api;
        private readonly SemaphoreSlim _lock = new(1);

        private UpdateManager _manager;
        private UpdateInfo _update;
        private string _newVersion;

        public Updater(IPublicAPI api, string gitHubRepository)
        {
            _api = api;
            GitHubRepository = gitHubRepository;
            CreateSource = () => new GithubSource(GitHubRepository, null, false, new Downloader());
        }

        public string GitHubRepository { get; }

        /// <summary>
        /// Only copies that come from the installer or the portable download can replace themselves.
        /// </summary>
        public bool CanUpdate => Constant.IsInstalled && !string.IsNullOrEmpty(GitHubRepository);

        public UpdateState State { get; private set; }

        /// <summary>
        /// Percentage of the download.
        /// </summary>
        public int Progress { get; private set; }

        public bool IsDownloading => State == UpdateState.Downloading;
        public bool IsReadyToInstall => State == UpdateState.ReadyToInstall;
        public bool CanCheck => CanUpdate && State is not (UpdateState.Checking or UpdateState.Downloading or UpdateState.ReadyToInstall);

        public string StatusText => !CanUpdate ? Localize.updateStatusNotInstalled() : State switch
        {
            UpdateState.Checking => Localize.updateStatusChecking(),
            UpdateState.UpToDate => Localize.updateStatusUpToDate(),
            UpdateState.Downloading => Localize.updateStatusDownloading(_newVersion, Progress),
            UpdateState.ReadyToInstall => Localize.updateStatusReady(_newVersion),
            UpdateState.Failed => Localize.updateStatusFailed(),
            _ => Localize.updateStatusIdle()
        };

        // Replaced in tests
        internal Func<IUpdateSource> CreateSource { get; set; }

        /// <summary>
        /// Looks for a new version and downloads it.
        /// </summary>
        public async Task CheckAsync()
        {
            if (!CanUpdate) return;

            await _lock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (IsReadyToInstall) return;

                SetState(UpdateState.Checking);
                _manager = new UpdateManager(CreateSource());
                _update = await _manager.CheckForUpdatesAsync().ConfigureAwait(false);
                if (_update == null)
                {
                    SetState(UpdateState.UpToDate);
                    return;
                }

                _newVersion = _update.TargetFullRelease.Version.ToString();
                _api.LogInfo(ClassName, $"Downloading version <{_newVersion}>");
                SetState(UpdateState.Downloading);
                await _manager.DownloadUpdatesAsync(_update, progress => SetState(UpdateState.Downloading, progress))
                    .ConfigureAwait(false);
                SetState(UpdateState.ReadyToInstall);
            }
            catch (Exception e)
            {
                _api.LogException(ClassName, "Unable to update", e);
                SetState(UpdateState.Failed);
            }
            finally
            {
                _lock.Release();
            }
        }

        /// <summary>
        /// The regular check in the background. It stays out of games and videos, and only tells about a new version.
        /// </summary>
        public async Task CheckInBackgroundAsync()
        {
            if (!CanUpdate || IsReadyToInstall) return;

            await WaitWhileFullscreenAsync().ConfigureAwait(false);
            await CheckAsync().ConfigureAwait(false);
            await WaitWhileFullscreenAsync().ConfigureAwait(false);
            if (IsReadyToInstall) ShowResult();
        }

        /// <summary>
        /// Checks for a command, where the result is a notification.
        /// </summary>
        public async Task CheckAndShowResultAsync()
        {
            await CheckAsync().ConfigureAwait(false);
            ShowResult();
        }

        /// <summary>
        /// Installs the downloaded version, which takes a few seconds, and starts the app again.
        /// </summary>
        public void RestartToUpdate()
        {
            if (!IsReadyToInstall) return;

            _api.SaveAppAllSettings();
            _manager.ApplyUpdatesAndRestart(_update);
        }

        private void ShowResult()
        {
            if (IsReadyToInstall)
                _api.ShowMsgWithButton(StatusText, Localize.updateRestart(), RestartToUpdate);
            else
                _api.ShowMsg(StatusText);
        }

        private void SetState(UpdateState state, int progress = 0)
        {
            State = state;
            Progress = progress;
            // All of the public properties depend on the state
            OnPropertyChanged(string.Empty);
        }

        private static async Task WaitWhileFullscreenAsync()
        {
            while (Win32Helper.IsForegroundWindowFullscreen())
                await Task.Delay(TimeSpan.FromMinutes(1)).ConfigureAwait(false);
        }

        /// <summary>
        /// Downloads with the proxy settings of the app.
        /// </summary>
        private class Downloader : HttpClientFileDownloader
        {
            protected override HttpClientHandler CreateHttpClientHandler()
            {
                var handler = base.CreateHttpClientHandler();
                handler.Proxy = Http.WebProxy;
                return handler;
            }
        }
    }
}
