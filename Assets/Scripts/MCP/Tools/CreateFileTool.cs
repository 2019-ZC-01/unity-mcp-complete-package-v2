// CreateFileTool.cs
// v1.00 09/06/2025 14:32
// Create files in Unity system without file size limitation for direct script creation
// Enhanced file creation system bypassing normal restrictions for large content generation

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using System.IO;
using System.Text;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of create_file tool for unrestricted file creation
    /// </summary>
    public class CreateFileTool : McpToolBase
    {
        public CreateFileTool()
        {
            Name = "create_file";
            Description = "Create files in Unity system without file size limitation for direct script creation and large content generation";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            try
            {
                Debug.Log($"[{GetType().Name}] Executing with parameters: {parameters}");
                
                // Validation
                var validationResult = ValidateParameters(parameters);
                if (!validationResult.IsValid)
                {
                    tcs.TrySetResult(CreateErrorResult(validationResult.ErrorMessage));
                    return;
                }

                // Execute on main thread for Unity file operations
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformFileCreation(parameters);
                        tcs.TrySetResult(CreateSuccessResult(result));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[{GetType().Name}] File creation failed: {ex.Message}");
                        tcs.TrySetResult(CreateErrorResult(ex.Message));
                    }
                };
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{GetType().Name}] ExecuteAsync failed: {ex.Message}");
                tcs.TrySetResult(CreateErrorResult(ex.Message));
            }
        }

        private ValidationResult ValidateParameters(JObject parameters)
        {
            if (parameters == null)
                return new ValidationResult(false, "Parameters cannot be null");

            // Validate path parameter
            var path = parameters["path"]?.ToString();
            if (string.IsNullOrEmpty(path))
                return new ValidationResult(false, "Path parameter is required");

            // Validate content parameter
            var content = parameters["content"]?.ToString();
            if (content == null)
                return new ValidationResult(false, "Content parameter is required (can be empty string)");

            // Validate path format
            if (!IsValidPath(path))
                return new ValidationResult(false, $"Invalid path format: {path}");

            return new ValidationResult(true);
        }

        private bool IsValidPath(string path)
        {
            try
            {
                // Check for invalid characters
                var invalidChars = Path.GetInvalidPathChars();
                foreach (char c in invalidChars)
                {
                    if (path.Contains(c))
                        return false;
                }

                // Must be absolute path or start with Assets/
                if (!Path.IsPathRooted(path) && !path.StartsWith("Assets/") && !path.StartsWith("Assets\\"))
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        private JObject PerformFileCreation(JObject parameters)
        {
            var path = parameters["path"].ToString();
            var content = parameters["content"].ToString();
            var name = parameters["name"]?.ToString();
            var encoding = parameters["encoding"]?.ToString() ?? "UTF-8";
            var overwrite = parameters["overwrite"]?.ToObject<bool>() ?? true;

            // Normalize path separators
            path = path.Replace('\\', '/');

            // If name is provided and path is directory, combine them
            if (!string.IsNullOrEmpty(name))
            {
                if (Directory.Exists(path) || path.EndsWith("/"))
                {
                    path = Path.Combine(path, name).Replace('\\', '/');
                }
            }

            // Convert relative Assets/ paths to absolute
            string absolutePath;
            if (path.StartsWith("Assets/"))
            {
                absolutePath = Path.Combine(Application.dataPath, path.Substring(7)).Replace('\\', '/');
            }
            else if (Path.IsPathRooted(path))
            {
                absolutePath = path;
            }
            else
            {
                // Assume relative to project root
                absolutePath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, path).Replace('\\', '/');
            }

            // Check if file exists and overwrite settings
            if (File.Exists(absolutePath) && !overwrite)
            {
                throw new Exception($"File already exists and overwrite is disabled: {absolutePath}");
            }

            // Create directory if it doesn't exist
            var directory = Path.GetDirectoryName(absolutePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Determine encoding
            Encoding fileEncoding;
            switch (encoding.ToUpperInvariant())
            {
                case "UTF-8":
                case "UTF8":
                    fileEncoding = new UTF8Encoding(false); // UTF-8 without BOM
                    break;
                case "UTF-8-BOM":
                case "UTF8-BOM":
                    fileEncoding = new UTF8Encoding(true); // UTF-8 with BOM
                    break;
                case "ASCII":
                    fileEncoding = Encoding.ASCII;
                    break;
                case "UNICODE":
                case "UTF-16":
                case "UTF16":
                    fileEncoding = Encoding.Unicode;
                    break;
                default:
                    fileEncoding = new UTF8Encoding(false);
                    break;
            }

            // Write file without size restrictions
            try
            {
                File.WriteAllText(absolutePath, content, fileEncoding);
                
                // If this is in the Assets folder, refresh the AssetDatabase
                if (absolutePath.Contains(Application.dataPath))
                {
                    AssetDatabase.Refresh();
                }

                // Get file info
                var fileInfo = new FileInfo(absolutePath);
                var relativePath = GetRelativePath(absolutePath);

                return new JObject
                {
                    ["action"] = "create_file",
                    ["path"] = path,
                    ["absolutePath"] = absolutePath,
                    ["relativePath"] = relativePath,
                    ["status"] = "success",
                    ["message"] = $"File created successfully: {Path.GetFileName(absolutePath)}",
                    ["fileName"] = fileInfo.Name,
                    ["fileSize"] = fileInfo.Length,
                    ["sizeInKB"] = Math.Round(fileInfo.Length / 1024.0, 2),
                    ["encoding"] = encoding,
                    ["contentLength"] = content.Length,
                    ["lineCount"] = content.Split('\n').Length,
                    ["directory"] = directory,
                    ["extension"] = fileInfo.Extension,
                    ["isInAssetsFolder"] = absolutePath.Contains(Application.dataPath),
                    ["overwritten"] = File.Exists(absolutePath),
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to write file: {ex.Message}");
            }
        }

        private string GetRelativePath(string absolutePath)
        {
            try
            {
                var projectRoot = Directory.GetParent(Application.dataPath).FullName;
                if (absolutePath.StartsWith(projectRoot))
                {
                    return absolutePath.Substring(projectRoot.Length + 1).Replace('\\', '/');
                }
                return absolutePath;
            }
            catch
            {
                return absolutePath;
            }
        }

        private JObject CreateSuccessResult(object data)
        {
            return new JObject
            {
                ["success"] = true,
                ["tool"] = Name,
                ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                ["data"] = JToken.FromObject(data)
            };
        }

        private JObject CreateErrorResult(string error)
        {
            return new JObject
            {
                ["success"] = false,
                ["tool"] = Name,
                ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                ["error"] = error
            };
        }

        private class ValidationResult
        {
            public bool IsValid { get; }
            public string ErrorMessage { get; }
            
            public ValidationResult(bool isValid, string errorMessage = null)
            {
                IsValid = isValid;
                ErrorMessage = errorMessage;
            }
        }
    }
}
