// NavMeshOperationToolWrapper.cs
// v1.00 09/02/2025 14:35
// Wrapper to bridge NavMeshOperationTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge NavMeshOperationTool into the MCP Unity registration system
    /// </summary>
    public class NavMeshOperationToolWrapper : McpToolBase
    {
        private NavMeshOperationTool _actualTool;

        public NavMeshOperationToolWrapper()
        {
            _actualTool = new NavMeshOperationTool();
            Name = "navmesh_operation";
            Description = "Generate and update NavMesh for AI pathfinding on Mars terrain - enables astronaut navigation on 2km x 2km Mars colonization terrain";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}