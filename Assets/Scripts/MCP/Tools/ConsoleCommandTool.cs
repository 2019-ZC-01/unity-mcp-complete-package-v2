// ConsoleCommandTool.cs
// v1.02 09/04/2025 18:35
// Execute Unity console commands and debug operations for Mars game diagnostics
// Simplified immediate execution version with proper async handling

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using UnityEngine.Profiling;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of console_command tool
    /// </summary>
    public class ConsoleCommandTool : McpToolBase
    {
        public ConsoleCommandTool()
        {
            Name = "console_command";  // Must match TypeScript registration exactly
            Description = "Execute Unity console commands and debug operations - advanced debugging, performance monitoring, system diagnostics";
            IsAsync = true;  // Always true for safety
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

                // Execute immediately on current thread since Unity Editor APIs are thread-safe
                var result = PerformOperation(parameters);
                Debug.Log($"[{GetType().Name}] Operation completed successfully");
                tcs.TrySetResult(CreateSuccessResult(result));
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
            
            var command = parameters["command"]?.ToString();
            if (string.IsNullOrEmpty(command))
                return new ValidationResult(false, "Command parameter is required");
            
            return new ValidationResult(true);
        }

        private JObject PerformOperation(JObject parameters)
        {
            var command = parameters["command"].ToString();
            var commandParameters = parameters["parameters"]?.ToString();
            var captureOutput = parameters["captureOutput"]?.ToObject<bool>() ?? false;
            
            var result = new JObject();
            
            switch (command.ToLowerInvariant())
            {
                case "debug.log":
                    var message = commandParameters ?? "Console command test message";
                    Debug.Log(message);
                    result["output"] = $"Logged: {message}";
                    break;
                    
                case "debug.logwarning":
                    var warning = commandParameters ?? "Console command test warning";
                    Debug.LogWarning(warning);
                    result["output"] = $"Warning logged: {warning}";
                    break;
                    
                case "debug.logerror":
                    var error = commandParameters ?? "Console command test error";
                    Debug.LogError(error);
                    result["output"] = $"Error logged: {error}";
                    break;
                    
                case "application.version":
                    result["output"] = Application.version;
                    result["unity_version"] = Application.unityVersion;
                    result["platform"] = Application.platform.ToString();
                    break;
                    
                case "profiler.gettotalreservedmemory":
                    result["output"] = Profiler.GetTotalReservedMemory();
                    result["unit"] = "bytes";
                    break;
                    
                case "profiler.gettotalusedmemory":
                    result["output"] = Profiler.GetTotalAllocatedMemory();
                    result["unit"] = "bytes";
                    break;
                    
                case "performance.summary":
                    result["memory_reserved"] = Profiler.GetTotalReservedMemory();
                    result["memory_used"] = Profiler.GetTotalAllocatedMemory();
                    result["unity_version"] = Application.unityVersion;
                    result["platform"] = Application.platform.ToString();
                    result["runtime"] = Time.realtimeSinceStartup;
                    break;
                    
                case "gc.collect":
                    GC.Collect();
                    result["output"] = "Garbage collection forced";
                    break;
                    
                case "systeminfo.operatingsystem":
                    result["output"] = SystemInfo.operatingSystem;
                    break;
                    
                case "systeminfo.processortype":
                    result["output"] = SystemInfo.processorType;
                    break;
                    
                case "systeminfo.graphicsdevicename":
                    result["output"] = SystemInfo.graphicsDeviceName;
                    break;
                    
                case "systeminfo.systemmemorysize":
                    result["output"] = SystemInfo.systemMemorySize;
                    result["unit"] = "MB";
                    break;
                    
                case "assetdatabase.refresh":
                    AssetDatabase.Refresh();
                    result["output"] = "Asset database refreshed";
                    break;
                    
                case "editorapplication.iscompiling":
                    result["output"] = EditorApplication.isCompiling;
                    break;
                    
                case "editorapplication.isplaying":
                    result["output"] = EditorApplication.isPlaying;
                    break;
                    
                case "time.realtimesincestartup":
                    result["output"] = Time.realtimeSinceStartup;
                    result["unit"] = "seconds";
                    break;
                    
                case "mars.game.status":
                    result["unity_version"] = Application.unityVersion;
                    result["platform"] = Application.platform.ToString();
                    result["scene"] = SceneManager.GetActiveScene().name;
                    result["memory_reserved"] = Profiler.GetTotalReservedMemory();
                    result["memory_used"] = Profiler.GetTotalAllocatedMemory();
                    result["runtime"] = Time.realtimeSinceStartup;
                    result["is_compiling"] = EditorApplication.isCompiling;
                    result["is_playing"] = EditorApplication.isPlaying;
                    result["output"] = "Mars colonization game status retrieved";
                    break;
                    
                default:
                    return new JObject
                    {
                        ["error"] = $"Unknown command: {command}",
                        ["available_commands"] = new JArray(
                            "debug.log", "debug.logwarning", "debug.logerror",
                            "application.version", "profiler.gettotalreservedmemory", 
                            "profiler.gettotalusedmemory", "performance.summary", "gc.collect",
                            "systeminfo.operatingsystem", "systeminfo.processortype", 
                            "systeminfo.graphicsdevicename", "systeminfo.systemmemorysize",
                            "assetdatabase.refresh", "editorapplication.iscompiling", 
                            "editorapplication.isplaying", "time.realtimesincestartup", 
                            "mars.game.status"
                        )
                    };
            }
            
            result["command"] = command;
            return result;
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
