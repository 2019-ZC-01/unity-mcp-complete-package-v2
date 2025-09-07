// CreateFileToolWrapper.cs
// v1.00 09/06/2025 14:33
// Wrapper to bridge CreateFileTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge CreateFileTool into the MCP Unity registration system
    /// </summary>
    public class CreateFileToolWrapper : McpToolBase
    {
        private CreateFileTool _actualTool;

        public CreateFileToolWrapper()
        {
            _actualTool = new CreateFileTool();
            Name = "create_file";
            Description = "Create files in Unity system without file size limitation for direct script creation and large content generation";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}
