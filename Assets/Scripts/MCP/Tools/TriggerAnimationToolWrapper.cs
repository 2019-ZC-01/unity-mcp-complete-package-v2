// TriggerAnimationToolWrapper.cs
// v1.01 09/04/2025 01:15
// Wrapper to bridge TriggerAnimationTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge TriggerAnimationTool into the MCP Unity registration system
    /// </summary>
    public class TriggerAnimationToolWrapper : McpToolBase
    {
        private TriggerAnimationTool _actualTool;

        public TriggerAnimationToolWrapper()
        {
            _actualTool = new TriggerAnimationTool();
            Name = "trigger_animation";  // Must match main tool exactly
            Description = "Control Unity Animator states and transitions for astronaut task execution";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}
