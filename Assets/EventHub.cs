using System;
using System.Collections.Generic;
using UnityEngine;
using Assets;

//[Serializable]
//public struct EnvironmentPayload
//{
//    public string device;
//    public float temperature_f;
//    public float humidity;
//}

//[Serializable]
//public struct ButtonPayload
//{
//    public string device;
//    public string button; // left or right
//    public string action; // pressed or hold 
//}

//[Serializable]
//public struct ServoStatePayload
//{
//    public string device;
//    public float angle;
//    public string source;
//}

[Serializable]
public struct TelemetryReadingPayload
{
    public string assetId;
    public float value;
    public string metricName;
    public string unit;
}

public class EventHub : MonoBehaviour
{
    //public event Action<ButtonPayload> OnButtonPressed;
    //public event Action<float> OnServoStateReported;
    //public event Action<EnvironmentPayload, bool, bool, DateTime> OnEnvironmentDataReceived;
    //public Action<float> OnPublishServoCommand;

    //private readonly object _lock = new object();
    //private readonly Queue<ButtonPayload> _buttonQueue = new Queue<ButtonPayload>();
    //private readonly Queue<float> _servoStateQueue = new Queue<float>();

    //private bool _hasNewEnvReading;
    //private bool _hasReceivedAnyEnvReading;
    //private TelemetryReadingPayload _latestEnvReading;
    //private DateTime _lastEnvReadingTime;

    private readonly object _lock = new object();
    private readonly Queue<TelemetryReadingPayload> _telemetryQueue = new Queue<TelemetryReadingPayload>();
    private readonly List<TelemetryReadingPayload> _telemetryToDispatch = new List<TelemetryReadingPayload>();

    public event Action<TelemetryReadingPayload> OnTelemetryReceived;

    //public void Setup(Action<float> publishToServo)
    //{
    //    OnPublishServoCommand = publishToServo;
    //}

    public void EnqueueTelemetryReading(TelemetryReadingPayload payload)
    {
        Debug.Log("EventHub EnqueueTelemetryReading");
        if (string.IsNullOrEmpty(payload.assetId)) return;

        lock (_lock)
        {
            Debug.Log("EventHub Add to Telemetry Queue");
            _telemetryQueue.Enqueue(payload);
        }
    }

    //public void HandleIncomingMqttMessage(string topic, string payload)
    //{
    //    if (string.IsNullOrWhiteSpace(payload)) return;

    //    try
    //    { 
    //        if (topic == MQTTClientSubscriber.environmentTopic)
    //        {
    //            EnvironmentPayload env = JsonUtility.FromJson<EnvironmentPayload>(payload);
    //            lock (_lock)
    //            {
    //                _latestEnvReading = env;
    //                _hasNewEnvReading = true;
    //                _hasReceivedAnyEnvReading = true;
    //                _lastEnvReadingTime = DateTime.Now;

    //            }
    //        }
    //        else if (topic == MQTTClientSubscriber.buttonInputTopic)
    //        {
    //            ButtonPayload btn = JsonUtility.FromJson<ButtonPayload>(payload);

    //            lock (_lock)
    //            {
    //                _buttonQueue.Enqueue(btn);
    //            }
    //        }
    //        else if (topic == MQTTClientSubscriber.servoStateTopic)
    //        {
    //            ServoStatePayload state = JsonUtility.FromJson<ServoStatePayload>(payload);
    //            lock (_lock)
    //            {
    //                _servoStateQueue.Enqueue(state.angle);
    //            }
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        Debug.LogWarning($"Failed to parse MQTT message on '{topic}': {ex.Message}");

    //    }
    //}

    private void Update()
    {
        _telemetryToDispatch.Clear();
        lock (_lock)
        {
            while (_telemetryQueue.Count > 0)
            {
                _telemetryToDispatch.Add(_telemetryQueue.Dequeue());
            }
        }
        for (int i = 0; i < _telemetryToDispatch.Count; i++)
        {
            OnTelemetryReceived?.Invoke(_telemetryToDispatch[i]);
        }

    }
    //public void RequestServoMove(float targetAngle)
    //{
    //    OnPublishServoCommand?.Invoke(targetAngle);
    //}
}
