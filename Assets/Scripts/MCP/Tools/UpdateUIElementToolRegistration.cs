// UpdateUIElementToolRegistration.cs
// v1.00 09/01/2025 01:20
// Registration handler for UpdateUIElementTool to integrate with MCP Unity system

using System;
using UnityEngine;
using UnityEditor;
using McpUnity.Unity;
using System.Reflection;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Handles registration of UpdateUIElementTool with the MCP Unity server
    /// Uses reflection to dynamically register the tool without modifying package files
    /// </summary>
    [InitializeOnLoad]
    public static class UpdateUIElementToolRegistration
    {
        static UpdateUIElementToolRegistration()
        {
            // Register after a slight delay to ensure MCP server is initialized
            EditorApplication.delayCall += RegisterTool;
        }

        private static void RegisterTool()
        {
            try
            {
                // Get the MCP Unity server instance
                var serverInstance = McpUnityServer.Instance;
                if (serverInstance == null)
                {
                    Debug.LogWarning("[UpdateUIElementToolRegistration] MCP Unity server instance not available");
                    return;
                }

                // Use reflection to access the private _tools dictionary
                var toolsField = typeof(McpUnityServer).GetField("_tools", BindingFlags.NonPublic | BindingFlags.Instance);
                if (toolsField == null)
                {
                    Debug.LogError("[UpdateUIElementToolRegistration] Could not find _tools field in McpUnityServer");
                    return;
                }

                var toolsDictionary = toolsField.GetValue(serverInstance) as System.Collections.Generic.Dictionary<string, McpUnity.Tools.McpToolBase>;
                if (toolsDictionary == null)
                {
                    Debug.LogError("[UpdateUIElementToolRegistration] Could not retrieve tools dictionary");
                    return;
                }

                // Check if tool is already registered
                var toolName = "update_ui_element";
                if (toolsDictionary.ContainsKey(toolName))
                {
                    Debug.Log($"[UpdateUIElementToolRegistration] Tool '{toolName}' already registered");
                    return;
                }

                // Create and register the wrapper
                var wrapper = new Assets.Scripts.MCP.Tools.UpdateUIElementToolWrapper();
                toolsDictionary.Add(wrapper.Name, wrapper);
                
                Debug.Log($"[UpdateUIElementToolRegistration] Successfully registered '{toolName}' tool with MCP Unity server");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UpdateUIElementToolRegistration] Failed to register tool: {ex.Message}");
                Debug.LogError($"[UpdateUIElementToolRegistration] Stack trace: {ex.StackTrace}");
            }
        }

        [MenuItem("MCP/Register UpdateUIElement Tool")]
        public static void ManualRegister()
        {
            RegisterTool();
        }
    }
}
