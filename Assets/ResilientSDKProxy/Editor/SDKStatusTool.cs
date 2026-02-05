
using ResilientSDKProxy.ScriptableObjects;

#if UNITY_EDITOR
namespace ResilientSDKProxy.Editor
{
    using UnityEditor;
    using UnityEngine;

    public class SDKConfigTool : EditorWindow
    {
        private SDKConfigSO _sdkConfigAsset;

        private SerializedObject _serializedAsset;
        private SerializedProperty _circuitBreakerState;
        private SerializedProperty _savedHitchTime;

        [MenuItem("SDK Proxy/Status")]
        public static void Open()
        {
            var foo = GetWindow<SDKConfigTool>("SDKConfig Status");
            foo.minSize = new Vector2(420, 140);
            foo.Show();
        }

        private void OnEnable()
        {
            LoadAssetFromFolder();
        }

        private void OnGUI()
        {
            const string sdkConfigPath = "Assets/ResilientSDKProxy/ScriptableObjects";
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Auto-loaded ScriptableObject from folder", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Folder:", sdkConfigPath);

            EditorGUILayout.Space(8);

            if (_sdkConfigAsset == null)
            {
                EditorGUILayout.HelpBox(
                    $"[SDKConfigTool] Missing asset at path: '{sdkConfigPath}", 
                    MessageType.Warning
                );

                if (GUILayout.Button("Reload"))
                {
                    LoadAssetFromFolder();
                }
            }

            else
            {

                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.ObjectField("Asset", _sdkConfigAsset, typeof(SDKConfigSO), false);

                EditorGUILayout.Space(6);

                _serializedAsset.Update();
                EditorGUILayout.PropertyField(_circuitBreakerState, new GUIContent("Circuit Break State"));
                EditorGUILayout.PropertyField(_savedHitchTime, new GUIContent("Saved Hitch Time"));
                _serializedAsset.ApplyModifiedProperties();

                EditorGUILayout.Space(10);
                EditorGUILayout.BeginHorizontal();
            
                if (GUILayout.Button("Reload"))
                {
                    LoadAssetFromFolder();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        private void LoadAssetFromFolder()
        {
            const string sdkConfigPath = "Assets/ResilientSDKProxy/ScriptableObjects";

            if (AssetDatabase.IsValidFolder(sdkConfigPath) == true)
            {
                var guids = AssetDatabase.FindAssets($"t:{typeof(SDKConfigSO)}", new[] { sdkConfigPath });

                if (guids.Length == 0)
                {
                    Debug.LogWarning($"[SDKStatusTool] Missing SDKConfigSO at path: {sdkConfigPath}");
                }

                else
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    _sdkConfigAsset = AssetDatabase.LoadAssetAtPath<SDKConfigSO>(path);

                    _serializedAsset = new SerializedObject(_sdkConfigAsset);
                    _circuitBreakerState = _serializedAsset.FindProperty("circuitBreakerState");
                    _savedHitchTime = _serializedAsset.FindProperty("savedHitchTime");
                }
            }
            
            else
            {
                Debug.LogError($"[SDKStatusTool] Folder does not exist: {sdkConfigPath}");
            }
        }
    }
}
#endif