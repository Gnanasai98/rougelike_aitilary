using UnityEngine;

namespace Towline.Debugging
{
    /// <summary>Averages frame rate over half a second and remembers the slowest frame in it.</summary>
    public sealed class PerformanceMonitorService
    {
        private const float WindowSeconds = 0.5f;

        private float _elapsed;
        private float _slowest;
        private int _frames;

        public float FramesPerSecond { get; private set; }
        public float SlowestFrameMilliseconds { get; private set; }

        public void Tick(float unscaledDeltaTime)
        {
            _elapsed += unscaledDeltaTime;
            _slowest = Mathf.Max(_slowest, unscaledDeltaTime);
            _frames++;
            if (_elapsed < WindowSeconds)
            {
                return;
            }

            FramesPerSecond = _frames / _elapsed;
            SlowestFrameMilliseconds = _slowest * 1000f;
            _elapsed = 0f;
            _slowest = 0f;
            _frames = 0;
        }
    }
}
