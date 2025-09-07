// GetAssetsTool.cs
// v1.01 09/06/2025 10:07
// Asset search and metadata retrieval tool for Unity Mars colonization project
// Query objects and return comprehensive asset data with filtering and metadata options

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
    /// Main implementation of get_assets tool for comprehensive asset search and metadata
    /// </summary>
    public class GetAssetsTool : McpToolBase
    {
        public GetAssetsTool()
        {
            Name = "get_assets";
            Description = "Asset search and metadata retrieval - query objects and return all available data with filtering options";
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

                // Execute immediately - we're already on main thread in Editor context
                try
                {
                    var result = PerformAssetSearch(parameters);
                    tcs.TrySetResult(CreateSuccessResult(result));
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[{GetType().Name}] Asset search failed: {ex.Message}");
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
            
            // All parameters are optional with defaults, but validate types if provided
            if (parameters["limit"] != null)
            {
                if (!int.TryParse(parameters["limit"].ToString(), out int limit) || limit < 1 || limit > 1000)
                    return new ValidationResult(false, "Limit must be an integer between 1 and 1000");
            }

            return new ValidationResult(true);
        }

        private JObject PerformAssetSearch(JObject parameters)
        {
            // Extract parameters with defaults
            var path = parameters["path"]?.ToString() ?? "";
            var assetType = parameters["assetType"]?.ToString() ?? "";
            var searchPattern = parameters["searchPattern"]?.ToString() ?? "";
            var mode = parameters["mode"]?.ToString()?.ToLower() ?? "all";
            var limit = parameters["limit"]?.ToObject<int>() ?? 100;
            var recursive = parameters["recursive"]?.ToObject<bool>() ?? true;

            // Build search filter
            var searchFilter = BuildSearchFilter(assetType, searchPattern);
            var searchFolders = string.IsNullOrEmpty(path) ? null : new[] { path };

            Debug.Log($"[{GetType().Name}] Searching with filter: {searchFilter}, path: {path}, mode: {mode}");

            // Find assets
            var guids = string.IsNullOrEmpty(path) 
                ? AssetDatabase.FindAssets(searchFilter)
                : AssetDatabase.FindAssets(searchFilter, searchFolders);

            var assets = new JArray();
            int processedCount = 0;

            foreach (var guid in guids.Take(limit))
            {
                try
                {
                    var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    
                    // Skip if path filter doesn't match
                    if (!string.IsNullOrEmpty(path) && !assetPath.StartsWith(path, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var assetData = ProcessAsset(guid, assetPath, mode);
                    if (assetData != null)
                    {
                        assets.Add(assetData);
                        processedCount++;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[{GetType().Name}] Error processing asset {guid}: {ex.Message}");
                    continue;
                }
            }

            // Build result based on mode
            return BuildResult(assets, processedCount, guids.Length, searchFilter, mode, parameters);
        }

        private string BuildSearchFilter(string assetType, string searchPattern)
        {
            var filters = new List<string>();
            
            if (!string.IsNullOrEmpty(assetType))
                filters.Add($"t:{assetType}");
            
            if (!string.IsNullOrEmpty(searchPattern))
                filters.Add(searchPattern);

            return filters.Count > 0 ? string.Join(" ", filters) : "";
        }

        private JObject ProcessAsset(string guid, string assetPath, string mode)
        {
            switch (mode)
            {
                case "name_only":
                    return new JObject
                    {
                        ["name"] = Path.GetFileNameWithoutExtension(assetPath),
                        ["path"] = assetPath
                    };

                case "metadata":
                    return GetAssetMetadata(guid, assetPath);

                case "all":
                default:
                    return GetFullAssetData(guid, assetPath);
            }
        }

        private JObject GetAssetMetadata(string guid, string assetPath)
        {
            try
            {
                var fileInfo = new FileInfo(assetPath);
                var assetImporter = AssetImporter.GetAtPath(assetPath);

                return new JObject
                {
                    ["guid"] = guid,
                    ["path"] = assetPath,
                    ["name"] = Path.GetFileNameWithoutExtension(assetPath),
                    ["extension"] = Path.GetExtension(assetPath),
                    ["directory"] = Path.GetDirectoryName(assetPath),
                    ["size"] = fileInfo.Exists ? fileInfo.Length : 0,
                    ["creation_date_time"] = fileInfo.Exists ? fileInfo.CreationTime.ToString("yyyy-MM-dd HH:mm:ss") : null,
                    ["modified_date_time"] = fileInfo.Exists ? fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") : null,
                    ["importer_type"] = assetImporter?.GetType().Name,
                    ["is_main_asset"] = AssetDatabase.IsMainAsset(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath))
                };
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[{GetType().Name}] Error getting metadata for {assetPath}: {ex.Message}");
                return null;
            }
        }

        private JObject GetFullAssetData(string guid, string assetPath)
        {
            try
            {
                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
                if (asset == null) return null;

                var fileInfo = new FileInfo(assetPath);
                var assetImporter = AssetImporter.GetAtPath(assetPath);
                var dependencies = AssetDatabase.GetDependencies(assetPath, false);

                var assetData = new JObject
                {
                    ["guid"] = guid,
                    ["path"] = assetPath,
                    ["name"] = asset.name,
                    ["type"] = asset.GetType().Name,
                    ["full_type"] = asset.GetType().FullName,
                    ["extension"] = Path.GetExtension(assetPath),
                    ["directory"] = Path.GetDirectoryName(assetPath),
                    ["size"] = fileInfo.Exists ? fileInfo.Length : 0,
                    ["creation_date_time"] = fileInfo.Exists ? fileInfo.CreationTime.ToString("yyyy-MM-dd HH:mm:ss") : null,
                    ["modified_date_time"] = fileInfo.Exists ? fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss") : null,
                    ["importer_type"] = assetImporter?.GetType().Name,
                    ["is_main_asset"] = AssetDatabase.IsMainAsset(asset),
                    ["is_sub_asset"] = AssetDatabase.IsSubAsset(asset),
                    ["instance_id"] = asset.GetInstanceID(),
                    ["dependencies_count"] = dependencies.Length
                };

                // Add type-specific information
                AddTypeSpecificData(asset, assetData);

                // Add labels if any
                var labels = AssetDatabase.GetLabels(asset);
                if (labels.Length > 0)
                    assetData["labels"] = new JArray(labels);

                return assetData;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[{GetType().Name}] Error getting full data for {assetPath}: {ex.Message}");
                return null;
            }
        }

        private void AddTypeSpecificData(UnityEngine.Object asset, JObject assetData)
        {
            try
            {
                switch (asset)
                {
                    case MonoScript script:
                        assetData["script_class"] = script.GetClass()?.Name;
                        assetData["script_namespace"] = script.GetClass()?.Namespace;
                        break;

                    case GameObject gameObject:
                        assetData["is_prefab"] = true;
                        assetData["component_count"] = gameObject.GetComponents<Component>().Length;
                        assetData["child_count"] = gameObject.transform.childCount;
                        break;

                    case SceneAsset scene:
                        assetData["is_scene"] = true;
                        assetData["in_build_settings"] = IsSceneInBuildSettings(assetData["path"].ToString());
                        break;

                    case Material material:
                        assetData["shader_name"] = material.shader?.name;
                        break;

                    case Texture texture:
                        assetData["texture_width"] = texture.width;
                        assetData["texture_height"] = texture.height;
                        assetData["texture_format"] = texture.GetType().Name;
                        break;

                    case Mesh mesh:
                        assetData["vertex_count"] = mesh.vertexCount;
                        assetData["triangle_count"] = mesh.triangles.Length / 3;
                        assetData["submesh_count"] = mesh.subMeshCount;
                        break;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[{GetType().Name}] Error adding type-specific data: {ex.Message}");
            }
        }

        private bool IsSceneInBuildSettings(string scenePath)
        {
            try
            {
                var buildScenes = EditorBuildSettings.scenes;
                return buildScenes.Any(scene => scene.path == scenePath && scene.enabled);
            }
            catch
            {
                return false;
            }
        }

        private JObject BuildResult(JArray assets, int processedCount, int totalFound, string searchFilter, string mode, JObject originalParameters)
        {
            var result = new JObject
            {
                ["search_info"] = new JObject
                {
                    ["filter"] = searchFilter,
                    ["mode"] = mode,
                    ["total_found"] = totalFound,
                    ["processed_count"] = processedCount,
                    ["parameters"] = originalParameters
                },
                ["assets"] = assets,
                ["summary"] = new JObject
                {
                    ["count"] = assets.Count,
                    ["search_mode"] = mode,
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                }
            };

            // Add type breakdown for 'all' mode
            if (mode == "all" && assets.Count > 0)
            {
                var typeBreakdown = new JObject();
                foreach (var asset in assets)
                {
                    var type = asset["type"]?.ToString() ?? "Unknown";
                    typeBreakdown[type] = (typeBreakdown[type]?.ToObject<int>() ?? 0) + 1;
                }
                result["type_breakdown"] = typeBreakdown;
            }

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