// PhysicsSimulationToolRegistration.cs
// v1.00 09/02/2025 15:30
// Dynamic registration handler for PhysicsSimulationTool with MCP Unity server

using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using McpUnity.Unity;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Handles automatic registration of PhysicsSimulationTool with the MCP Unity server
    /// </summary>
    [InitializeOnLoad]
    public static class PhysicsSimulationToolRegistration
    {
        static PhysicsSimulationToolRegistration()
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
                    Debug.LogWarning($"[{nameof(PhysicsSimulationToolRegistration)}] MCP Unity server not available");
                    return;
                }

                // Access private _tools dictionary via reflection
                var toolsField = typeof(McpUnityServer).GetField("_tools", 
                    BindingFlags.NonPublic | BindingFlags.Instance);
                    
                if (toolsField == null)
                {
                    Debug.LogError($"[{nameof(PhysicsSimulationToolRegistration)}] Could not find _tools field");
                    return;
                }
                
                var toolsDictionary = toolsField.GetValue(serverInstance) as 
                    System.Collections.Generic.Dictionary<string, McpUnity.Tools.McpToolBase>;
                    
                if (toolsDictionary == null)
                {
                    Debug.LogError($"[{nameof(PhysicsSimulationToolRegistration)}] Could not retrieve tools dictionary");
                    return;
                }

                // Check if already registered
                var toolName = "physics_simulation";
                if (toolsDictionary.ContainsKey(toolName))
                {
                    Debug.Log($"[{nameof(PhysicsSimulationToolRegistration)}] Tool '{toolName}' already registered");
                    return;
                }

                // Create wrapper and register
                var wrapper = new PhysicsSimulationToolWrapper();
                toolsDictionary.Add(wrapper.Name, wrapper);
                
                Debug.Log($"[{nameof(PhysicsSimulationToolRegistration)}] Successfully registered '{toolName}' tool");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(PhysicsSimulationToolRegistration)}] Registration failed: {ex.Message}");
                Debug.LogError($"Stack trace: {ex.StackTrace}");
            }
        }

        [MenuItem("MCP/Register PhysicsSimulation Tool")]
        public static void ManualRegister()
        {
            RegisterTool();
        }
    }
}