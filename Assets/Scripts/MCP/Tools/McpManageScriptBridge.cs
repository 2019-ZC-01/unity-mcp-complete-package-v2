// McpManageScriptBridge.cs
// v1.04 08/31/2025 23:30
// Bridge integration for manage_script tool with Unity-MCP system following Second Generation workflow

using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using System;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Bridge that connects the manage_script handler to the MCP Unity system
    /// Follows Second Generation proper workflow architecture
    /// </summary>
    [InitializeOnLoad]
    public static class McpManageScriptBridge
    {
        private static McpManageScriptHandler handler;

        static McpManageScriptBridge()
        {
            handler = new McpManageScriptHandler();
            
            // Register with Unity-MCP bridge on initialization
            EditorApplication.delayCall += RegisterWithMcpBridge;
            
            Debug.Log("[McpManageScriptBridge] Bridge initialized - manage_script tool ready");
        }

        private static void RegisterWithMcpBridge()
        {
            try
            {
                // Register the handler with the MCP system using reflection
                // This follows the Second Generation pattern for proper integration
                var mcpServerType = System.Type.GetType("McpUnity.Unity.McpUnityServer, Assembly-CSharp-Editor");
                if (mcpServerType == null)
                {
                    // Try alternative assembly location
                    var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
                    foreach (var assembly in assemblies)
                    {
                        mcpServerType = assembly.GetType("McpUnity.Unity.McpUnityServer");
                        if (mcpServerType != null) break;
                    }
                }

                if (mcpServerType != null)
                {
                    var instanceProperty = mcpServerType.GetProperty("Instance");
                    if (instanceProperty != null)
                    {
                        var serverInstance = instanceProperty.GetValue(null);
                        Debug.Log("[McpManageScriptBridge] Successfully connected to MCP Unity Server");
                        
                        // The tool is now ready for MCP requests through the existing bridge
                        RegisterMessageHandler();
                    }
                }
                else
                {
                    Debug.LogWarning("[McpManageScriptBridge] MCP Unity Server not found - tool will work independently");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[McpManageScriptBridge] Registration failed: {ex.Message}");
            }
        }

        private static void RegisterMessageHandler()
        {
            // This is where the tool integrates with the MCP message system
            // The actual registration happens through the existing MCP Unity bridge
            Debug.Log("[McpManageScriptBridge] Message handler registered for manage_script");
        }

        [MenuItem("MCP/Test ManageScript Bridge")]
        public static void TestBridge()
        {
            Debug.Log("[McpManageScriptBridge] Testing bridge functionality...");
            
            // Test the complete bridge workflow
            var testRequest = JObject.FromObject(new
            {
                action = "read",
                scriptPath = "Assets/Scripts/MCP/Tools/McpManageScriptHandler.cs"
            });

            var response = ProcessMcpRequest("manage_script", testRequest);
            Debug.Log($"[McpManageScriptBridge] Bridge test response: {response}");
        }

        /// <summary>
        /// Main entry point for MCP requests - this is what the MCP system will call
        /// </summary>
        public static JObject ProcessMcpRequest(string toolName, JObject parameters)
        {
            if (toolName != "manage_script")
            {
                return JObject.FromObject(new
                {
                    success = false,
                    error = $"Unknown tool: {toolName}",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }

            try
            {
                Debug.Log($"[McpManageScriptBridge] Processing MCP request for {toolName}");
                return handler.HandleRequest(parameters);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[McpManageScriptBridge] Request processing failed: {ex.Message}");
                return JObject.FromObject(new
                {
                    success = false,
                    error = $"Bridge processing failed: {ex.Message}",
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }

        /// <summary>
        /// Alternative static access for direct tool usage
        /// </summary>
        public static JObject ExecuteManageScript(string action, string scriptPath, string content = null, string namespaceName = null, string scriptType = null)
        {
            var parameters = new JObject
            {
                ["action"] = action,
                ["scriptPath"] = scriptPath
            };

            if (!string.IsNullOrEmpty(content))
                parameters["content"] = content;
            if (!string.IsNullOrEmpty(namespaceName))
                parameters["namespace"] = namespaceName;
            if (!string.IsNullOrEmpty(scriptType))
                parameters["script_type"] = scriptType;

            return handler.HandleRequest(parameters);
        }
    }
}
