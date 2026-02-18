using ResilientSDKProxy.Modules;
using UnityEngine;

namespace ResilientSDKProxy.ScriptableObjects
{
    public class SDKConfigSO: ScriptableObject
    {
        [Header("SDK Modules")]
        [SerializeField] private bool enableAnalytics = false;
        [SerializeField] private bool enableLogs = false;
        
        [Header("Circuit Breaker")] 
        [Tooltip("Fixed fail rate of 20% for each 10 calls")]
        [Range(2, 2)]
        [SerializeField] private int failThreshold = 2;
        [Tooltip("API call cooldown seconds")]
        [SerializeField] private int cooldownSeconds = 10;
        [Tooltip("API timeout milliseconds")]
        [SerializeField] private int timeoutMilliseconds = 5;
        [Tooltip("Fixed thread hang in milliseconds")]
        [Range(500, 500)]
        [SerializeField] private long hangMilliseconds = 500;
        
        [Header("Measurements (Read Only)")]
        [SerializeField] private CircuitBreakerState circuitBreakerState;
        [SerializeField] private long savedHitchTime;
        
        public bool AnalyticsOptIn => enableAnalytics;
        public bool EnableLogs => enableLogs;
        public int FailThreshold  => failThreshold;
        public int CooldownSeconds  => cooldownSeconds;
        public int TimeoutMilliseconds  => timeoutMilliseconds;
        public long HangMilliseconds => hangMilliseconds;

        public long SavedHitchTime
        {
            get => savedHitchTime;
            set => savedHitchTime = value;
        }

        public CircuitBreakerState CircuitBreakerState
        {
            get => circuitBreakerState;
            set => circuitBreakerState = value;
        }
    }
}