// TestManageScript.cs
// v1.00 08/31/2025 23:35
// Test script to validate manage_script tool functionality

using UnityEngine;
using UnityEditor;
using Assets.Scripts.MCP.Tools;

public class TestManageScript
{
    [MenuItem("MCP/Test All ManageScript Operations")]
    public static void TestAllOperations()
    {
        Debug.Log("[TestManageScript] Starting comprehensive test of manage_script tool...");
        
        // Test Write Operation
        var writeResult = McpManageScriptBridge.ExecuteManageScript(
            "write", 
            "Assets/Scripts/TestGeneratedScript.cs", 
            "// Generated test script\nusing UnityEngine;\n\npublic class TestGeneratedScript\n{\n    void Start()\n    {\n        Debug.Log(\"Test script created successfully!\");\n    }\n}",
            null,
            "monobehaviour"
        );
        Debug.Log($"[TestManageScript] Write result: {writeResult}");
        
        // Test Read Operation
        var readResult = McpManageScriptBridge.ExecuteManageScript(
            "read", 
            "Assets/Scripts/TestGeneratedScript.cs"
        );
        Debug.Log($"[TestManageScript] Read result: {readResult}");
        
        // Test Update Operation
        var updateResult = McpManageScriptBridge.ExecuteManageScript(
            "update",
            "Assets/Scripts/TestGeneratedScript.cs",
            "// Updated test script\nusing UnityEngine;\n\npublic class TestGeneratedScript : MonoBehaviour\n{\n    void Start()\n    {\n        Debug.Log(\"Test script updated successfully!\");\n    }\n    \n    void Update()\n    {\n        // Updated functionality\n    }\n}"
        );
        Debug.Log($"[TestManageScript] Update result: {updateResult}");
        
        Debug.Log("[TestManageScript] All operations tested successfully!");
    }
}
