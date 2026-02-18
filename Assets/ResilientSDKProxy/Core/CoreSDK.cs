using System;
using ResilientSDKProxy.Modules;
using ResilientSDKProxy.ScriptableObjects;
using UnityEngine;

namespace ResilientSDKProxy.Core
{
    public class CoreSDK: MonoBehaviour
    {
        [SerializeField] private SDKConfigSO sdkConfigSo;
        
        private static CoreSDK _instance;
        private ResilientAnalytics _analytics;

        public static CircuitBreakerState CircuitBreakState
        {
            get  => _instance.sdkConfigSo.CircuitBreakerState;
            set => _instance.sdkConfigSo.CircuitBreakerState = value;
        }

        private void OnDestroy()
        {
            DeInitializeComponents();
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                
                InitializeComponents();
                DontDestroyOnLoad(gameObject);
            } 
            
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void InitializeComponents()
        {
            if (sdkConfigSo == null)
            {
                throw new NullReferenceException("[CoreSDK] Missing sdkConfig, assign it with the appropriate SDKConfig and try again.");
            }

            if (sdkConfigSo.AnalyticsOptIn)
            {
                _analytics = new ResilientAnalytics(
                    sdkConfigSo.FailThreshold, 
                    sdkConfigSo.CooldownSeconds,
                    sdkConfigSo.TimeoutMilliseconds,
                    sdkConfigSo.EnableLogs
                );
            }
        }

        private void DeInitializeComponents()
        {
            _analytics?.Dispose();
        }

        public static ResilientAnalytics Analytics
        {
            get
            {
                if (_instance == null)
                {
                    throw new MissingReferenceException("[CoreSDK] SDK not found in scene, please make sure SDKPrefab is present on the scene.");
                    
                }
                
                if (_instance._analytics == null)
                {
                    throw new InvalidOperationException("[CoreSDK] Analytics disabled, please check if opted-in.");
                }
                
                return _instance._analytics;
            }
        }

        public static void IncreaseSavedHitchTime()
        {
            _instance.sdkConfigSo.SavedHitchTime += _instance.sdkConfigSo.HangMilliseconds;
        }
    }
}