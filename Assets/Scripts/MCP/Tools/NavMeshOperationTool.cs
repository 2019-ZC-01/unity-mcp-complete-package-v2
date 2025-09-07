// NavMeshOperationTool.cs
// v1.00 09/02/2025 14:30
// Generate and update NavMesh for AI pathfinding on Mars terrain
// Enables astronaut navigation on 2km x 2km Mars colonization game terrain

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of navmesh_operation tool for Mars terrain AI pathfinding
    /// </summary>
    public class NavMeshOperationTool : McpToolBase
    {
        public NavMeshOperationTool()
        {
            Name = "navmesh_operation";
            Description = "Generate and update NavMesh for AI pathfinding on Mars terrain - enables astronaut navigation on 2km x 2km Mars colonization terrain";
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

                // Execute on main thread for Unity NavMesh operations
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformNavMeshOperation(parameters);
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
            
            var action = parameters["action"]?.ToString();
            if (string.IsNullOrEmpty(action))
                return new ValidationResult(false, "action parameter is required");

            var validActions = new[] { "bake", "update", "clear", "analyze" };
            if (!Array.Exists(validActions, a => a.Equals(action, StringComparison.OrdinalIgnoreCase)))
                return new ValidationResult(false, $"Invalid action '{action}'. Valid actions: {string.Join(", ", validActions)}");

            var areaType = parameters["areaType"]?.ToString();
            if (!string.IsNullOrEmpty(areaType))
            {
                var validAreaTypes = new[] { "walkable", "obstacles", "not_walkable" };
                if (!Array.Exists(validAreaTypes, a => a.Equals(areaType, StringComparison.OrdinalIgnoreCase)))
                    return new ValidationResult(false, $"Invalid areaType '{areaType}'. Valid types: {string.Join(", ", validAreaTypes)}");
            }

            // Validate agentSettings if provided
            var agentSettings = parameters["agentSettings"];
            if (agentSettings != null && agentSettings.Type == JTokenType.Object)
            {
                var agentObj = agentSettings as JObject;
                
                // Validate numeric ranges for Mars terrain
                if (agentObj["agentRadius"] != null)
                {
                    var radius = agentObj["agentRadius"].Value<float>();
                    if (radius <= 0 || radius > 5f)
                        return new ValidationResult(false, "agentRadius must be between 0 and 5 meters");
                }
                
                if (agentObj["agentHeight"] != null)
                {
                    var height = agentObj["agentHeight"].Value<float>();
                    if (height <= 0 || height > 10f)
                        return new ValidationResult(false, "agentHeight must be between 0 and 10 meters");
                }
                
                if (agentObj["maxSlope"] != null)
                {
                    var slope = agentObj["maxSlope"].Value<float>();
                    if (slope < 0 || slope > 90f)
                        return new ValidationResult(false, "maxSlope must be between 0 and 90 degrees");
                }
            }
            
            return new ValidationResult(true);
        }

        private JObject PerformNavMeshOperation(JObject parameters)
        {
            var action = parameters["action"].ToString().ToLower();
            var areaType = parameters["areaType"]?.ToString() ?? "walkable";
            var agentSettings = parameters["agentSettings"];
            
            Debug.Log($"[{GetType().Name}] Performing NavMesh operation: {action}");

            return action switch
            {
                "bake" => BakeNavMesh(agentSettings, areaType),
                "update" => UpdateNavMesh(agentSettings, areaType),
                "clear" => ClearNavMesh(),
                "analyze" => AnalyzeNavMesh(),
                _ => throw new ArgumentException($"Unsupported action: {action}")
            };
        }

        private JObject BakeNavMesh(JToken agentSettings, string areaType)
        {
            try
            {
                Debug.Log("[NavMeshOperationTool] Starting NavMesh bake operation for Mars terrain");
                
                // Configure build settings for Mars astronaut navigation
                NavMeshBuildSettings buildSettings = NavMesh.GetSettingsByID(0);
                
                if (agentSettings != null && agentSettings.Type == JTokenType.Object)
                {
                    var settings = agentSettings as JObject;
                    buildSettings.agentRadius = settings["agentRadius"]?.Value<float>() ?? 0.5f;
                    buildSettings.agentHeight = settings["agentHeight"]?.Value<float>() ?? 1.8f;
                    buildSettings.agentSlope = settings["maxSlope"]?.Value<float>() ?? 25f;
                    buildSettings.agentClimb = settings["stepHeight"]?.Value<float>() ?? 0.3f;
                }
                else
                {
                    // Mars-specific defaults for astronaut navigation
                    buildSettings.agentRadius = 0.5f;    // Astronaut suit width
                    buildSettings.agentHeight = 1.8f;    // Astronaut height
                    buildSettings.agentSlope = 25f;      // Mars terrain slopes
                    buildSettings.agentClimb = 0.3f;     // Step height capability
                }
                
                // Get all static renderers for NavMesh sources
                var sources = new List<NavMeshBuildSource>();
                var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                
                foreach (var renderer in renderers)
                {
                    if (renderer.gameObject.isStatic && renderer.enabled)
                    {
                        var meshFilter = renderer.GetComponent<MeshFilter>();
                        if (meshFilter != null && meshFilter.sharedMesh != null)
                        {
                            var source = new NavMeshBuildSource
                            {
                                shape = NavMeshBuildSourceShape.Mesh,
                                sourceObject = meshFilter.sharedMesh,
                                transform = renderer.transform.localToWorldMatrix,
                                area = GetAreaFromType(areaType)
                            };
                            sources.Add(source);
                        }
                    }
                }
                
                // Calculate bounds - prioritize terrain for Mars surface
                Bounds bounds = CalculateNavMeshBounds();
                
                Debug.Log($"[NavMeshOperationTool] Building NavMesh with {sources.Count} sources, bounds: {bounds}");

                // Bake NavMesh
                var navMeshData = NavMeshBuilder.BuildNavMeshData(buildSettings, sources, bounds, Vector3.zero, Quaternion.identity);
                
                if (navMeshData != null)
                {
                    NavMesh.RemoveAllNavMeshData();
                    NavMesh.AddNavMeshData(navMeshData);
                    
                    Debug.Log("[NavMeshOperationTool] NavMesh bake completed successfully");
                    
                    return new JObject
                    {
                        ["operation"] = "bake",
                        ["status"] = "success",
                        ["sourcesCount"] = sources.Count,
                        ["bounds"] = $"{bounds.size.x:F1}x{bounds.size.y:F1}x{bounds.size.z:F1}",
                        ["agentSettings"] = new JObject
                        {
                            ["agentRadius"] = buildSettings.agentRadius,
                            ["agentHeight"] = buildSettings.agentHeight,
                            ["maxSlope"] = buildSettings.agentSlope,
                            ["stepHeight"] = buildSettings.agentClimb
                        },
                        ["areaType"] = areaType,
                        ["message"] = $"NavMesh baked successfully for Mars terrain with {sources.Count} sources"
                    };
                }
                else
                {
                    throw new Exception("Failed to build NavMesh data - check terrain setup and static objects");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NavMeshOperationTool] Bake error: {ex.Message}");
                throw new Exception($"NavMesh bake failed: {ex.Message}");
            }
        }
        
        private JObject UpdateNavMesh(JToken agentSettings, string areaType)
        {
            try
            {
                Debug.Log("[NavMeshOperationTool] Updating NavMesh (clear and rebake)");
                
                // For update, we clear and rebake with new settings
                ClearNavMesh();
                var result = BakeNavMesh(agentSettings, areaType);
                
                // Update the operation type
                result["operation"] = "update";
                result["message"] = "NavMesh updated successfully (cleared and rebaked)";
                
                return result;
            }
            catch (Exception ex)
            {
                throw new Exception($"NavMesh update failed: {ex.Message}");
            }
        }
        
        private JObject ClearNavMesh()
        {
            try
            {
                NavMesh.RemoveAllNavMeshData();
                
                Debug.Log("[NavMeshOperationTool] NavMesh cleared successfully");
                
                return new JObject
                {
                    ["operation"] = "clear",
                    ["status"] = "success",
                    ["message"] = "NavMesh cleared successfully",
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NavMeshOperationTool] Clear error: {ex.Message}");
                throw new Exception($"NavMesh clear failed: {ex.Message}");
            }
        }
        
        private JObject AnalyzeNavMesh()
        {
            try
            {
                // Analyze current NavMesh state
                var triangulation = NavMesh.CalculateTriangulation();
                var areas = NavMesh.GetAreaNames();
                
                var hasNavMesh = triangulation.vertices.Length > 0;
                var triangleCount = triangulation.indices.Length / 3;
                
                Debug.Log($"[NavMeshOperationTool] NavMesh analysis: {triangleCount} triangles, {triangulation.vertices.Length} vertices");
                
                return new JObject
                {
                    ["operation"] = "analyze",
                    ["status"] = "success",
                    ["hasNavMesh"] = hasNavMesh,
                    ["triangles"] = triangleCount,
                    ["vertices"] = triangulation.vertices.Length,
                    ["areas"] = new JArray(areas),
                    ["coverage"] = hasNavMesh ? "NavMesh data present" : "No NavMesh data found",
                    ["message"] = $"NavMesh analysis completed: {triangleCount} triangles, {triangulation.vertices.Length} vertices"
                };
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NavMeshOperationTool] Analysis error: {ex.Message}");
                throw new Exception($"NavMesh analysis failed: {ex.Message}");
            }
        }

        private Bounds CalculateNavMeshBounds()
        {
            // Try to find terrain first (Mars surface)
            Terrain terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            
            if (terrain != null)
            {
                var bounds = terrain.terrainData.bounds;
                bounds.center = terrain.transform.position + bounds.center;
                Debug.Log($"[NavMeshOperationTool] Using terrain bounds: {bounds}");
                return bounds;
            }
            
            // Fallback: calculate from all renderers
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            if (renderers.Length > 0)
            {
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers)
                {
                    if (renderer.gameObject.isStatic)
                    {
                        bounds.Encapsulate(renderer.bounds);
                    }
                }
                Debug.Log($"[NavMeshOperationTool] Using calculated bounds from renderers: {bounds}");
                return bounds;
            }
            
            // Final fallback: Mars terrain default (2km x 2km)
            var defaultBounds = new Bounds(Vector3.zero, new Vector3(2000f, 200f, 2000f));
            Debug.Log($"[NavMeshOperationTool] Using default Mars bounds: {defaultBounds}");
            return defaultBounds;
        }

        private int GetAreaFromType(string areaType)
        {
            return areaType.ToLower() switch
            {
                "walkable" => 0,
                "obstacles" => 1,
                "not_walkable" => 2,
                _ => 0
            };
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