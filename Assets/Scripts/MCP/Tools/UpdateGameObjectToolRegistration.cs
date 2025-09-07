// UpdateGameObjectToolRegistration.cs
// v1.00 09/06/2025 15:28
// Dynamic registration handler for UpdateGameObjectTool with MCP Unity server

using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using McpUnity.Unity;

namespace Assets.Scripts.MCP.Tools
{
    [InitializeOnLoad]
    public static class UpdateGameObjectToolRegistration
    {
        static UpdateGameObjectToolRegistration()
        {
            EditorApplication.delayCall += RegisterTool;
        }

        private static void RegisterTool()
        {
            try
            {
                var serverInstance = McpUnityServer.Instance;
                if (serverInstance == null) return;

                var toolsField = typeof(McpUnityServer).GetField("_tools", BindingFlags.NonPublic | BindingFlags.Instance);
                if (toolsField == null) return;
                
                var toolsDictionary = toolsField.GetValue(serverInstance) as System.Collections.Generic.Dictionary<string, McpUnity.Tools.McpToolBase>;
                if (toolsDictionary == null) return;

                var toolName = "update_gameobject";
                if (toolsDictionary.ContainsKey(toolName))
                {
                    Debug.Log($"[{nameof(UpdateGameObjectToolRegistration)}] Tool '{toolName}' already registered");
                    return;
                }

                var wrapper = new UpdateGameObjectToolWrapper();
                toolsDictionary.Add(wrapper.Name, wrapper);
                Debug.Log($"[{nameof(UpdateGameObjectToolRegistration)}] Successfully registered '{toolName}' tool");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{nameof(UpdateGameObjectToolRegistration)}] Registration failed: {ex.Message}");
            }
        }

        [MenuItem("MCP/Register UpdateGameObject Tool")]
        public static void ManualRegister()
        {
            RegisterTool();
        }
    }
}
