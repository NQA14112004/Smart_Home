namespace Smart_Home.Models
{
    public class MqttOptions
    {
        public string Host { get; set; } = "localhost";
        public int Port { get; set; } = 1883;
        public string ClientId { get; set; } = "WpfSmartHomeClient";
        public string? Username { get; set; }
        public string? Password { get; set; }
        public bool UseTls { get; set; } = false;
    }
}
