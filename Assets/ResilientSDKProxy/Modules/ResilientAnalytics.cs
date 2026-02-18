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

    // Improve api send status
    public struct SendEventResult
    {
        public bool Success;
        public SendEventStatus Status;
    }

    public enum SendEventStatus
    {
        SENT,
        CIRCUIT_OPEN,
        ERROR
    }
    
    public class ResilientAnalytics: IDisposable
    {
        [Header("API")]
        private readonly SemaphoreSlim _sendLock;
        private readonly UnstableLegacyService _unstableLegacyService;

        [Header("Circuit Breaker")]
        private readonly int _failThreshold;
        private readonly int _cooldownSeconds;
        private readonly int _timeoutMilliseconds;
        private readonly bool _shouldLog;
        // Single lock pattern
        private readonly object _stateLock = new object();
        
        private int _countFailures;
        private float _remainingCooldownSeconds;
        private bool _isCoolingDown;

        private bool _isDisposed;
        
        private CircuitBreakerState CircuitBreakState
        {
            get => CoreSDK.CircuitBreakState;
            set => CoreSDK.CircuitBreakState = value;
        }

        private int TimeoutSeconds => _timeoutMilliseconds * 1000;

        public ResilientAnalytics(
            int failThreshold, 
            int cooldownSeconds,
            int timeoutMilliseconds,
            bool shouldLog) 
        {
            _sendLock = new SemaphoreSlim(1, 1);
            _unstableLegacyService = new UnstableLegacyService();
            
            _failThreshold = failThreshold;
            _cooldownSeconds = cooldownSeconds;
            _timeoutMilliseconds = timeoutMilliseconds;
            _shouldLog = shouldLog;
        }

        /// <summary>
        /// Sends an event to Analytics API
        /// </summary>
        /// <param name="eventName">the event name</param>
        public void SendEvent(string eventName)
        {
            _ = SafeSendAsync(eventName);
        }
        
        /// <summary>
        /// Pass through circuit break states to safely send the event or trigger cooldown flow.
        /// </summary>
        /// <param name="eventName">the event name</param>
        private async Task<SendEventResult> SafeSendAsync(string eventName)
        {
            CircuitBreakerState currentState;
            
            lock (_stateLock)
            {
                currentState = CircuitBreakState;
            }
            
            try
            {
                switch (currentState)
                {
                    case CircuitBreakerState.CLOSED:
                    {
                        bool wasSuccess = await SendEventAsync(eventName);
                        HandleResponse(wasSuccess: wasSuccess);

                        return new SendEventResult { Success = wasSuccess, Status = SendEventStatus.SENT };
                    }
                    
                    case CircuitBreakerState.OPEN:
                    {
                        StartCooldownIfNeeded();
                        
                        return new SendEventResult { Success = false, Status =  SendEventStatus.ERROR };
                    }
                    
                    case CircuitBreakerState.HALF_OPEN:
                    {
                        LogIfNeeded(LogType.Log, "[ResilientAnalytics] Though we're under unstable times, we're checking the API health.");
                        
                        bool wasSuccess = await SendEventAsync(eventName);
                        HandleHalfOpenResponse(wasSuccess: wasSuccess);
                        
                        return new SendEventResult { Success = wasSuccess, Status = wasSuccess ? SendEventStatus.SENT  : SendEventStatus.CIRCUIT_OPEN };
                    }
                    
                    default:
                    {
                        LogIfNeeded(LogType.Error, "[ResilientAnalytics] Unknown circuit breaker state.");
                        
                        return new SendEventResult { Success = false, Status = SendEventStatus.ERROR };
                    }
                }
            }
            
            catch (Exception exception)
            {
                LogIfNeeded(LogType.Error, "[ResilientAnalytics] Unknown state");
                HandleResponse(wasSuccess: false, exception: exception);
                
                return new SendEventResult { Success = false, Status = SendEventStatus.ERROR };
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
            lock (_stateLock)
            {
                if (wasSuccess == true)
                {
                    CoreSDK.IncreaseSavedHitchTime();
                }

                else
                {
                    if (exception != null)
                    {
                        LogIfNeeded(LogType.Error,
                            $"[ResilientAnalytics] Failed to send event with error: {exception}. Count failures: {_countFailures}");
                    }

                    if (CircuitBreakState == CircuitBreakerState.HALF_OPEN)
                    {
                        CircuitBreakState = CircuitBreakerState.OPEN;

                        LogIfNeeded(LogType.Log,
                            $"[ResilientAnalytics] Health-open check failed. Count failures: {_countFailures}. New circuit break state: {CircuitBreakState}");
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
        }

        /// <summary>
        /// Starts API cooldown if not in progress, otherwise logs remaining cooldown time.
        /// </summary>
        private void StartCooldownIfNeeded()
        {
            // Fix cooldown race condition (two thread reading and writing)
            lock (_stateLock)
            {
                // Two concurrent cooldown tasks were causing time counts not synchronized, so State becomes inconsistent
                if (_isCoolingDown)
                {
                    LogIfNeeded(LogType.Log,
                        $"[ResilientAnalytics] Cooldown in progress, please wait: {_remainingCooldownSeconds} seconds...");

                    return;
                }
            } // lock release

            LogIfNeeded(LogType.Log,
                $"[ResilientAnalytics] Starting API cooldown, please wait: {_cooldownSeconds} seconds...");

            _ = StartCooldownAsync();
        }

        /// <summary>
        /// Starts countdown seconds async task.
        /// </summary>
        private async Task StartCooldownAsync()
        {
            lock (_stateLock)
            {
                _remainingCooldownSeconds = _cooldownSeconds;
                _isCoolingDown = true;
            }

            while (true)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));

                lock (_stateLock)
                {
                    _remainingCooldownSeconds -= 1.0f;
                    
                    if(_remainingCooldownSeconds <= 0)
                    {
                        _remainingCooldownSeconds = 0;
                        _isCoolingDown = false;
                        CircuitBreakState = CircuitBreakerState.HALF_OPEN;
                        
                        LogIfNeeded(LogType.Log, $"[ResilientAnalytics] Cooldown ended after: {_cooldownSeconds} seconds, circuit breaker state: {CircuitBreakState}");
                        
                        return;
                    }
                    
                    LogIfNeeded(LogType.Log,
                        $"[ResilientAnalytics] Remaining cooldown: {_remainingCooldownSeconds} seconds");
                }
            }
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
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(ResilientAnalytics));
            }
            
            bool acquired = await _sendLock.WaitAsync(TimeoutSeconds);

            if (acquired == false)
            {
                LogIfNeeded(LogType.Error, $"[ResilientAnalytics] SendEventAsync timeout ({TimeoutSeconds}s) acquiring lock.");
                
                return false;
            }

            try
            {
                return _unstableLegacyService.SendEvent(eventName);
            }
            finally
            {
                _sendLock.Release();
            }
        }

        public void Dispose()
        {
            if (_isDisposed == true)
            {
                return;
            }
            
            _sendLock?.Dispose();
            _isDisposed = true;
        }
    }
}