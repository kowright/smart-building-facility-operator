namespace Assets
{
    using M2MqttUnity;
    using System.Text;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using uPLibrary.Networking.M2Mqtt.Messages;

    public class MQTTClientSubscriber : M2MqttUnityClient
    {
        [SerializeField] private EventHub eventHub;
        [SerializeField] private BuildingAssetTelemetry assetTelemetry;
        [SerializeField] private TextMeshProUGUI connectionText;

        [Header("MQTT Topics")]
        public static string telemetryTopic = "building/telemetry";


        private float reconnectCooldownSeconds = 3.0f;
        private float _nextReconnectTime;
        private bool _pendingReconnect;

        [SerializeField] private Slider testPipingSlider;
        [SerializeField] private Slider testConveyorSlider;
        [SerializeField] private Slider testRoomSlider;

        protected override void OnDisconnected()
        {
            base.OnDisconnected();
            connectionText.text = "Disconnected";
        }

        protected override void OnConnected()
        {
            base.OnConnected();
            connectionText.text = "Connected";
        }

        protected override void OnConnectionLost()
        {
            base.OnConnectionLost();
            connectionText.text = "Connection Lost";

            ScheduleReconnect();
        }

        protected override void OnConnecting()
        {
            base.OnConnecting();
            connectionText.text = "Connecting...";
    
        }
        protected override void OnConnectionFailed(string errorMessage)
        {
            base.OnConnectionFailed(errorMessage);
            connectionText.text = "Connection Failed. Retry Connection.";
            ScheduleReconnect();
        }

        public void ReconnectClient()
        {
            base.Disconnect();
            base.Connect();
        }
        
        private void ScheduleReconnect()
        {
            _pendingReconnect = true;
            _nextReconnectTime = Time.unscaledTime + reconnectCooldownSeconds;
        }

        protected override void Update()
        {
            base.Update();

            if (!_pendingReconnect) return;

            if (client != null && client.IsConnected)
            {
                _pendingReconnect = false;
                return;
            }

            if (Time.unscaledTime >= _nextReconnectTime)
            {
                _pendingReconnect = false;
                connectionText.text = "Attempting to Reconnect...";
                ReconnectClient();
            }
        }

        protected override void SubscribeTopics()
        {
            base.SubscribeTopics();

            string[] topicsToSubscribe = new string[]
            {
                telemetryTopic
            };

            byte[] qosLevels = new byte[]
            {
                MqttMsgBase.QOS_LEVEL_AT_LEAST_ONCE
            };

            client.Subscribe(topicsToSubscribe, qosLevels);
        }

        protected override void DecodeMessage(string receivedTopic, byte[] message)
        {
            base.DecodeMessage(receivedTopic, message);

            string payload = Encoding.UTF8.GetString(message);

            if (eventHub == null || string.IsNullOrWhiteSpace(payload)) return;
            TelemetryReadingPayload reading = JsonUtility.FromJson<TelemetryReadingPayload>(payload);
            if (string.IsNullOrEmpty(reading.assetId)) return;
            eventHub.EnqueueTelemetryReading(reading);
        }

        #region DEBUG CODE
        public void TestPipingTelemetry()
        {
            if (assetTelemetry != null)
            {
          
                Debug.Log("testing telemetry" + testPipingSlider.value);
                assetTelemetry.RecordReading("piping_1", testPipingSlider.value, "Gallons Per Minute", "gpm");
            }
        }

        public void TestConveyorTelemetry()
        {
            if (assetTelemetry != null)
            {
                Debug.Log("testing telemetry " + testConveyorSlider.value);
                assetTelemetry.RecordReading("conveyor_1", testConveyorSlider.value, "Speed", "m/s");
            }
        }

        public void TestRoomTelemetry()
        {
            if (assetTelemetry != null)
            {
                Debug.Log("testing telemetry " + testRoomSlider.value);
                assetTelemetry.RecordReading("room_1", testRoomSlider.value, "Temperature", "F");
            }
        }

        #endregion
    }
}
