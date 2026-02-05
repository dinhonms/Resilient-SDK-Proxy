using ResilientSDKProxy.Core;
using UnityEngine;

namespace ResilientSDKProxy.UI
{
    public class UIController: MonoBehaviour
    {
        private int _callAmount = 0;
        
        public void SendEventOnClick(string eventName)
        {
            _callAmount++;
            CoreSDK.Analytics.SendEvent($"Event_{_callAmount}");
        }
    }
}