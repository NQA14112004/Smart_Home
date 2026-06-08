using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Smart_Home.Data;
using Smart_Home.Models;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Smart_Home.ViewModels
{
    public partial class DeviceControlViewModel : ObservableObject
    {
        // Trạng thái các thiết bị (true = On, false = Off)
        [ObservableProperty]
        private bool _livingRoomLightOn;
        
        [ObservableProperty]
        private bool _bedroom1LightOn;
        
        [ObservableProperty]
        private bool _bedroom2LightOn;
        
        [ObservableProperty]
        private bool _fanOn;
        
        [ObservableProperty]
        private bool _outdoorLedOn;

        private readonly Service.IMqttService _mqttService;

        public DeviceControlViewModel(Service.IMqttService mqttService)
        {
            _mqttService = mqttService;
            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                using var context = new AppDbContext();
                var devices = await context.Devices.ToListAsync();
                
                LivingRoomLightOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.living_room")?.Status == "on";
                Bedroom1LightOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.bedroom_1")?.Status == "on";
                Bedroom2LightOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.bedroom_2")?.Status == "on";
                FanOn = devices.FirstOrDefault(d => d.DeviceCode == "home.fan.living_room")?.Status == "on";
                OutdoorLedOn = devices.FirstOrDefault(d => d.DeviceCode == "home.light.outdoor_led")?.Status == "on";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải trạng thái thiết bị: " + ex.Message);
            }
        }

        [RelayCommand]
        private async Task ToggleDeviceAsync(string deviceCode)
        {
            try
            {
                using var context = new AppDbContext();
                
                var device = await context.Devices.FirstOrDefaultAsync(d => d.DeviceCode == deviceCode);
                if (device == null)
                {
                    MessageBox.Show($"Không tìm thấy thiết bị: {deviceCode}");
                    return;
                }

                // Xác định trạng thái mới dựa trên biến UI hiện tại
                string commandValue = "off";
                switch (deviceCode)
                {
                    case "home.light.living_room": commandValue = LivingRoomLightOn ? "on" : "off"; break;
                    case "home.light.bedroom_1": commandValue = Bedroom1LightOn ? "on" : "off"; break;
                    case "home.light.bedroom_2": commandValue = Bedroom2LightOn ? "on" : "off"; break;
                    case "home.fan.living_room": commandValue = FanOn ? "on" : "off"; break;
                    case "home.light.outdoor_led": commandValue = OutdoorLedOn ? "on" : "off"; break;
                }

                // Cập nhật Database
                device.Status = commandValue;
                device.UpdatedAt = DateTime.UtcNow;

                var payload = $"{{\"status\": \"{commandValue}\"}}";

                // Lưu lệnh vào bảng DeviceCommands
                var newCmd = new DeviceCommand
                {
                    DeviceId = device.Id,
                    NodeId = device.NodeId,
                    Command = "set_status",
                    Payload = payload,
                    Status = "pending",
                    Source = "wpf",
                    RequestedAt = DateTime.UtcNow
                };

                context.DeviceCommands.Add(newCmd);
                await context.SaveChangesAsync();
                
                // Gửi lệnh xuống MQTT
                string topic = "smarthome/" + deviceCode.Replace('.', '/') + "/set";
                if (_mqttService.IsConnected)
                {
                    await _mqttService.PublishAsync(topic, payload);
                    newCmd.Status = "sent";
                    await context.SaveChangesAsync();
                }
                else
                {
                    MessageBox.Show("MQTT chưa kết nối. Lệnh đã được lưu vào hàng đợi.");
                }
                
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi gửi lệnh thiết bị: " + ex.Message);
            }
        }
    }
}
