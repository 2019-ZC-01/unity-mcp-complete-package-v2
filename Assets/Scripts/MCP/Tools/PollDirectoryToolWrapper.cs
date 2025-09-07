// PollDirectoryToolWrapper.cs
// v1.00 09/06/2025 15:42
// Wrapper to bridge PollDirectoryTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge PollDirectoryTool into the MCP Unity registration system
    /// </summary>
    public class PollDirectoryToolWrapper : McpToolBase
    {
        private PollDirectoryTool _actualTool;

        public PollDirectoryToolWrapper()
        {
            _actualTool = new PollDirectoryTool();
            Name = "poll_directory";
            Description = "Directory scanning with advanced filtering for Unity Asset Database - query objects and return all available data with filtering options";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}