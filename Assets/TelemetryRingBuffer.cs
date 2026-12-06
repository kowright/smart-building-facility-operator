using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Assets
{
    public class TelemetryRingBuffer
    {
        private readonly TelemetryHistorySample[] _buffer;
        private int _writeIndex;
        private int _count;

        public int Capacity => _buffer.Length;
        public int Count => _count;

        public TelemetryRingBuffer(int capacity = 128)
        {
            _buffer = new TelemetryHistorySample[Mathf.Max(4, capacity)];
        }

        public void Push(TelemetryHistorySample sample)
        {
            _buffer[_writeIndex] = sample;
            _writeIndex = (_writeIndex + 1) % _buffer.Length;
            if (_count < _buffer.Length)
            {
                _count++;
            }
        }

        /// <summary>
        /// Copies samples in chronological order (oldest at index 0 to newest at Count - 1).
        /// </summary>
        public int CopyChronological(TelemetryHistorySample[] destination)
        {
            int toCopy = Mathf.Min(_count, destination.Length);
            int oldestIndex = (_writeIndex - _count + _buffer.Length) % _buffer.Length;

            for (int i = 0; i < toCopy; i++)
            {
                int idx = (oldestIndex + i) % _buffer.Length;
                destination[i] = _buffer[idx];
            }

            return toCopy;
        }
    }
}
