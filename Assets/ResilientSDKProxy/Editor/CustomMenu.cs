
#if UNITY_EDITOR
using ResilientSDKProxy.ScriptableObjects;
using UnityEngine;
using UnityEditor;

namespace ResilientSDKProxy.Editor
{
    public class CustomEditorMenu
    {
        private static readonly string SDKConfigPath = AssetDatabase.GenerateUniqueAssetPath("Assets/ResilientSDKProxy/ScriptableObjects/SDKConfigAsset.asset");
        
        [MenuItem("SDK Proxy/Create SDKConfigAsset SO")]
        public static void CreateEnemyDataAsset()
        {
            SDKConfigSO asset = ScriptableObject.CreateInstance<SDKConfigSO>();
            asset.name = "SDKConfigAsset";

            AssetDatabase.CreateAsset(asset, SDKConfigPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.FocusProjectWindow();
            Selection.activeObject = asset;
        }
        
        [MenuItem("SDK Proxy/SDK Configuration")]
        public static void OpenSDKConfiguration()
        {
            Object config = AssetDatabase.LoadMainAssetAtPath(SDKConfigPath);

            if (config != null)
            {
                AssetDatabase.OpenAsset(config);
            }
            else
            {
                Debug.LogError($"[CustomMenu] SDKConfig asset not found at path: {SDKConfigPath}");
            }
        }
    }
}
#endif