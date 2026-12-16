//-----------------------------------------------//
// Code from : https://github.com/adammyhre/3D-Platformer/blob/master/Assets/_Project/Scripts/Utils/Timer.cs
//-----------------------------------------------//

using System;

namespace LuckiusDev.Utils
{
    public abstract class Timer
    {
        protected float initialTime;
        public float Time { get; protected set; }
        public bool IsRunning { get; protected set; }

        public float Progress => Time / initialTime;

        public event Action Started = delegate { };
        public event Action Stopped = delegate { };

        protected Timer(float value)
        {
            initialTime = value;
            IsRunning = false;
        }

        public void Start(float overrideTime = -1F)
        {
            Time = overrideTime > 0F ? overrideTime : initialTime;
            if (!IsRunning)
            {
                IsRunning = true;
                Started.Invoke();
            }
        }

        public void Stop()
        {
            if (IsRunning)
            {
                IsRunning = false;
                Stopped.Invoke();
            }
        }

        public void Resume() => IsRunning = true;
        public void Pause() => IsRunning = false;

        public abstract void Tick(float deltaTime);
    }

    public class CountdownTimer : Timer
    {
        public event Action Completed = delegate { };

        public CountdownTimer(float value) : base(value) { }

        public override void Tick(float deltaTime)
        {
            if (IsRunning && Time > 0)
            {
                Time -= deltaTime;
            }

            if (IsRunning && Time <= 0)
            {
                IsRunning = false;
                Completed?.Invoke();
            }
        }

        public bool IsFinished => Time <= 0;
    }

    public class StopwatchTimer : Timer
    {
        public StopwatchTimer() : base(0) { }

        public override void Tick(float deltaTime)
        {
            if (IsRunning)
            {
                Time += deltaTime;
            }
        }

        public float GetTime() => Time;
    }
}