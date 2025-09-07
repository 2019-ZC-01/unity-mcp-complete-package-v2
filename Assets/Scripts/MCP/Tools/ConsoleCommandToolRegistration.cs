// ConsoleCommandToolRegistration.cs
// v1.01 09/04/2025 18:23
// Dynamic registration handler for ConsoleCommandTool with MCP Unity server

using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using McpUnity.Unity;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Handles automatic registration of ConsoleCommandTool with the MCP Unity server
    /// </summary>
    [InitializeOnLoad]
    public static class ConsoleCommandToolRegistration
    {
        static ConsoleCommandToolRegistration()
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
                    Debug.LogWarning($"[{nameof(ConsoleCommandToolRegistration)}] MCP Unity server not available");
                    return;
                }

                // Access private _tools dictionary via reflection
                var toolsField = typeof(McpUnityServer).GetField("_tools", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                    
                if (toolsField == null)
                {
                    Debug.LogError($"[{nameof(ConsoleCommandToolRegistration)}] Could not find _tools field");
                    return;
                }
                
                var toolsDictionary = toolsField.GetValue(serverInstance) as 
                    System.Collections.Generic.Dictionary<string, McpUnity.Tools.McpToolBase>;
                    
                if (toolsDictionary == null)
                {
                    Debug.LogError($"[{nameof(ConsoleCommandToolRegistration)}] Could not retrieve tools dictionary");
                    return;
                }

                // Check if already registered
                var toolName = "console_command";
                if (toolsDictionary.ContainsKey(toolName))
                {
                    Debug.Log($"[{nameof(ConsoleCommandToolRegistration)}] Tool '{toolName}' already registered");
                    return;
                }

                // Create wrapper and register
                var wrapper = new ConsoleCommandToolWrapper();
                toolsDictionary.Add(wrapper.Name, wrapper);
                
                Debug.Log($"[{nameof(ConsoleCommandToolRegistration)}] Successfully registered '{toolName}' tool");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(ConsoleCommandToolRegistration)}] Registration failed: {ex.Message}");
                Debug.LogError($"Stack trace: {ex.StackTrace}");
            }
        }

        [MenuItem("MCP/Register ConsoleCommand Tool")]
        public static void ManualRegister()
        {
            RegisterTool();
        }
    }
}
