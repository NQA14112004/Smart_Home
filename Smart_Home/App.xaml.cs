using System;
using System.IO;
using System.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Smart_Home.Data;
using Smart_Home.Models;
using Smart_Home.Service;
using Smart_Home.ViewModels;

namespace Smart_Home
{
    public partial class App : Application
    {
        public IServiceProvider ServiceProvider { get; private set; } = null!;
        public IConfiguration Configuration { get; private set; } = null!;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            Configuration = builder.Build();

            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);

            ServiceProvider = serviceCollection.BuildServiceProvider();

            var mqttService = ServiceProvider.GetRequiredService<IMqttService>();
            await mqttService.ConnectAsync();

            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            mainWindow.Show();
        }

        private void ConfigureServices(IServiceCollection services)
        {
            services.Configure<MqttOptions>(options =>
            {
                options.Host = Configuration["MqttOptions:Host"] ?? "localhost";
                options.Port = int.TryParse(Configuration["MqttOptions:Port"], out var port) ? port : 1883;
                options.ClientId = Configuration["MqttOptions:ClientId"] ?? "WpfSmartHomeClient";
                options.Username = Configuration["MqttOptions:Username"];
                options.Password = Configuration["MqttOptions:Password"];
                options.UseTls = bool.TryParse(Configuration["MqttOptions:UseTls"], out var tls) && tls;
            });

            services.AddDbContext<AppDbContext>();

            // Services
            services.AddSingleton<IMqttService, MqttClientService>();

            // ViewModels
            services.AddSingleton<MainViewModel>();
            services.AddTransient<DashboardViewModel>();
            services.AddTransient<UsersViewModel>();
            services.AddTransient<RFIDCardsViewModel>();
            services.AddTransient<PinCodesViewModel>();
            services.AddTransient<AccessLogsViewModel>();
            services.AddTransient<DeviceControlViewModel>();
            services.AddTransient<AlertsViewModel>();

            // Views
            services.AddTransient<MainWindow>();
        }

        protected override async void OnExit(ExitEventArgs e)
        {
            if (ServiceProvider != null)
            {
                var mqttService = ServiceProvider.GetService<IMqttService>();
                if (mqttService != null)
                {
                    await mqttService.DisconnectAsync();
                }
            }
            base.OnExit(e);
        }
    }
}
