using System;
using System.Threading;
using System.Threading.Tasks;
using Interview.Mocks;
using ResilientSDKProxy.Core;
using UnityEngine;

namespace ResilientSDKProxy.Modules
{
    public enum CircuitBreakerState
    {
        CLOSED,
        OPEN,
        HALF_OPEN
    }
    
    public class ResilientAnalytics
    {
        [Header("API")]
        private readonly SemaphoreSlim _sendLock;
        private readonly UnstableLegacyService _unstableLegacyService;

        [Header("Circuit Breaker")]
        private readonly int _failThreshold;
        private readonly int _cooldownSeconds;
        private readonly bool _shouldLog;
        
        private int _countFailures;
        private float _remainingCooldownSeconds;
        private bool _isCoolingDown;
        
        private CircuitBreakerState CircuitBreakState
        {
            get => CoreSDK.CircuitBreakState;
            set => CoreSDK.CircuitBreakState = value;
        }

        public ResilientAnalytics(
            int failThreshold, 
            int cooldownSeconds,
            bool shouldLog) 
        {
            _sendLock = new SemaphoreSlim(1, 1);
            _unstableLegacyService = new UnstableLegacyService();
            
            _failThreshold = failThreshold;
            _cooldownSeconds = cooldownSeconds;
            _shouldLog = shouldLog;
        }

        /// <summary>
        /// Sends an event to Analytics API
        /// </summary>
        /// <param name="eventName">the event name</param>
        public void SendEvent(string eventName)
        {
            SafeSend(eventName);
        }
        
        /// <summary>
        /// Pass through circuit break states to safely send the event or trigger cooldown flow.
        /// </summary>
        /// <param name="eventName">the event name</param>
        private async void SafeSend(string eventName)
        {
            try
            {
                switch (CircuitBreakState)
                {
                    case CircuitBreakerState.CLOSED:
                    {
                        bool wasSuccess = await SendEventAsync(eventName);
                        HandleResponse(wasSuccess: wasSuccess);
                        break;
                    }
                    
                    case CircuitBreakerState.OPEN:
                    {
                        StartCooldownIfNeeded();
                        break;
                    }
                    
                    case CircuitBreakerState.HALF_OPEN:
                    {
                        LogIfNeeded(LogType.Log, "[ResilientAnalytics] Though we're under unstable times, we're checking the API health.");
                        
                        bool wasSuccess = await SendEventAsync(eventName);
                        HandleHalfOpenResponse(wasSuccess: wasSuccess);
                        break;
                    }
                    
                    default:
                    {
                        LogIfNeeded(LogType.Error, "[ResilientAnalytics] Unknown circuit breaker state.");
                        break;
                    }
                }
            }
            
            catch (Exception exception)
            {
                HandleResponse(wasSuccess: false, exception: exception);
            }
        }

        private void HandleHalfOpenResponse(bool wasSuccess)
        {
            CircuitBreakState = wasSuccess == true ? CircuitBreakerState.CLOSED : CircuitBreakerState.OPEN;

            _countFailures = 0;
            
            LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Half-open response was success: {wasSuccess}, new circuit break state: {CircuitBreakState}");
        }

        private void HandleResponse(bool wasSuccess = false, Exception exception = null)
        {
            if (wasSuccess == true)
            {
                CoreSDK.IncreaseSavedHitchTime();
            }

            else
            {
                if(exception != null)
                {
                    LogIfNeeded(LogType.Error, $"[ResilientAnalytics] Failed to send event with error: {exception}. Count failures: {_countFailures}");
                }

                if (CircuitBreakState == CircuitBreakerState.HALF_OPEN)
                {
                    CircuitBreakState = CircuitBreakerState.OPEN;
                    
                    LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Health-open check failed. Count failures: {_countFailures}. New circuit break state: {CircuitBreakState}");
                }

                else
                {
                    _countFailures++;

                    if (_countFailures >= _failThreshold)
                    {
                        CircuitBreakState = CircuitBreakerState.OPEN;
                        _countFailures = 0;

                        LogIfNeeded(LogType.Warning,
                            $"[ResilientAnalytics] Achieved fail threshold, new circuit break state: {CircuitBreakState}");
                    }
                }
            }
        }

        /// <summary>
        /// Starts API cooldown if not in progress, otherwise logs remaining cooldown time.
        /// </summary>
        private void StartCooldownIfNeeded()
        {
            if (_isCoolingDown)
            {
                LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Cooldown in progress, please wait: {_remainingCooldownSeconds} seconds...");
            }
            
            else
            {
                LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Starting API cooldown, please wait: {_cooldownSeconds} seconds...");

                _ = StartCooldownAsync();
            }
        }

        /// <summary>
        /// Starts countdown seconds async task.
        /// </summary>
        private async Task StartCooldownAsync()
        {
            _remainingCooldownSeconds = _cooldownSeconds;
            _isCoolingDown = true;

            while (_remainingCooldownSeconds > 0)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));

                _remainingCooldownSeconds -= TimeSpan.FromSeconds(1).Seconds;
                LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Remaining cooldown: {_remainingCooldownSeconds} seconds");
            }

            _isCoolingDown = false;
            _countFailures = 0;
            _remainingCooldownSeconds = 0;
            CircuitBreakState = CircuitBreakerState.HALF_OPEN;
            
            LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Cooldown ended after: {_cooldownSeconds} seconds, circuit breaker state: {CircuitBreakState}");
        }

        /// <summary>
        /// Show logs if enabled.
        /// </summary>
        /// <param name="logType"> the log type</param>
        /// <param name="message">the log message</param>
        private void LogIfNeeded(LogType logType, string message)
        {
            if(_shouldLog)
            {
                switch (logType)
                {
                    case LogType.Error:
                        Debug.LogError(message);
                        break;
                    case LogType.Log:
                        Debug.Log(message);
                        break;
                    case LogType.Warning:
                        Debug.LogWarning(message);
                        break;
                }
            }
        }

        /// <summary>
        /// Send event async (thread-safe).
        /// </summary>
        /// <param name="eventName">the event name</param>
        /// <returns></returns>
        private async Task<bool> SendEventAsync(string eventName)
        {
            await _sendLock.WaitAsync();

            try
            {
                return _unstableLegacyService.SendEvent(eventName);
            }
            finally
            {
                _sendLock.Release();
            }
        }
    }
}