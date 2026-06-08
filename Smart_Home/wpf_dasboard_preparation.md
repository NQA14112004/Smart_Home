# Chuẩn bị phần mềm WPF cho Smart Home Security System

## 1. Mục tiêu phần mềm WPF

Ứng dụng WPF C# dùng để:

- Giám sát trạng thái cửa theo thời gian thực.
- Giám sát trạng thái khóa solenoid.
- Theo dõi nhiệt độ, độ ẩm, mức gas.
- Hiển thị trạng thái đèn phòng khách, đèn 2 phòng ngủ, quạt và LED ngoài cửa.
- Quản lý người dùng và thẻ RFID.
- Quản lý mã PIN mở cửa bằng keypad.
- Lưu lịch sử ra vào.
- Gửi lệnh điều khiển thiết bị.
- Hiển thị và xử lý cảnh báo.

---

## 2. Công nghệ đề xuất

- .NET WPF C#.
- SQL Server.
- Entity Framework Core.
- MQTTnet để kết nối MQTT Broker.
- MVVM Pattern.
- LiveCharts hoặc OxyPlot để hiển thị biểu đồ nhiệt độ/độ ẩm/gas.
- BCrypt.Net hoặc thư viện hash tương đương để hash PIN/password.

---

## 3. Cấu trúc project WPF đề xuất

```text
SmartHomeSecurity.WPF/
├── Models/
│   ├── User.cs
│   ├── Role.cs
│   ├── RFIDCard.cs
│   ├── PinCode.cs
│   ├── EspNode.cs
│   ├── Device.cs
│   ├── AccessLog.cs
│   ├── SensorReading.cs
│   ├── Alert.cs
│   └── DeviceCommand.cs
├── ViewModels/
│   ├── MainViewModel.cs
│   ├── DashboardViewModel.cs
│   ├── UsersViewModel.cs
│   ├── RFIDCardsViewModel.cs
│   ├── AccessLogsViewModel.cs
│   ├── DeviceControlViewModel.cs
│   └── AlertsViewModel.cs
├── Views/
│   ├── MainWindow.xaml
│   ├── DashboardView.xaml
│   ├── UsersView.xaml
│   ├── RFIDCardsView.xaml
│   ├── AccessLogsView.xaml
│   ├── DeviceControlView.xaml
│   └── AlertsView.xaml
├── Services/
│   ├── AppDbContext.cs
│   ├── MqttService.cs
│   ├── UserService.cs
│   ├── RFIDCardService.cs
│   ├── DeviceService.cs
│   ├── AccessLogService.cs
│   ├── AlertService.cs
│   └── SensorService.cs
├── DTOs/
│   ├── DoorStatusDto.cs
│   ├── HomeSensorStatusDto.cs
│   ├── DeviceCommandDto.cs
│   └── AlertDto.cs
└── Helpers/
    ├── RelayCommand.cs
    ├── PasswordHasher.cs
    └── JsonHelper.cs
```

---

## 4. Dashboard

### 4.1. Dữ liệu cần hiển thị

| Khối | Dữ liệu |
|---|---|
| Cửa chính | DoorStatus: open/closed |
| Khóa cửa | LockStatus: locked/unlocked |
| ESP32 cửa | online/offline |
| ESP32 nhà | online/offline |
| Nhiệt độ | Temperature |
| Độ ẩm | Humidity |
| Gas | GasValue + mức cảnh báo |
| Đèn phòng khách | on/off |
| Đèn phòng ngủ 1 | on/off |
| Đèn phòng ngủ 2 | on/off |
| Quạt thông gió | on/off |
| LED ngoài cửa | on/off/auto |
| Cảnh báo mới nhất | GAS_HIGH, DOOR_OPEN_TOO_LONG, DEVICE_OFFLINE... |

### 4.2. Nguồn dữ liệu

Dashboard lấy dữ liệu từ:

- MQTT realtime.
- Database để load trạng thái gần nhất khi mở app.
- Bảng `Devices`.
- Bảng `EspNodes`.
- Bảng `SensorReadings`.
- Bảng `Alerts`.

### 4.3. ViewModel nên có

```csharp
public class DashboardViewModel
{
    public string DoorStatus { get; set; }
    public string LockStatus { get; set; }

    public bool DoorNodeOnline { get; set; }
    public bool HomeNodeOnline { get; set; }

    public double? Temperature { get; set; }
    public double? Humidity { get; set; }
    public int? GasValue { get; set; }
    public int? LightValue { get; set; }

    public bool LivingRoomLightOn { get; set; }
    public bool Bedroom1LightOn { get; set; }
    public bool Bedroom2LightOn { get; set; }
    public bool FanOn { get; set; }
    public bool OutdoorLedOn { get; set; }

    public string LatestAlertMessage { get; set; }
    public string LatestAlertLevel { get; set; }
}
```

---

## 5. Quản lý thẻ RFID

### 5.1. Chức năng

- Thêm thẻ RFID.
- Xóa thẻ.
- Gán thẻ cho người dùng.
- Khóa/mở khóa thẻ.
- Tìm kiếm thẻ theo UID/người dùng.
- Xem lịch sử sử dụng thẻ.

### 5.2. Bảng liên quan

- `Users`
- `RFIDCards`
- `AccessLogs`

### 5.3. Form thêm thẻ

Các trường:

```text
Người dùng
UID thẻ
Tên thẻ/ghi chú
Trạng thái: active/locked
```

### 5.4. Quy tắc xử lý

- UID không được trùng.
- Không xóa cứng thẻ nếu đã có log; nên dùng `IsActive = 0`.
- Khi ESP32 quẹt thẻ mới, WPF có thể nhận UID từ MQTT và hiển thị để admin gán cho user.

---

## 6. Quản lý mã PIN

Vì hệ thống có keypad 4x4, nên WPF cần thêm màn hình quản lý PIN.

### 6.1. Chức năng

- Tạo mã PIN cho người dùng.
- Đổi mã PIN.
- Khóa/mở khóa mã PIN.
- Reset số lần nhập sai.
- Xem lịch sử mở cửa bằng PIN.

### 6.2. Bảng liên quan

- `Users`
- `PinCodes`
- `AccessLogs`

### 6.3. Lưu ý bảo mật

Không lưu PIN dạng plain text. Nên lưu `PinHash`.

---

## 7. Lịch sử ra vào

### 7.1. Dữ liệu hiển thị

| Cột | Ý nghĩa |
|---|---|
| Thời gian | CreatedAt |
| Người dùng | Users.FullName |
| Phương thức | RFID, PIN, WPF_REMOTE, MANUAL_BUTTON |
| UID thẻ | CardUid |
| Kết quả | success/failed/denied |
| Trạng thái cửa | open/closed |
| Trạng thái khóa | locked/unlocked |
| Ghi chú | Message |

### 7.2. Bộ lọc nên có

- Theo ngày.
- Theo người dùng.
- Theo kết quả.
- Theo phương thức mở cửa.
- Theo UID thẻ.

---

## 8. Điều khiển thiết bị

### 8.1. Thiết bị điều khiển từ WPF

| Thiết bị | Lệnh |
|---|---|
| Khóa cửa | unlock, lock |
| Đèn phòng khách | turn_on, turn_off |
| Đèn phòng ngủ 1 | turn_on, turn_off |
| Đèn phòng ngủ 2 | turn_on, turn_off |
| Quạt thông gió | turn_on, turn_off |
| LED ngoài cửa | turn_on, turn_off, auto |
| Còi cảnh báo | alarm_off |

### 8.2. MQTT topic gửi lệnh

```text
home/door/control
home/light/control
home/fan/control
home/alarm/control
```

### 8.3. Ví dụ payload mở cửa

```json
{
  "command": "unlock",
  "duration": 5,
  "source": "wpf",
  "requestedBy": "admin"
}
```

### 8.4. Ví dụ payload bật đèn

```json
{
  "device": "home.light.living_room",
  "command": "turn_on",
  "source": "wpf"
}
```

### 8.5. Quy trình command

```text
WPF tạo command trong database
→ WPF publish MQTT
→ ESP32 nhận lệnh và thực thi
→ ESP32 publish trạng thái mới
→ WPF cập nhật DeviceCommands = acknowledged
→ WPF cập nhật Devices.Status
```

---

## 9. Cảnh báo

### 9.1. Loại cảnh báo cần có

| AlertType | Ý nghĩa |
|---|---|
| GAS_HIGH | Gas cao |
| GAS_DANGER | Gas nguy hiểm |
| DOOR_OPEN_TOO_LONG | Cửa mở quá lâu |
| RFID_FAILED_MANY_TIMES | Sai thẻ nhiều lần |
| PIN_FAILED_MANY_TIMES | Sai mã PIN nhiều lần |
| DEVICE_OFFLINE | ESP32 mất kết nối |
| LOCK_ERROR | Khóa không phản hồi |
| SENSOR_ERROR | Cảm biến lỗi |

### 9.2. Chức năng

- Xem danh sách cảnh báo.
- Lọc cảnh báo chưa xử lý.
- Đánh dấu đã xử lý.
- Tắt còi cảnh báo từ WPF.
- Ghi nhận người xử lý cảnh báo.

---

## 10. MQTT topic đề xuất

### ESP32 số 1 - Cửa thông minh

Publish:

```text
home/door/status
home/door/log
home/door/alarm
home/door/rfid
home/door/keypad
```

Subscribe:

```text
home/door/control
```

Payload trạng thái:

```json
{
  "deviceId": "esp32-door",
  "doorStatus": "closed",
  "lockStatus": "locked",
  "lastAccessMethod": "rfid",
  "lastAccessResult": "success"
}
```

### ESP32 số 2 - Nhà thông minh

Publish:

```text
home/sensor/status
home/light/status
home/fan/status
home/alarm/gas
```

Subscribe:

```text
home/light/control
home/fan/control
home/alarm/control
```

Payload cảm biến:

```json
{
  "deviceId": "esp32-home",
  "temperature": 30.5,
  "humidity": 72,
  "gasValue": 380,
  "lightValue": 1250,
  "gasAlarm": false
}
```

---

## 11. Thứ tự triển khai WPF

### Giai đoạn 1: Database + EF Core

- [x] Tạo database `SmartHomeSecurityDb`.
- [x] Chạy file `smart_home_security_database.sql`.
- [x] Tạo project WPF.
- [x] Cài Entity Framework Core.
- [x] Tạo `AppDbContext`.
- [x] Mapping các bảng chính.

### Giai đoạn 2: Dashboard dùng dữ liệu mẫu

- [x] Load danh sách device từ bảng `Devices`.
- [x] Load sensor reading mới nhất từ `SensorReadings`.
- [x] Load alert mới nhất từ `Alerts`.
- [x] Hiển thị trạng thái trên Dashboard.

### Giai đoạn 3: Quản lý RFID/User/PIN

- [x] CRUD người dùng.
- [x] CRUD thẻ RFID.
- [x] CRUD PIN.
- [x] Khóa/mở khóa thẻ.
- [x] Gán thẻ cho người dùng.

### Giai đoạn 4: Lịch sử và cảnh báo

- [x] View hiển thị Access Logs (lọc theo ngày, người dùng).
- [x] View hiển thị Warnings/Alerts.
- [x] Đánh dấu alert đã xử lý.

### Giai đoạn 5: MQTT realtime

- [x] Cài MQTTnet.
- [x] Subscribe topic từ ESP32.
- [x] Parse JSON thành DTO.
- [x] Cập nhật Dashboard realtime.
- [x] Lưu log/cảm biến/cảnh báo vào database.

### Giai đoạn 6: Điều khiển thiết bị

- [x] Nút bật tắt đèn/quạt.
- [x] Khi người dùng click, ViewModel insert record vào `DeviceCommands`.
- [x] Dashboard/DeviceControl update trạng thái (UI cập nhật).
- Gửi command qua MQTT.
- Lưu command vào bảng `DeviceCommands`.

---

## 12. Checklist màn hình cần làm

### Dashboard

- [ ] Trạng thái cửa.
- [ ] Trạng thái khóa.
- [ ] ESP32 cửa online/offline.
- [ ] ESP32 nhà online/offline.
- [ ] Nhiệt độ.
- [ ] Độ ẩm.
- [ ] Mức gas.
- [ ] Đèn phòng khách.
- [ ] Đèn phòng ngủ 1.
- [ ] Đèn phòng ngủ 2.
- [ ] Quạt thông gió.
- [ ] LED ngoài cửa.
- [ ] Cảnh báo mới nhất.

### Quản lý thẻ RFID

- [ ] Thêm thẻ.
- [ ] Xóa/khóa thẻ.
- [ ] Gán thẻ cho người dùng.
- [ ] Mở khóa thẻ.
- [ ] Tìm kiếm UID.

### Lịch sử ra vào

- [ ] Hiển thị người dùng.
- [ ] Hiển thị UID thẻ.
- [ ] Hiển thị phương thức RFID/PIN/WPF.
- [ ] Hiển thị thời gian.
- [ ] Hiển thị kết quả.
- [ ] Lọc theo ngày/kết quả/người dùng.

### Điều khiển thiết bị

- [ ] Mở cửa.
- [ ] Khóa cửa.
- [ ] Bật/tắt đèn phòng khách.
- [ ] Bật/tắt đèn phòng ngủ 1.
- [ ] Bật/tắt đèn phòng ngủ 2.
- [ ] Bật/tắt quạt.
- [ ] Bật/tắt LED ngoài cửa.
- [ ] Tắt còi cảnh báo.

### Cảnh báo

- [ ] Gas cao.
- [ ] Cửa mở quá lâu.
- [ ] Sai thẻ nhiều lần.
- [ ] Sai PIN nhiều lần.
- [ ] Mất kết nối ESP32.
- [ ] Đánh dấu đã xử lý.
- [ ] Tắt còi từ xa.
