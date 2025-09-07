// UpdateGameObjectToolWrapper.cs
// v1.00 09/06/2025 15:28
// Wrapper to bridge UpdateGameObjectTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    public class UpdateGameObjectToolWrapper : McpToolBase
    {
        private UpdateGameObjectTool _actualTool;

        public UpdateGameObjectToolWrapper()
        {
            _actualTool = new UpdateGameObjectTool();
            Name = "update_gameobject";
            Description = "Update GameObject properties and hierarchy management";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}
