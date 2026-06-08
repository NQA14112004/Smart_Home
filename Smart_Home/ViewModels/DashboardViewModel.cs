using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;
using Smart_Home.Data;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Smart_Home.ViewModels
{
    public partial class DashboardViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _doorStatus = "Unknown";
        
        [ObservableProperty]
        private string _lockStatus = "Unknown";

        [ObservableProperty]
        private bool _doorNodeOnline = false;
        
        [ObservableProperty]
        private bool _homeNodeOnline = false;

        [ObservableProperty]
        private double? _temperature = 0;
        
        [ObservableProperty]
        private double? _humidity = 0;
        
        [ObservableProperty]
        private int? _gasValue = 0;
        
        [ObservableProperty]
        private int? _lightValue = 0;

        [ObservableProperty]
        private bool _livingRoomLightOn = false;
        
        [ObservableProperty]
        private bool _bedroom1LightOn = false;
        
        [ObservableProperty]
        private bool _bedroom2LightOn = false;
        
        [ObservableProperty]
        private bool _fanOn = false;
        
        [ObservableProperty]
        private bool _outdoorLedOn = false;

        [ObservableProperty]
        private string _latestAlertMessage = "Đang tải...";
        
        [ObservableProperty]
        private string _latestAlertLevel = "Info";

        public ISeries[] TemperatureSeries { get; set; } = new ISeries[]
        {
            new LineSeries<double>
            {
                Values = new double[] { 0 },
                Fill = null,
                GeometrySize = 0,
                Stroke = new SolidColorPaint(SKColors.DodgerBlue) { StrokeThickness = 3 }
            }
        };

        public ISeries[] HumiditySeries { get; set; } = new ISeries[]
        {
            new LineSeries<double>
            {
                Values = new double[] { 0 },
                Fill = null,
                GeometrySize = 0,
                Stroke = new SolidColorPaint(SKColors.MediumSpringGreen) { StrokeThickness = 3 }
            }
        };

        [ObservableProperty]
        private bool _isMqttConnected = false;

        private readonly Service.IMqttService _mqttService;

        public DashboardViewModel(Service.IMqttService mqttService)
        {
            _mqttService = mqttService;
            
            _mqttService.ConnectionStatusChanged += OnMqttConnectionStatusChanged;
            _mqttService.MessageReceived += OnMqttMessageReceived;
            
            IsMqttConnected = _mqttService.IsConnected;

            _ = LoadDataAsync();
        }

        private void OnMqttConnectionStatusChanged(bool isConnected)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                IsMqttConnected = isConnected;
                if (isConnected)
                {
                    _ = _mqttService.SubscribeAsync("smarthome/sensor/#");
                    _ = _mqttService.SubscribeAsync("smarthome/status/#");
                }
            });
        }

        private void OnMqttMessageReceived(string topic, string payload)
        {
            App.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    // Giả lập xử lý payload JSON từ MQTT
                    if (topic == "smarthome/sensor/home")
                    {
                        var data = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, double>>(payload);
                        if (data != null)
                        {
                            if (data.TryGetValue("temperature", out var temp)) Temperature = temp;
                            if (data.TryGetValue("humidity", out var hum)) Humidity = hum;
                            if (data.TryGetValue("gas", out var gas)) GasValue = (int)gas;
                            if (data.TryGetValue("light", out var light)) LightValue = (int)light;
                        }
                    }
                    else if (topic == "smarthome/status/door")
                    {
                        var data = System.Text.Json.JsonSerializer.Deserialize<System.Collections.Generic.Dictionary<string, string>>(payload);
                        if (data != null)
                        {
                            if (data.TryGetValue("door", out var door)) DoorStatus = door;
                            if (data.TryGetValue("lock", out var lockStatus)) LockStatus = lockStatus;
                        }
                    }
                }
                catch (Exception ex)
                {
                    LatestAlertMessage = "Lỗi xử lý MQTT: " + ex.Message;
                    LatestAlertLevel = "Warning";
                }
            });
        }

        private async Task LoadDataAsync()
        {
            try
            {
                using var context = new AppDbContext();
                
                // 1. Load Nodes status
                var nodes = await context.EspNodes.ToListAsync();
                var doorNode = nodes.FirstOrDefault(n => n.NodeCode == "esp32-door");
                var homeNode = nodes.FirstOrDefault(n => n.NodeCode == "esp32-home");
                
                DoorNodeOnline = doorNode?.Status == "online";
                HomeNodeOnline = homeNode?.Status == "online";

                // 2. Load latest SensorReading for Home Node
                var latestReading = await context.SensorReadings
                    .Where(sr => sr.Node.NodeCode == "esp32-home")
                    .OrderByDescending(sr => sr.CreatedAt)
                    .FirstOrDefaultAsync();

                if (latestReading != null)
                {
                    Temperature = latestReading.Temperature;
                    Humidity = latestReading.Humidity;
                    GasValue = latestReading.GasValue;
                    LightValue = latestReading.LightValue;
                }

                // 3. Load latest Door/Lock status from Door Node
                var latestDoorReading = await context.SensorReadings
                    .Where(sr => sr.Node.NodeCode == "esp32-door")
                    .OrderByDescending(sr => sr.CreatedAt)
                    .FirstOrDefaultAsync();

                if (latestDoorReading != null)
                {
                    DoorStatus = latestDoorReading.DoorStatus ?? "Unknown";
                    LockStatus = latestDoorReading.LockStatus ?? "Unknown";
                }

                // 4. Load Devices status (Lights, Fan, etc.)
                var devices = await context.Devices.ToListAsync();
                LivingRoomLightOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.living_room")?.Status == "on";
                Bedroom1LightOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.bedroom_1")?.Status == "on";
                Bedroom2LightOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.bedroom_2")?.Status == "on";
                FanOn = devices.FirstOrDefault(d => d.DeviceCode == "home.fan.living_room")?.Status == "on";
                OutdoorLedOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.outdoor_led")?.Status == "on";

                // 5. Load latest Alert
                var latestAlert = await context.Alerts
                    .OrderByDescending(a => a.CreatedAt)
                    .FirstOrDefaultAsync();
                
                if (latestAlert != null)
                {
                    LatestAlertMessage = latestAlert.Message;
                    LatestAlertLevel = latestAlert.Level;
                }
                else
                {
                    LatestAlertMessage = "Không có cảnh báo nào.";
                    LatestAlertLevel = "Info";
                }
            }
            catch (Exception ex)
            {
                LatestAlertMessage = "Lỗi kết nối CSDL: " + ex.Message;
                LatestAlertLevel = "Critical";
            }
        }
    }
}
