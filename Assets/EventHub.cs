using System;
using System.Collections.Generic;
using UnityEngine;
using Assets;

public class EventHub : MonoBehaviour
{
    private readonly object _lock = new object();
    private readonly Queue<TelemetryReadingPayload> _telemetryQueue = new Queue<TelemetryReadingPayload>();
    private readonly List<TelemetryReadingPayload> _telemetryToDispatch = new List<TelemetryReadingPayload>();
    public event Action<TelemetryReadingPayload> OnTelemetryReceived;

    public void EnqueueTelemetryReading(TelemetryReadingPayload payload)
    {
        if (string.IsNullOrEmpty(payload.assetId)) return;

        lock (_lock)
        {
            _telemetryQueue.Enqueue(payload);
        }
    }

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
}
