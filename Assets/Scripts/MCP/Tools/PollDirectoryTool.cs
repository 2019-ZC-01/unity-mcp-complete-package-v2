// PollDirectoryTool.cs
// v1.02 09/06/2025 16:47
// Directory scanning with advanced filtering for Unity Asset Database integration
// Query Unity directories and return comprehensive metadata with asset type filtering

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using System.IO;
using System.Collections.Generic;
using System.Linq;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of poll_directory tool for Unity Asset Database scanning
    /// </summary>
    public class PollDirectoryTool : McpToolBase
    {
        public PollDirectoryTool()
        {
            Name = "poll_directory";
            Description = "Directory scanning with advanced filtering for Unity Asset Database - query objects and return all available data with filtering options";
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
                    Debug.Log($"[{GetType().Name}] Validation failed: {validationResult.ErrorMessage}");
                    tcs.TrySetResult(CreateErrorResult(validationResult.ErrorMessage));
                    return;
                }

                Debug.Log($"[{GetType().Name}] Validation passed, starting scan...");

                // Execute immediately rather than using delayCall to avoid potential issues
                try
                {
                    var result = PerformDirectoryScan(parameters);
                    Debug.Log($"[{GetType().Name}] Scan completed successfully");
                    tcs.TrySetResult(CreateSuccessResult(result));
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[{GetType().Name}] Directory scan failed: {ex.Message}");
                    tcs.TrySetResult(CreateErrorResult(ex.Message));
                }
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
            
            // Path parameter is required
            if (!parameters.ContainsKey("path"))
                return new ValidationResult(false, "Path parameter is required");
            
            var path = parameters["path"]?.ToString();
            if (string.IsNullOrEmpty(path))
                return new ValidationResult(false, "Path cannot be empty");
            
            return new ValidationResult(true);
        }

        private JObject PerformDirectoryScan(JObject parameters)
        {
            var path = parameters["path"]?.ToString();
            var mode = parameters["mode"]?.ToString() ?? "all";
            var limit = parameters["limit"]?.ToObject<int?>() ?? 100;
            var recursive = parameters["recursive"]?.ToObject<bool?>() ?? true;

            Debug.Log($"[PollDirectoryTool] Starting scan of path: {path}");

            var results = new List<JObject>();
            var processedCount = 0;

            try
            {
                // Always use file system approach for simplicity and reliability
                results = ScanFileSystem(path, recursive, mode, limit, out processedCount);

                Debug.Log($"[PollDirectoryTool] Scan complete: {results.Count} items returned, {processedCount} processed");

                return new JObject
                {
                    ["path"] = path,
                    ["mode"] = mode,
                    ["total_found"] = processedCount,
                    ["returned_count"] = results.Count,
                    ["recursive"] = recursive,
                    ["items"] = new JArray(results)
                };
            }
            catch (DirectoryNotFoundException)
            {
                throw new ArgumentException($"Directory not found: {path}");
            }
            catch (UnauthorizedAccessException)
            {
                throw new ArgumentException($"Access denied to directory: {path}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PollDirectoryTool] Unexpected error: {ex.Message}");
                throw;
            }
        }

        private List<JObject> ScanFileSystem(string path, bool recursive, string mode, int limit, out int processedCount)
        {
            var results = new List<JObject>();
            processedCount = 0;

            try
            {
                Debug.Log($"[PollDirectoryTool] File system scan starting for: {path}");
                
                // Convert Assets/ path to physical path if needed
                string physicalPath = path;
                if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                {
                    physicalPath = Path.Combine(Application.dataPath, path.Substring(7));
                }
                
                Debug.Log($"[PollDirectoryTool] Physical path: {physicalPath}");
                
                var directoryInfo = new DirectoryInfo(physicalPath);
                if (!directoryInfo.Exists)
                {
                    throw new DirectoryNotFoundException($"Directory not found: {physicalPath}");
                }
                
                var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                
                // Get files
                var files = directoryInfo.GetFiles("*", searchOption);
                Debug.Log($"[PollDirectoryTool] Found {files.Length} files");
                    
                foreach (var file in files.Take(limit))
                {
                    try
                    {
                        processedCount++;
                        var item = new JObject();
                        
                        item["name"] = file.Name;
                        item["path"] = file.FullName;
                        item["is_directory"] = false;
                        item["extension"] = file.Extension;
                        
                        if (mode != "name_only")
                        {
                            item["size"] = file.Length;
                            item["creation_time"] = file.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
                            item["last_modified"] = file.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
                        }
                        
                        results.Add(item);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"[PollDirectoryTool] Failed to process file {file.FullName}: {ex.Message}");
                    }
                }
                
                // Get directories if we haven't hit limit
                if (results.Count < limit)
                {
                    var directories = directoryInfo.GetDirectories("*", searchOption);
                    Debug.Log($"[PollDirectoryTool] Found {directories.Length} directories");
                    
                    foreach (var dir in directories.Take(limit - results.Count))
                    {
                        try
                        {
                            processedCount++;
                            var item = new JObject();
                            
                            item["name"] = dir.Name;
                            item["path"] = dir.FullName;
                            item["is_directory"] = true;
                            
                            if (mode != "name_only")
                            {
                                item["creation_time"] = dir.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
                                item["last_modified"] = dir.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss");
                            }
                            
                            results.Add(item);
                        }
                        catch (Exception ex)
                        {
                            Debug.LogWarning($"[PollDirectoryTool] Failed to process directory {dir.FullName}: {ex.Message}");
                        }
                    }
                }
                
                Debug.Log($"[PollDirectoryTool] File system scan completed with {results.Count} results");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[PollDirectoryTool] File system scan failed: {ex.Message}");
                throw;
            }
            
            return results;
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