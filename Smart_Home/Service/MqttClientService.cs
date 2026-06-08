using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Extensions.ManagedClient;
using MQTTnet.Packets;
using Smart_Home.Models;

namespace Smart_Home.Service
{
    public class MqttClientService : IMqttService, IDisposable
    {
        private IManagedMqttClient? _managedMqttClient;
        private readonly MqttOptions _options;

        public event Action<string, string>? MessageReceived;
        public event Action<bool>? ConnectionStatusChanged;

        public bool IsConnected => _managedMqttClient?.IsConnected ?? false;

        public MqttClientService(IOptions<MqttOptions> options)
        {
            _options = options.Value;
            var factory = new MqttFactory();
            _managedMqttClient = factory.CreateManagedMqttClient();

            _managedMqttClient.ConnectedAsync += async e =>
            {
                ConnectionStatusChanged?.Invoke(true);
                await Task.CompletedTask;
            };

            _managedMqttClient.DisconnectedAsync += async e =>
            {
                ConnectionStatusChanged?.Invoke(false);
                await Task.CompletedTask;
            };

            _managedMqttClient.ApplicationMessageReceivedAsync += async e =>
            {
                var topic = e.ApplicationMessage.Topic;
                var payload = Encoding.UTF8.GetString(e.ApplicationMessage.PayloadSegment);
                MessageReceived?.Invoke(topic, payload);
                await Task.CompletedTask;
            };
        }

        public async Task ConnectAsync()
        {
            if (_managedMqttClient == null) return;

            var clientOptionsBuilder = new MqttClientOptionsBuilder()
                .WithClientId(_options.ClientId)
                .WithTcpServer(_options.Host, _options.Port);

            if (!string.IsNullOrEmpty(_options.Username))
            {
                clientOptionsBuilder.WithCredentials(_options.Username, _options.Password);
            }

            if (_options.UseTls)
            {
                clientOptionsBuilder.WithTlsOptions(o => o.UseTls());
            }

            var clientOptions = clientOptionsBuilder.Build();

            var managedOptions = new ManagedMqttClientOptionsBuilder()
                .WithAutoReconnectDelay(TimeSpan.FromSeconds(5))
                .WithClientOptions(clientOptions)
                .Build();

            await _managedMqttClient.StartAsync(managedOptions);
        }

        public async Task DisconnectAsync()
        {
            if (_managedMqttClient != null)
            {
                await _managedMqttClient.StopAsync();
            }
        }

        public async Task PublishAsync(string topic, string payload, bool retain = false)
        {
            if (_managedMqttClient == null || !IsConnected) return;

            var message = new MqttApplicationMessageBuilder()
                .WithTopic(topic)
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
                .WithRetainFlag(retain)
                .Build();

            await _managedMqttClient.EnqueueAsync(message);
        }

        public async Task SubscribeAsync(string topic)
        {
            if (_managedMqttClient == null) return;

            await _managedMqttClient.SubscribeAsync(topic);
        }

        public async Task UnsubscribeAsync(string topic)
        {
            if (_managedMqttClient == null) return;

            await _managedMqttClient.UnsubscribeAsync(topic);
        }

        public void Dispose()
        {
            _managedMqttClient?.Dispose();
            _managedMqttClient = null;
        }
    }
}
