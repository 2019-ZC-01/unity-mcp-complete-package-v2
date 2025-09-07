// SceneManagementTool.cs
// v1.00 09/02/2025 19:45
// Save, load, and manage Unity scene states for Mars colonization missions
// Persist Level 1 progress, reload mission states, and handle multi-scene management

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using System.IO;
using System.Collections.Generic;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of scene_management tool for Mars mission state persistence
    /// </summary>
    public class SceneManagementTool : McpToolBase
    {
        public SceneManagementTool()
        {
            Name = "scene_management";
            Description = "Save, load, and manage Unity scene states - persist Level 1 progress, reload mission states, handle multi-scene management";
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

                // Execute on main thread for Unity scene operations
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformSceneOperation(parameters);
                        tcs.TrySetResult(CreateSuccessResult(result));
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[{GetType().Name}] Scene operation failed: {ex.Message}");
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

            // Validate action parameter
            var action = parameters["action"]?.ToString();
            if (string.IsNullOrEmpty(action))
                return new ValidationResult(false, "Action parameter is required");

            var validActions = new[] { "save", "load", "create_new", "list", "backup", "restore" };
            if (Array.IndexOf(validActions, action.ToLower()) == -1)
                return new ValidationResult(false, $"Invalid action '{action}'. Valid actions: {string.Join(", ", validActions)}");

            // Validate scenePath for actions that need it
            if (action.ToLower() != "list")
            {
                var scenePath = parameters["scenePath"]?.ToString();
                if (string.IsNullOrEmpty(scenePath))
                    return new ValidationResult(false, "scenePath parameter is required for this action");
            }

            return new ValidationResult(true);
        }

        private JObject PerformSceneOperation(JObject parameters)
        {
            var action = parameters["action"].ToString().ToLower();
            var scenePath = parameters["scenePath"]?.ToString();
            var additiveLoad = parameters["additiveLoad"]?.ToObject<bool>() ?? false;

            switch (action)
            {
                case "save":
                    return SaveScene(scenePath);
                
                case "load":
                    return LoadScene(scenePath, additiveLoad);
                
                case "create_new":
                    return CreateNewScene(scenePath);
                
                case "list":
                    return ListScenes();
                
                case "backup":
                    return BackupScene(scenePath);
                
                case "restore":
                    return RestoreScene(scenePath);
                
                default:
                    throw new ArgumentException($"Unknown action: {action}");
            }
        }

        private JObject SaveScene(string scenePath)
        {
            try
            {
                // Ensure .unity extension
                if (!scenePath.EndsWith(".unity"))
                    scenePath += ".unity";

                // Ensure Assets/ prefix for project scenes
                if (!scenePath.StartsWith("Assets/"))
                    scenePath = "Assets/Scenes/" + scenePath;

                // Create directory if it doesn't exist
                var directory = Path.GetDirectoryName(scenePath);
                if (!AssetDatabase.IsValidFolder(directory))
                {
                    var folders = directory.Split('/');
                    var currentPath = folders[0]; // "Assets"
                    
                    for (int i = 1; i < folders.Length; i++)
                    {
                        var nextPath = currentPath + "/" + folders[i];
                        if (!AssetDatabase.IsValidFolder(nextPath))
                        {
                            AssetDatabase.CreateFolder(currentPath, folders[i]);
                        }
                        currentPath = nextPath;
                    }
                }

                // Save current scene
                var currentScene = EditorSceneManager.GetActiveScene();
                bool saved;

                if (currentScene.path == scenePath)
                {
                    // Save current scene in place
                    saved = EditorSceneManager.SaveScene(currentScene);
                }
                else
                {
                    // Save as new scene
                    saved = EditorSceneManager.SaveScene(currentScene, scenePath);
                }

                if (saved)
                {
                    AssetDatabase.Refresh();
                    return new JObject
                    {
                        ["action"] = "save",
                        ["scenePath"] = scenePath,
                        ["status"] = "success",
                        ["message"] = $"Scene saved successfully to {scenePath}",
                        ["currentScene"] = currentScene.name,
                        ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    };
                }
                else
                {
                    throw new Exception("Failed to save scene - Unity reported save failure");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Save scene failed: {ex.Message}");
            }
        }

        private JObject LoadScene(string scenePath, bool additiveLoad)
        {
            try
            {
                // Ensure .unity extension
                if (!scenePath.EndsWith(".unity"))
                    scenePath += ".unity";

                // Ensure Assets/ prefix for project scenes
                if (!scenePath.StartsWith("Assets/"))
                    scenePath = "Assets/Scenes/" + scenePath;

                // Check if scene exists
                if (!File.Exists(scenePath))
                {
                    throw new Exception($"Scene file not found: {scenePath}");
                }

                // Load scene
                var openSceneMode = additiveLoad ? OpenSceneMode.Additive : OpenSceneMode.Single;
                var scene = EditorSceneManager.OpenScene(scenePath, openSceneMode);

                return new JObject
                {
                    ["action"] = "load",
                    ["scenePath"] = scenePath,
                    ["status"] = "success",
                    ["message"] = $"Scene loaded successfully: {scene.name}",
                    ["sceneName"] = scene.name,
                    ["additiveLoad"] = additiveLoad,
                    ["gameObjectCount"] = scene.rootCount,
                    ["isLoaded"] = scene.isLoaded,
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Load scene failed: {ex.Message}");
            }
        }

        private JObject CreateNewScene(string scenePath)
        {
            try
            {
                // Ensure .unity extension
                if (!scenePath.EndsWith(".unity"))
                    scenePath += ".unity";

                // Ensure Assets/ prefix for project scenes
                if (!scenePath.StartsWith("Assets/"))
                    scenePath = "Assets/Scenes/" + scenePath;

                // Create new scene
                var newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                
                // Save the new scene
                var saved = EditorSceneManager.SaveScene(newScene, scenePath);

                if (saved)
                {
                    AssetDatabase.Refresh();
                    return new JObject
                    {
                        ["action"] = "create_new",
                        ["scenePath"] = scenePath,
                        ["status"] = "success",
                        ["message"] = $"New scene created and saved: {scenePath}",
                        ["sceneName"] = newScene.name,
                        ["gameObjectCount"] = newScene.rootCount,
                        ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                    };
                }
                else
                {
                    throw new Exception("Failed to save new scene");
                }
            }
            catch (Exception ex)
            {
                throw new Exception($"Create new scene failed: {ex.Message}");
            }
        }

        private JObject ListScenes()
        {
            try
            {
                var sceneList = new JArray();

                // Find all scene files in Assets folder
                var sceneGuids = AssetDatabase.FindAssets("t:Scene");
                
                foreach (var guid in sceneGuids)
                {
                    var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                    var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(assetPath);
                    
                    if (sceneAsset != null)
                    {
                        var sceneInfo = new JObject
                        {
                            ["name"] = sceneAsset.name,
                            ["path"] = assetPath,
                            ["guid"] = guid,
                            ["isInBuildSettings"] = IsSceneInBuildSettings(assetPath),
                            ["fileSize"] = new FileInfo(assetPath).Length
                        };
                        
                        sceneList.Add(sceneInfo);
                    }
                }

                // Current scene info
                var currentScene = EditorSceneManager.GetActiveScene();
                var currentSceneInfo = new JObject
                {
                    ["name"] = currentScene.name,
                    ["path"] = currentScene.path,
                    ["isLoaded"] = currentScene.isLoaded,
                    ["isDirty"] = currentScene.isDirty,
                    ["rootCount"] = currentScene.rootCount
                };

                return new JObject
                {
                    ["action"] = "list",
                    ["status"] = "success",
                    ["message"] = $"Found {sceneList.Count} scenes in project",
                    ["currentScene"] = currentSceneInfo,
                    ["scenes"] = sceneList,
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"List scenes failed: {ex.Message}");
            }
        }

        private JObject BackupScene(string scenePath)
        {
            try
            {
                // Ensure .unity extension
                if (!scenePath.EndsWith(".unity"))
                    scenePath += ".unity";

                // Ensure Assets/ prefix
                if (!scenePath.StartsWith("Assets/"))
                    scenePath = "Assets/Scenes/" + scenePath;

                if (!File.Exists(scenePath))
                {
                    throw new Exception($"Scene file not found: {scenePath}");
                }

                // Create backup path
                var backupPath = scenePath.Replace(".unity", $"_backup_{DateTime.Now:yyyyMMdd_HHmmss}.unity");
                
                // Copy file
                AssetDatabase.CopyAsset(scenePath, backupPath);
                AssetDatabase.Refresh();

                return new JObject
                {
                    ["action"] = "backup",
                    ["originalPath"] = scenePath,
                    ["backupPath"] = backupPath,
                    ["status"] = "success",
                    ["message"] = $"Scene backed up successfully",
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Backup scene failed: {ex.Message}");
            }
        }

        private JObject RestoreScene(string backupPath)
        {
            try
            {
                if (!File.Exists(backupPath))
                {
                    throw new Exception($"Backup file not found: {backupPath}");
                }

                // Determine original path (remove backup suffix)
                var originalPath = backupPath;
                if (backupPath.Contains("_backup_"))
                {
                    originalPath = backupPath.Substring(0, backupPath.IndexOf("_backup_")) + ".unity";
                }

                // Copy backup to original location
                AssetDatabase.CopyAsset(backupPath, originalPath);
                AssetDatabase.Refresh();

                return new JObject
                {
                    ["action"] = "restore",
                    ["backupPath"] = backupPath,
                    ["restoredPath"] = originalPath,
                    ["status"] = "success",
                    ["message"] = $"Scene restored from backup successfully",
                    ["timestamp"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"Restore scene failed: {ex.Message}");
            }
        }

        private bool IsSceneInBuildSettings(string scenePath)
        {
            var buildScenes = EditorBuildSettings.scenes;
            foreach (var buildScene in buildScenes)
            {
                if (buildScene.path == scenePath)
                    return buildScene.enabled;
            }
            return false;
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