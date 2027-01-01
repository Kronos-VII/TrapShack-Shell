using System.Windows.Navigation;
using CommunityToolkit.Mvvm.DependencyInjection;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.ViewModel;

namespace TrapShack.Shell.Resources.Pages
{
    public partial class WelcomePage3
    {
        public Settings Settings { get; } = Ioc.Default.GetRequiredService<Settings>();
        private readonly WelcomeViewModel _viewModel = Ioc.Default.GetRequiredService<WelcomeViewModel>();

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            // Sometimes the navigation is not triggered by button click,
            // so we need to reset the page number
            _viewModel.PageNum = 3;

            if (!IsInitialized)
            {
                InitializeComponent();
            }
            base.OnNavigatedTo(e);
        }
    }
}
