// SceneManagementToolWrapper.cs
// v1.00 09/02/2025 19:45
// Wrapper to bridge SceneManagementTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge SceneManagementTool into the MCP Unity registration system
    /// </summary>
    public class SceneManagementToolWrapper : McpToolBase
    {
        private SceneManagementTool _actualTool;

        public SceneManagementToolWrapper()
        {
            _actualTool = new SceneManagementTool();
            Name = "scene_management";
            Description = "Save, load, and manage Unity scene states - persist Level 1 progress, reload mission states, handle multi-scene management";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}