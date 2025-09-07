// GetAssetsToolRegistration.cs
// v1.00 09/05/2025 15:34
// Dynamic registration handler for GetAssetsTool with MCP Unity server

using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using McpUnity.Unity;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Handles automatic registration of GetAssetsTool with the MCP Unity server
    /// </summary>
    [InitializeOnLoad]
    public static class GetAssetsToolRegistration
    {
        static GetAssetsToolRegistration()
        {
            // Register after delay to ensure MCP server is initialized
            EditorApplication.delayCall += RegisterTool;
        }

        private static void RegisterTool()
        {
            try
            {
                // Get MCP Unity server instance
                var serverInstance = McpUnityServer.Instance;
                if (serverInstance == null)
                {
                    Debug.LogWarning($"[{nameof(GetAssetsToolRegistration)}] MCP Unity server not available");
                    return;
                }

                // Access private _tools dictionary via reflection
                var toolsField = typeof(McpUnityServer).GetField("_tools", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                    
                if (toolsField == null)
                {
                    Debug.LogError($"[{nameof(GetAssetsToolRegistration)}] Could not find _tools field");
                    return;
                }
                
                var toolsDictionary = toolsField.GetValue(serverInstance) as 
                    System.Collections.Generic.Dictionary<string, McpUnity.Tools.McpToolBase>;
                    
                if (toolsDictionary == null)
                {
                    Debug.LogError($"[{nameof(GetAssetsToolRegistration)}] Could not retrieve tools dictionary");
                    return;
                }

                // Check if already registered
                var toolName = "get_assets";
                if (toolsDictionary.ContainsKey(toolName))
                {
                    Debug.Log($"[{nameof(GetAssetsToolRegistration)}] Tool '{toolName}' already registered");
                    return;
                }

                // Create wrapper and register
                var wrapper = new GetAssetsToolWrapper();
                toolsDictionary.Add(wrapper.Name, wrapper);
                
                Debug.Log($"[{nameof(GetAssetsToolRegistration)}] Successfully registered '{toolName}' tool");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(GetAssetsToolRegistration)}] Registration failed: {ex.Message}");
                Debug.LogError($"Stack trace: {ex.StackTrace}");
            }
        }

        [MenuItem("MCP/Register GetAssets Tool")]
        public static void ManualRegister()
        {
            RegisterTool();
        }
    }
}