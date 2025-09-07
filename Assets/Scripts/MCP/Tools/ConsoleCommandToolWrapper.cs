// ConsoleCommandToolWrapper.cs
// v1.01 09/04/2025 18:23
// Wrapper to bridge ConsoleCommandTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge ConsoleCommandTool into the MCP Unity registration system
    /// </summary>
    public class ConsoleCommandToolWrapper : McpToolBase
    {
        private ConsoleCommandTool _actualTool;

        public ConsoleCommandToolWrapper()
        {
            _actualTool = new ConsoleCommandTool();
            Name = "console_command";  // Must match main tool exactly
            Description = "Execute Unity console commands and debug operations - advanced debugging, performance monitoring, system diagnostics";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}
