// UpdateUIElementToolWrapper.cs
// v1.00 09/01/2025 01:15
// Wrapper to register UpdateUIElementTool from Assets folder into MCP Unity package system

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge UpdateUIElementTool from Assets into the MCP Unity registration system
    /// </summary>
    public class UpdateUIElementToolWrapper : McpToolBase
    {
        private UpdateUIElementTool _actualTool;

        public UpdateUIElementToolWrapper()
        {
            _actualTool = new UpdateUIElementTool();
            Name = "update_ui_element";
            Description = "Modify UI Canvas elements including text, images, buttons for HUD resource levels, crew status, and mission progress";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Delegate to the actual tool implementation
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}
