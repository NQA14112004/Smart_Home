using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Smart_Home.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableObject? _currentViewModel;

        private readonly System.IServiceProvider _serviceProvider;

        public MainViewModel(System.IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
            // Set default view model
            CurrentViewModel = _serviceProvider.GetService(typeof(DashboardViewModel)) as ObservableObject;
        }

        [RelayCommand]
        private void Navigate(string viewName)
        {
            CurrentViewModel = viewName switch
            {
                "Dashboard" => _serviceProvider.GetService(typeof(DashboardViewModel)) as ObservableObject,
                "Users" => _serviceProvider.GetService(typeof(UsersViewModel)) as ObservableObject,
                "RFIDCards" => _serviceProvider.GetService(typeof(RFIDCardsViewModel)) as ObservableObject,
                "PinCodes" => _serviceProvider.GetService(typeof(PinCodesViewModel)) as ObservableObject,
                "AccessLogs" => _serviceProvider.GetService(typeof(AccessLogsViewModel)) as ObservableObject,
                "DeviceControl" => _serviceProvider.GetService(typeof(DeviceControlViewModel)) as ObservableObject,
                "Alerts" => _serviceProvider.GetService(typeof(AlertsViewModel)) as ObservableObject,
                _ => CurrentViewModel
            };
        }
    }
}
