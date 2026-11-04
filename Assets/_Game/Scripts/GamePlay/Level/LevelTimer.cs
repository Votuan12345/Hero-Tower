using System;
using HeroTower.Core;
using HeroTower.Events;
using UnityEngine;

namespace HeroTower.Level
{
    public enum LevelTimerState
    {
        Stopped,
        Running,
        Paused,
        Expired
    }

    public sealed class LevelTimer
    {
        private int _lastDisplaySeconds = -1;

        public float Remaining { get; private set; }
        public LevelTimerState State { get; private set; } = LevelTimerState.Stopped;
        public bool IsRunning => State is LevelTimerState.Running or LevelTimerState.Paused;

        public event Action Expired;

        public void Start(float seconds)
        {
            if (seconds <= 0f)
            {
                Stop();
                return;
            }

            Remaining = seconds;
            SetState(LevelTimerState.Running);
        }

        public void Stop()
        {
            Remaining = 0f;
            SetState(LevelTimerState.Stopped);
        }

        public void Pause()
        {
            if (State == LevelTimerState.Running)
                SetState(LevelTimerState.Paused);
        }

        public void Resume()
        {
            if (State == LevelTimerState.Paused)
                SetState(LevelTimerState.Running);
        }

        public void EnsureAtLeast(float minSeconds)
        {
            if (!IsRunning || Remaining < minSeconds)
                Start(minSeconds);
            else
                Resume();
        }

        public void Tick(float deltaTime)
        {
            if (State != LevelTimerState.Running || deltaTime <= 0f)
                return;

            Remaining = Mathf.Max(0f, Remaining - deltaTime);

            if (Remaining > 0f)
            {
                RaiseIfDisplayChanged();
                return;
            }

            SetState(LevelTimerState.Expired);
            Expired?.Invoke();
        }

        private void SetState(LevelTimerState state)
        {
            State = state;
            Raise();
        }

        private void RaiseIfDisplayChanged()
        {
            if (Mathf.CeilToInt(Remaining) != _lastDisplaySeconds)
                Raise();
        }

        private void Raise()
        {
            _lastDisplaySeconds = Mathf.CeilToInt(Remaining);
            EventBus<LevelTimerChangedEvent>.Raise(new LevelTimerChangedEvent
            {
                Remaining = Remaining,
                State = State
            });
        }
    }
}
