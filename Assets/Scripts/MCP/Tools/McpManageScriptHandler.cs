// McpManageScriptHandler.cs
// v1.03 08/31/2025 23:25
// MCP handler for manage_script tool following Second Generation proper workflow

using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// MCP Handler for manage_script functionality that integrates properly with Unity-MCP bridge
    /// </summary>
    public class McpManageScriptHandler
    {
        private const string TOOL_NAME = "manage_script";

        [MenuItem("MCP/Test ManageScript Handler")]
        public static void TestHandler()
        {
            var handler = new McpManageScriptHandler();
            
            // Test read operation
            var testParams = JObject.FromObject(new
            {
                action = "read",
                scriptPath = "Assets/Scripts/GameManager.cs"
            });
            
            var result = handler.HandleRequest(testParams);
            Debug.Log($"[McpManageScriptHandler] Test result: {result}");
        }

        public JObject HandleRequest(JObject parameters)
        {
            try
            {
                Debug.Log($"[{TOOL_NAME}] Processing request: {parameters}");

                if (parameters == null)
                {
                    return CreateErrorResponse("Parameters cannot be null");
                }

                var action = parameters["action"]?.ToString();
                var scriptPath = parameters["scriptPath"]?.ToString();

                if (string.IsNullOrEmpty(action))
                {
                    return CreateErrorResponse("Action parameter is required");
                }

                if (string.IsNullOrEmpty(scriptPath))
                {
                    return CreateErrorResponse("scriptPath parameter is required");
                }

                if (!scriptPath.EndsWith(".cs"))
                {
                    return CreateErrorResponse("scriptPath must end with .cs extension");
                }

                switch (action.ToLower())
                {
                    case "read":
                        return HandleReadAction(scriptPath);
                    case "write":
                        var writeContent = parameters["content"]?.ToString();
                        if (string.IsNullOrEmpty(writeContent))
                        {
                            return CreateErrorResponse("content parameter is required for write action");
                        }
                        return HandleWriteAction(scriptPath, writeContent, parameters);
                    case "update":
                        var updateContent = parameters["content"]?.ToString();
                        if (string.IsNullOrEmpty(updateContent))
                        {
                            return CreateErrorResponse("content parameter is required for update action");
                        }
                        return HandleUpdateAction(scriptPath, updateContent, parameters);
                    default:
                        return CreateErrorResponse($"Unsupported action: {action}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{TOOL_NAME}] Handler error: {ex.Message}");
                return CreateErrorResponse($"Handler execution failed: {ex.Message}");
            }
        }

        private JObject HandleReadAction(string scriptPath)
        {
            var fullPath = GetFullScriptPath(scriptPath);
            Debug.Log($"[{TOOL_NAME}] Reading script: {fullPath}");

            if (!File.Exists(fullPath))
            {
                return CreateErrorResponse($"Script file not found: {scriptPath}");
            }

            try
            {
                var content = File.ReadAllText(fullPath);
                var info = AnalyzeScript(content);

                return CreateSuccessResponse(new
                {
                    action = "read",
                    scriptPath = scriptPath,
                    fullPath = fullPath,
                    content = content,
                    fileSize = content.Length,
                    lineCount = content.Split('\n').Length,
                    analysis = info
                });
            }
            catch (Exception ex)
            {
                return CreateErrorResponse($"Failed to read script: {ex.Message}");
            }
        }

        private JObject HandleWriteAction(string scriptPath, string content, JObject parameters)
        {
            var fullPath = GetFullScriptPath(scriptPath);
            Debug.Log($"[{TOOL_NAME}] Writing script: {fullPath}");

            if (File.Exists(fullPath))
            {
                return CreateErrorResponse($"Script already exists. Use 'update' action instead: {scriptPath}");
            }

            try
            {
                var directory = Path.GetDirectoryName(fullPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var processedContent = ApplyEnhancements(content, parameters);
                File.WriteAllText(fullPath, processedContent);
                AssetDatabase.Refresh();

                return CreateSuccessResponse(new
                {
                    action = "write",
                    scriptPath = scriptPath,
                    fullPath = fullPath,
                    bytesWritten = processedContent.Length
                });
            }
            catch (Exception ex)
            {
                return CreateErrorResponse($"Failed to write script: {ex.Message}");
            }
        }

        private JObject HandleUpdateAction(string scriptPath, string content, JObject parameters)
        {
            var fullPath = GetFullScriptPath(scriptPath);
            Debug.Log($"[{TOOL_NAME}] Updating script: {fullPath}");

            if (!File.Exists(fullPath))
            {
                return CreateErrorResponse($"Script not found for update: {scriptPath}");
            }

            try
            {
                var originalContent = File.ReadAllText(fullPath);
                var backupPath = fullPath + ".backup." + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                File.WriteAllText(backupPath, originalContent);

                var processedContent = ApplyEnhancements(content, parameters);
                File.WriteAllText(fullPath, processedContent);
                AssetDatabase.Refresh();

                return CreateSuccessResponse(new
                {
                    action = "update",
                    scriptPath = scriptPath,
                    fullPath = fullPath,
                    backupPath = backupPath,
                    bytesWritten = processedContent.Length,
                    originalSize = originalContent.Length
                });
            }
            catch (Exception ex)
            {
                return CreateErrorResponse($"Failed to update script: {ex.Message}");
            }
        }

        private string GetFullScriptPath(string scriptPath)
        {
            if (scriptPath.StartsWith("Assets/"))
            {
                return Path.Combine(Application.dataPath.Replace("/Assets", ""), scriptPath);
            }

            if (Path.IsPathRooted(scriptPath))
            {
                return scriptPath;
            }

            return Path.Combine(Application.dataPath, "Scripts", scriptPath);
        }

        private string ApplyEnhancements(string content, JObject parameters)
        {
            var namespaceName = parameters["namespace"]?.ToString();
            var scriptType = parameters["script_type"]?.ToString();

            if (!string.IsNullOrEmpty(namespaceName) && !content.Contains($"namespace {namespaceName}"))
            {
                content = WrapInNamespace(content, namespaceName);
            }

            if (!string.IsNullOrEmpty(scriptType))
            {
                content = ApplyScriptTypeEnhancements(content, scriptType);
            }

            return content;
        }

        private string WrapInNamespace(string content, string namespaceName)
        {
            var indentedContent = string.Join("\n", 
                Array.ConvertAll(content.Split('\n'), line => 
                    string.IsNullOrWhiteSpace(line) ? line : "    " + line));
            
            return $"namespace {namespaceName}\n{{\n{indentedContent}\n}}";
        }

        private string ApplyScriptTypeEnhancements(string content, string scriptType)
        {
            switch (scriptType.ToLower())
            {
                case "monobehaviour":
                    if (!content.Contains("using UnityEngine;"))
                        content = "using UnityEngine;\n" + content;
                    break;
                case "editor":
                    if (!content.Contains("using UnityEditor;"))
                        content = "using UnityEditor;\n" + content;
                    break;
            }
            return content;
        }

        private object AnalyzeScript(string content)
        {
            var hasNamespace = content.Contains("namespace ");
            var hasMonoBehaviour = content.Contains(": MonoBehaviour");
            var hasScriptableObject = content.Contains(": ScriptableObject");
            var hasEditor = content.Contains("using UnityEditor;");

            string scriptType = "Standard";
            if (hasMonoBehaviour) scriptType = "MonoBehaviour";
            else if (hasScriptableObject) scriptType = "ScriptableObject";
            else if (hasEditor) scriptType = "Editor";

            return new
            {
                hasNamespace,
                scriptType,
                hasMonoBehaviour,
                hasScriptableObject,
                hasEditor
            };
        }

        private JObject CreateSuccessResponse(object data)
        {
            return JObject.FromObject(new
            {
                success = true,
                tool = TOOL_NAME,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                data = data
            });
        }

        private JObject CreateErrorResponse(string error)
        {
            return JObject.FromObject(new
            {
                success = false,
                tool = TOOL_NAME,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                error = error
            });
        }
    }
}
