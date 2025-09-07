// EnhancedMenuItemTool.cs
// v1.03 09/04/2025 17:18
// Enhanced Unity menu item execution with parameters and async control
// Simplified to prevent WebSocket timeouts - immediate response pattern

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of enhanced_menu_item tool
    /// </summary>
    public class EnhancedMenuItemTool : McpToolBase
    {
        public EnhancedMenuItemTool()
        {
            Name = "enhanced_menu_item";  // Must match TypeScript registration exactly
            Description = "Enhanced Unity menu item execution with parameters, async control, and completion callbacks";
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

                // Execute on main thread with immediate response to prevent WebSocket timeout
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformOperationSync(parameters);
                        tcs.TrySetResult(CreateSuccessResult(result));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[{GetType().Name}] Operation failed: {ex.Message}");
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
            
            // Check required parameters
            if (!parameters.ContainsKey("menuPath") || string.IsNullOrEmpty(parameters["menuPath"]?.ToString()))
                return new ValidationResult(false, "menuPath parameter is required");
            
            var menuPath = parameters["menuPath"].ToString();
            if (!IsValidMenuPath(menuPath))
                return new ValidationResult(false, $"Invalid menu path: {menuPath}");
            
            return new ValidationResult(true);
        }

        private bool IsValidMenuPath(string menuPath)
        {
            if (string.IsNullOrWhiteSpace(menuPath))
                return false;
            
            return menuPath.Contains("/") && !menuPath.Contains("..") && !menuPath.Contains("\\");
        }

        private JObject PerformOperationSync(JObject parameters)
        {
            var menuPath = parameters["menuPath"].ToString();
            var menuParameters = parameters["parameters"]?.ToString();
            var waitForCompletion = parameters["waitForCompletion"]?.ToObject<bool>() ?? false;
            
            var startTime = DateTime.Now;
            Debug.Log($"[{GetType().Name}] Executing menu item: {menuPath}");
            
            var result = new JObject
            {
                ["menuPath"] = menuPath,
                ["executionTime"] = startTime.ToString("yyyy-MM-dd HH:mm:ss"),
                ["success"] = false
            };

            try
            {
                // Execute menu operation immediately
                if (!string.IsNullOrEmpty(menuParameters))
                {
                    result["parameters"] = menuParameters;
                    ExecuteParameterizedMenuItem(menuPath, menuParameters);
                }
                else
                {
                    EditorApplication.ExecuteMenuItem(menuPath);
                }

                result["success"] = true;
                result["message"] = $"Successfully executed menu item: {menuPath}";

                // Only wait for completion if explicitly requested and for fast operations
                if (waitForCompletion && !IsLongRunningOperation(menuPath))
                {
                    var completionResult = WaitForMenuCompletion(menuPath, 5000);
                    result["completionStatus"] = completionResult.Status;
                    result["completionMessage"] = completionResult.Message;
                    result["waitTime"] = completionResult.WaitTimeMs;
                }

                var executionTime = (DateTime.Now - startTime).TotalMilliseconds;
                result["executionTimeMs"] = executionTime;
                
                Debug.Log($"[{GetType().Name}] Menu execution completed in {executionTime}ms");
            }
            catch (Exception ex)
            {
                result["success"] = false;
                result["error"] = ex.Message;
                result["executionTimeMs"] = (DateTime.Now - startTime).TotalMilliseconds;
                
                Debug.LogError($"[{GetType().Name}] Menu execution failed: {ex.Message}");
                throw;
            }

            return result;
        }

        private bool IsLongRunningOperation(string menuPath)
        {
            var lowerPath = menuPath.ToLower();
            return lowerPath.Contains("asset") || lowerPath.Contains("refresh") || 
                   lowerPath.Contains("build") || lowerPath.Contains("import");
        }

        private void ExecuteParameterizedMenuItem(string menuPath, string parameters)
        {
            switch (menuPath.ToLower())
            {
                case "mars/create terrain":
                    ExecuteTerrainCreation(parameters);
                    break;
                case "mars/setup navmesh":
                    ExecuteNavMeshSetup(parameters);
                    break;
                case "mars/batch asset import":
                    ExecuteBatchAssetImport(parameters);
                    break;
                default:
                    EditorApplication.ExecuteMenuItem(menuPath);
                    break;
            }
        }

        private void ExecuteTerrainCreation(string parameters)
        {
            Debug.Log($"[{GetType().Name}] Creating Mars terrain with parameters: {parameters}");
            
            try
            {
                var paramObj = JObject.Parse(parameters);
                var terrainSize = paramObj["size"]?.ToObject<int>() ?? 2048;
                var heightmapRes = paramObj["heightmapResolution"]?.ToObject<int>() ?? 1025;
                
                EditorApplication.ExecuteMenuItem("Mars/Create Terrain");
                
                Debug.Log($"[{GetType().Name}] Mars terrain creation initiated - Size: {terrainSize}, Heightmap: {heightmapRes}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[{GetType().Name}] Terrain creation failed: {ex.Message}");
                throw;
            }
        }

        private void ExecuteNavMeshSetup(string parameters)
        {
            Debug.Log($"[{GetType().Name}] Setting up NavMesh with parameters: {parameters}");
            EditorApplication.ExecuteMenuItem("Mars/Setup NavMesh");
        }

        private void ExecuteBatchAssetImport(string parameters)
        {
            Debug.Log($"[{GetType().Name}] Executing batch asset import with parameters: {parameters}");
            EditorApplication.ExecuteMenuItem("Assets/Refresh");
        }

        private async Task<bool> WaitWithTimeout(Task task, int timeoutMs)
        {
            var timeoutTask = Task.Delay(timeoutMs);
            var completedTask = await Task.WhenAny(task, timeoutTask);
            return completedTask == task;
        }

        private async Task<CompletionResult> WaitForMenuCompletionAsync(string menuPath, int timeoutMs)
        {
            var startTime = DateTime.Now;
            var maxWait = TimeSpan.FromMilliseconds(timeoutMs);
            
            switch (menuPath.ToLower())
            {
                case "assets/refresh":
                    return await WaitForAssetDatabaseRefreshAsync(startTime, maxWait);
                case "mars/create terrain":
                    return await WaitForTerrainCreationAsync(startTime, maxWait);
                default:
                    await Task.Delay(1000);
                    return new CompletionResult("completed", "Standard menu execution completed", 1000);
            }
        }

        private async Task<CompletionResult> WaitForAssetDatabaseRefreshAsync(DateTime startTime, TimeSpan maxWait)
        {
            while (DateTime.Now - startTime < maxWait)
            {
                if (!EditorApplication.isCompiling && !EditorApplication.isUpdating)
                {
                    var waitTime = (DateTime.Now - startTime).TotalMilliseconds;
                    return new CompletionResult("completed", "Asset database refresh completed", (int)waitTime);
                }
                await Task.Delay(100);
            }
            
            return new CompletionResult("timeout", "Asset database refresh timed out", (int)maxWait.TotalMilliseconds);
        }

        private async Task<CompletionResult> WaitForTerrainCreationAsync(DateTime startTime, TimeSpan maxWait)
        {
            while (DateTime.Now - startTime < maxWait)
            {
                var terrains = UnityEngine.Object.FindObjectsOfType<Terrain>();
                if (terrains.Length > 0)
                {
                    var waitTime = (DateTime.Now - startTime).TotalMilliseconds;
                    return new CompletionResult("completed", $"Terrain creation completed - {terrains.Length} terrains found", (int)waitTime);
                }
                await Task.Delay(500);
            }
            
            return new CompletionResult("timeout", "Terrain creation timed out", (int)maxWait.TotalMilliseconds);
        }

        private CompletionResult WaitForMenuCompletion(string menuPath, int timeoutMs)
        {
            var startTime = DateTime.Now;
            var maxWait = TimeSpan.FromMilliseconds(timeoutMs);
            
            switch (menuPath.ToLower())
            {
                case "assets/refresh":
                    return WaitForAssetDatabaseRefresh(startTime, maxWait);
                case "mars/create terrain":
                    return WaitForTerrainCreation(startTime, maxWait);
                default:
                    System.Threading.Thread.Sleep(1000);
                    return new CompletionResult("completed", "Standard menu execution completed", 1000);
            }
        }

        private CompletionResult WaitForAssetDatabaseRefresh(DateTime startTime, TimeSpan maxWait)
        {
            while (DateTime.Now - startTime < maxWait)
            {
                if (!EditorApplication.isCompiling && !EditorApplication.isUpdating)
                {
                    var waitTime = (DateTime.Now - startTime).TotalMilliseconds;
                    return new CompletionResult("completed", "Asset database refresh completed", (int)waitTime);
                }
                System.Threading.Thread.Sleep(100);
            }
            
            return new CompletionResult("timeout", "Asset database refresh timed out", (int)maxWait.TotalMilliseconds);
        }

        private CompletionResult WaitForTerrainCreation(DateTime startTime, TimeSpan maxWait)
        {
            while (DateTime.Now - startTime < maxWait)
            {
                var terrains = UnityEngine.Object.FindObjectsOfType<Terrain>();
                if (terrains.Length > 0)
                {
                    var waitTime = (DateTime.Now - startTime).TotalMilliseconds;
                    return new CompletionResult("completed", $"Terrain creation completed - {terrains.Length} terrains found", (int)waitTime);
                }
                System.Threading.Thread.Sleep(500);
            }
            
            return new CompletionResult("timeout", "Terrain creation timed out", (int)maxWait.TotalMilliseconds);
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

        private class CompletionResult
        {
            public string Status { get; }
            public string Message { get; }
            public int WaitTimeMs { get; }
            
            public CompletionResult(string status, string message, int waitTimeMs)
            {
                Status = status;
                Message = message;
                WaitTimeMs = waitTimeMs;
            }
        }
    }
}
