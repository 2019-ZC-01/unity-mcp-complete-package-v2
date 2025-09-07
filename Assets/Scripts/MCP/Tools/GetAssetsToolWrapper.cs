// GetAssetsToolWrapper.cs
// v1.00 09/05/2025 15:33
// Wrapper to bridge GetAssetsTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge GetAssetsTool into the MCP Unity registration system
    /// </summary>
    public class GetAssetsToolWrapper : McpToolBase
    {
        private GetAssetsTool _actualTool;

        public GetAssetsToolWrapper()
        {
            _actualTool = new GetAssetsTool();
            Name = "get_assets";
            Description = "Asset search and metadata retrieval - query objects and return all available data with filtering options";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}