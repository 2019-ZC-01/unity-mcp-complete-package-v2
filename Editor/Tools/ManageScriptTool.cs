// ManageScriptTool.cs
// v1.01 08/31/2025 22:45
// Enhanced Unity script management tool with read, write, and update operations for Mars colonization game script integration

using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace McpUnity.Tools
{
    /// <summary>
    /// Second Generation tool for comprehensive Unity script management with enhanced error handling
    /// Supports read, write, and update operations for Mars colonization game script integration
    /// </summary>
    public class ManageScriptTool : McpToolBase
    {
        public ManageScriptTool()
        {
            Name = "manage_script";
            Description = "Enhanced Unity script management tool - read, write, and update existing Unity scripts with namespace and type support";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            try
            {
                Debug.Log($"[ManageScriptTool] Starting execution with parameters: {parameters.ToString()}");
                
                // Enhanced validation from archive patterns
                if (parameters == null)
                {
                    Debug.LogError("[ManageScriptTool] Parameters are null");
                    tcs.TrySetException(new ArgumentNullException(nameof(parameters), "Parameters cannot be null"));
                    return;
                }

                var validationResult = ValidateParameters(parameters);
                if (!validationResult.IsValid)
                {
                    Debug.LogError($"[ManageScriptTool] Parameter validation failed: {validationResult.ErrorMessage}");
                    tcs.TrySetException(new ArgumentException(validationResult.ErrorMessage));
                    return;
                }

                var action = parameters["action"]?.ToString();
                Debug.Log($"[ManageScriptTool] Executing action: {action}");
                
                // Progressive execution with enhanced error handling
                JObject result;
                switch (action?.ToLower())
                {
                    case "read":
                        result = ExecuteReadAction(parameters);
                        break;
                    case "write":
                        result = ExecuteWriteAction(parameters);
                        break;
                    case "update":
                        result = ExecuteUpdateAction(parameters);
                        break;
                    default:
                        result = CreateErrorResult($"Unsupported action: {action}");
                        break;
                }

                Debug.Log($"[ManageScriptTool] Action {action} completed successfully");
                tcs.TrySetResult(result);
            }
            catch (Exception ex)
            {
                // Enhanced error reporting from archive analysis
                Debug.LogError($"[ManageScriptTool] Execution failed: {ex.Message}");
                Debug.LogError($"[ManageScriptTool] Stack trace: {ex.StackTrace}");
                
                var errorResult = CreateErrorResult($"manage_script execution failed: {ex.Message}");
                tcs.TrySetResult(errorResult);
            }
        }

        private ValidationResult ValidateParameters(JObject parameters)
        {
            // Progressive validation protocol from Second Generation
            var action = parameters["action"]?.ToString();
            if (string.IsNullOrEmpty(action))
            {
                return new ValidationResult(false, "Action parameter is required");
            }

            var scriptPath = parameters["scriptPath"]?.ToString();
            if (string.IsNullOrEmpty(scriptPath))
            {
                return new ValidationResult(false, "scriptPath parameter is required");
            }

            // Validate action type
            if (!IsValidAction(action))
            {
                return new ValidationResult(false, $"Invalid action '{action}'. Supported actions: read, write, update");
            }

            // Validate script path format
            if (!scriptPath.EndsWith(".cs"))
            {
                return new ValidationResult(false, "scriptPath must end with .cs extension");
            }

            // Action-specific validation
            switch (action.ToLower())
            {
                case "write":
                case "update":
                    var content = parameters["content"]?.ToString();
                    if (string.IsNullOrEmpty(content))
                    {
                        return new ValidationResult(false, $"content parameter is required for {action} action");
                    }
                    break;
            }

            return new ValidationResult(true, null);
        }

        private bool IsValidAction(string action)
        {
            var validActions = new[] { "read", "write", "update" };
            return Array.Exists(validActions, a => a.Equals(action, StringComparison.OrdinalIgnoreCase));
        }

        private JObject ExecuteReadAction(JObject parameters)
        {
            var scriptPath = parameters["scriptPath"].ToString();
            var fullPath = GetFullScriptPath(scriptPath);

            Debug.Log($"[ManageScriptTool] Reading script from: {fullPath}");

            if (!File.Exists(fullPath))
            {
                return CreateErrorResult($"Script file not found: {scriptPath}");
            }

            try
            {
                var content = File.ReadAllText(fullPath);
                var scriptInfo = AnalyzeScriptContent(content);

                return CreateSuccessResult(new
                {
                    action = "read",
                    scriptPath = scriptPath,
                    fullPath = fullPath,
                    content = content,
                    fileSize = content.Length,
                    lineCount = content.Split('\n').Length,
                    namespaceName = scriptInfo.Namespace,
                    scriptType = scriptInfo.ScriptType,
                    className = scriptInfo.ClassName
                });
            }
            catch (Exception ex)
            {
                return CreateErrorResult($"Failed to read script: {ex.Message}");
            }
        }

        private JObject ExecuteWriteAction(JObject parameters)
        {
            var scriptPath = parameters["scriptPath"].ToString();
            var content = parameters["content"].ToString();
            var fullPath = GetFullScriptPath(scriptPath);

            Debug.Log($"[ManageScriptTool] Writing script to: {fullPath}");

            // Enhanced safety check - prevent overwriting existing files without explicit update
            if (File.Exists(fullPath))
            {
                return CreateErrorResult($"Script file already exists. Use 'update' action to modify existing files: {scriptPath}");
            }

            try
            {
                // Ensure directory exists
                var directory = Path.GetDirectoryName(fullPath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                    Debug.Log($"[ManageScriptTool] Created directory: {directory}");
                }

                // Apply enhanced formatting if namespace/script_type provided
                var enhancedContent = ApplyScriptEnhancements(content, parameters);

                File.WriteAllText(fullPath, enhancedContent);
                AssetDatabase.Refresh();

                Debug.Log($"[ManageScriptTool] Successfully wrote script: {scriptPath}");

                return CreateSuccessResult(new
                {
                    action = "write",
                    scriptPath = scriptPath,
                    fullPath = fullPath,
                    bytesWritten = enhancedContent.Length,
                    linesWritten = enhancedContent.Split('\n').Length
                });
            }
            catch (Exception ex)
            {
                return CreateErrorResult($"Failed to write script: {ex.Message}");
            }
        }

        private JObject ExecuteUpdateAction(JObject parameters)
        {
            var scriptPath = parameters["scriptPath"].ToString();
            var content = parameters["content"].ToString();
            var fullPath = GetFullScriptPath(scriptPath);

            Debug.Log($"[ManageScriptTool] Updating script at: {fullPath}");

            if (!File.Exists(fullPath))
            {
                return CreateErrorResult($"Script file not found for update: {scriptPath}");
            }

            try
            {
                // Backup original content for rollback capability
                var originalContent = File.ReadAllText(fullPath);
                var backupPath = fullPath + ".backup." + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                File.WriteAllText(backupPath, originalContent);

                Debug.Log($"[ManageScriptTool] Created backup: {backupPath}");

                // Apply enhanced formatting if namespace/script_type provided
                var enhancedContent = ApplyScriptEnhancements(content, parameters);

                File.WriteAllText(fullPath, enhancedContent);
                AssetDatabase.Refresh();

                Debug.Log($"[ManageScriptTool] Successfully updated script: {scriptPath}");

                return CreateSuccessResult(new
                {
                    action = "update",
                    scriptPath = scriptPath,
                    fullPath = fullPath,
                    backupPath = backupPath,
                    bytesWritten = enhancedContent.Length,
                    originalSize = originalContent.Length,
                    linesWritten = enhancedContent.Split('\n').Length
                });
            }
            catch (Exception ex)
            {
                return CreateErrorResult($"Failed to update script: {ex.Message}");
            }
        }

        private string ApplyScriptEnhancements(string content, JObject parameters)
        {
            var namespaceName = parameters["namespace"]?.ToString();
            var scriptType = parameters["script_type"]?.ToString();

            // If no enhancements specified, return content as-is
            if (string.IsNullOrEmpty(namespaceName) && string.IsNullOrEmpty(scriptType))
            {
                return content;
            }

            // Apply namespace wrapping if specified
            if (!string.IsNullOrEmpty(namespaceName) && !content.Contains($"namespace {namespaceName}"))
            {
                content = $"namespace {namespaceName}\n{{\n{IndentContent(content)}\n}}";
            }

            // Apply script type enhancements if specified
            if (!string.IsNullOrEmpty(scriptType))
            {
                content = ApplyScriptTypeEnhancements(content, scriptType);
            }

            return content;
        }

        private string ApplyScriptTypeEnhancements(string content, string scriptType)
        {
            switch (scriptType.ToLower())
            {
                case "monobehaviour":
                    if (!content.Contains(": MonoBehaviour"))
                    {
                        content = content.Replace("public class", "public class") + " : MonoBehaviour";
                    }
                    break;
                case "scriptableobject":
                    if (!content.Contains(": ScriptableObject"))
                    {
                        content = content.Replace("public class", "public class") + " : ScriptableObject";
                    }
                    break;
                case "editor":
                    if (!content.Contains("using UnityEditor;"))
                    {
                        content = "using UnityEditor;\n" + content;
                    }
                    break;
            }

            return content;
        }

        private string IndentContent(string content)
        {
            var lines = content.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(lines[i]))
                {
                    lines[i] = "    " + lines[i];
                }
            }
            return string.Join("\n", lines);
        }

        private string GetFullScriptPath(string scriptPath)
        {
            // Handle relative paths from Assets folder
            if (scriptPath.StartsWith("Assets/"))
            {
                return Path.Combine(Application.dataPath.Replace("/Assets", ""), scriptPath);
            }
            
            // Handle absolute paths
            if (Path.IsPathRooted(scriptPath))
            {
                return scriptPath;
            }
            
            // Default to Scripts folder
            return Path.Combine(Application.dataPath, "Scripts", scriptPath);
        }

        private ScriptAnalysisResult AnalyzeScriptContent(string content)
        {
            var result = new ScriptAnalysisResult();
            
            // Extract namespace
            var namespaceIndex = content.IndexOf("namespace ");
            if (namespaceIndex >= 0)
            {
                var endIndex = content.IndexOf('\n', namespaceIndex);
                if (endIndex > 0)
                {
                    result.Namespace = content.Substring(namespaceIndex + 10, endIndex - namespaceIndex - 10).Trim();
                }
            }

            // Extract class name
            var classIndex = content.IndexOf("public class ");
            if (classIndex >= 0)
            {
                var startIndex = classIndex + 13;
                var endIndex = content.IndexOfAny(new[] { ' ', ':', '\n' }, startIndex);
                if (endIndex > 0)
                {
                    result.ClassName = content.Substring(startIndex, endIndex - startIndex).Trim();
                }
            }

            // Determine script type
            if (content.Contains(": MonoBehaviour"))
                result.ScriptType = "MonoBehaviour";
            else if (content.Contains(": ScriptableObject"))
                result.ScriptType = "ScriptableObject";
            else if (content.Contains("using UnityEditor;"))
                result.ScriptType = "Editor";
            else
                result.ScriptType = "Standard";

            return result;
        }

        private JObject CreateSuccessResult(object data)
        {
            return JObject.FromObject(new
            {
                success = true,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                tool = "manage_script",
                data = data
            });
        }

        private JObject CreateErrorResult(string message)
        {
            return JObject.FromObject(new
            {
                success = false,
                error = message,
                timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                tool = "manage_script"
            });
        }

        // Helper classes
        private class ValidationResult
        {
            public bool IsValid { get; }
            public string ErrorMessage { get; }

            public ValidationResult(bool isValid, string errorMessage)
            {
                IsValid = isValid;
                ErrorMessage = errorMessage;
            }
        }

        private class ScriptAnalysisResult
        {
            public string Namespace { get; set; } = "";
            public string ClassName { get; set; } = "";
            public string ScriptType { get; set; } = "Standard";
        }
    }
}
