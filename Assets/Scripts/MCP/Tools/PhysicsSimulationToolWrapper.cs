// PhysicsSimulationToolWrapper.cs
// v1.00 09/02/2025 15:30
// Wrapper to bridge PhysicsSimulationTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge PhysicsSimulationTool into the MCP Unity registration system
    /// </summary>
    public class PhysicsSimulationToolWrapper : McpToolBase
    {
        private PhysicsSimulationTool _actualTool;

        public PhysicsSimulationToolWrapper()
        {
            _actualTool = new PhysicsSimulationTool();
            Name = "physics_simulation";
            Description = "Control Unity physics simulation and Rigidbody properties - handle container movement, construction physics, vehicle dynamics";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}