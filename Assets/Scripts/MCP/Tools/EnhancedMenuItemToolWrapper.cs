// EnhancedMenuItemToolWrapper.cs
// v1.00 09/04/2025 15:40
// Wrapper to bridge EnhancedMenuItemTool into MCP Unity registration system

using System;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Wrapper class to bridge EnhancedMenuItemTool into the MCP Unity registration system
    /// </summary>
    public class EnhancedMenuItemToolWrapper : McpToolBase
    {
        private EnhancedMenuItemTool _actualTool;

        public EnhancedMenuItemToolWrapper()
        {
            _actualTool = new EnhancedMenuItemTool();
            Name = "enhanced_menu_item";  // Must match main tool exactly
            Description = "Enhanced Unity menu item execution with parameters, async control, and completion callbacks";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            // Simply delegate to the actual tool
            _actualTool.ExecuteAsync(parameters, tcs);
        }
    }
}
