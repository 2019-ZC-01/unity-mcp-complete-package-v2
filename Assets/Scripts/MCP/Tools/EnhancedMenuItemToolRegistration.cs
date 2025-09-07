// EnhancedMenuItemToolRegistration.cs
// v1.00 09/04/2025 15:40
// Dynamic registration handler for EnhancedMenuItemTool with MCP Unity server

using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using McpUnity.Unity;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Handles automatic registration of EnhancedMenuItemTool with the MCP Unity server
    /// </summary>
    [InitializeOnLoad]
    public static class EnhancedMenuItemToolRegistration
    {
        static EnhancedMenuItemToolRegistration()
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
                    Debug.LogWarning($"[{nameof(EnhancedMenuItemToolRegistration)}] MCP Unity server not available");
                    return;
                }

                // Access private _tools dictionary via reflection
                var toolsField = typeof(McpUnityServer).GetField("_tools", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                    
                if (toolsField == null)
                {
                    Debug.LogError($"[{nameof(EnhancedMenuItemToolRegistration)}] Could not find _tools field");
                    return;
                }
                
                var toolsDictionary = toolsField.GetValue(serverInstance) as 
                    System.Collections.Generic.Dictionary<string, McpUnity.Tools.McpToolBase>;
                    
                if (toolsDictionary == null)
                {
                    Debug.LogError($"[{nameof(EnhancedMenuItemToolRegistration)}] Could not retrieve tools dictionary");
                    return;
                }

                // Check if already registered
                var toolName = "enhanced_menu_item";
                if (toolsDictionary.ContainsKey(toolName))
                {
                    Debug.Log($"[{nameof(EnhancedMenuItemToolRegistration)}] Tool '{toolName}' already registered");
                    return;
                }

                // Create wrapper and register
                var wrapper = new EnhancedMenuItemToolWrapper();
                toolsDictionary.Add(wrapper.Name, wrapper);
                
                Debug.Log($"[{nameof(EnhancedMenuItemToolRegistration)}] Successfully registered '{toolName}' tool");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(EnhancedMenuItemToolRegistration)}] Registration failed: {ex.Message}");
                Debug.LogError($"Stack trace: {ex.StackTrace}");
            }
        }

        [MenuItem("MCP/Register Enhanced Menu Item Tool")]
        public static void ManualRegister()
        {
            RegisterTool();
        }
    }
}
