// TriggerAnimationTool.cs
// v1.01 09/04/2025 01:15
// Control Unity Animator states and transitions for astronaut task animations
// Triggers animation states, sets parameters, and manages character animations

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using System.Collections.Generic;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of trigger_animation tool
    /// </summary>
    public class TriggerAnimationTool : McpToolBase
    {
        public TriggerAnimationTool()
        {
            Name = "trigger_animation";  // Must match TypeScript registration exactly
            Description = "Control Unity Animator states and transitions for astronaut task execution";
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

                // Execute on main thread for Unity operations
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformOperation(parameters);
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
            
            // Check for required animatorObject parameter
            var animatorObject = parameters["animatorObject"]?.ToString();
            if (string.IsNullOrEmpty(animatorObject))
                return new ValidationResult(false, "Parameter 'animatorObject' is required");
            
            return new ValidationResult(true);
        }

        private JObject PerformOperation(JObject parameters)
        {
            var animatorObjectName = parameters["animatorObject"].ToString();
            var triggerName = parameters["triggerName"]?.ToString();
            var stateName = parameters["stateName"]?.ToString();
            var animParams = parameters["parameters"] as JObject;
            
            // Find the GameObject - Unity 6.0 compatible method
            GameObject targetObject = null;
            var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            
            foreach (var obj in allObjects)
            {
                if (obj.name == animatorObjectName)
                {
                    targetObject = obj;
                    break;
                }
            }
            
            if (targetObject == null)
            {
                throw new ArgumentException($"GameObject '{animatorObjectName}' not found in scene");
            }
            
            // Get Animator component
            var animator = targetObject.GetComponent<Animator>();
            if (animator == null)
            {
                throw new ArgumentException($"GameObject '{animatorObjectName}' does not have an Animator component");
            }
            
            var actionsPerformed = new List<string>();
            
            // Set animator parameters if provided
            if (animParams != null && animParams.Count > 0)
            {
                foreach (var param in animParams)
                {
                    var paramName = param.Key;
                    var paramValue = param.Value;
                    
                    // Find parameter type in animator
                    bool found = false;
                    for (int i = 0; i < animator.parameterCount; i++)
                    {
                        if (animator.parameters[i].name == paramName)
                        {
                            found = true;
                            var paramType = animator.parameters[i].type;
                            
                            switch (paramType)
                            {
                                case AnimatorControllerParameterType.Float:
                                    var floatVal = paramValue.ToObject<float>();
                                    animator.SetFloat(paramName, floatVal);
                                    actionsPerformed.Add($"Set float '{paramName}' to {floatVal}");
                                    break;
                                    
                                case AnimatorControllerParameterType.Int:
                                    var intVal = paramValue.ToObject<int>();
                                    animator.SetInteger(paramName, intVal);
                                    actionsPerformed.Add($"Set int '{paramName}' to {intVal}");
                                    break;
                                    
                                case AnimatorControllerParameterType.Bool:
                                    var boolVal = paramValue.ToObject<bool>();
                                    animator.SetBool(paramName, boolVal);
                                    actionsPerformed.Add($"Set bool '{paramName}' to {boolVal}");
                                    break;
                                    
                                case AnimatorControllerParameterType.Trigger:
                                    animator.SetTrigger(paramName);
                                    actionsPerformed.Add($"Triggered '{paramName}'");
                                    break;
                            }
                            break;
                        }
                    }
                    
                    if (!found)
                    {
                        Debug.LogWarning($"[{GetType().Name}] Parameter '{paramName}' not found in animator");
                    }
                }
            }
            
            // Trigger animation by name if provided
            if (!string.IsNullOrEmpty(triggerName))
            {
                // Verify trigger exists
                bool triggerFound = false;
                for (int i = 0; i < animator.parameterCount; i++)
                {
                    if (animator.parameters[i].name == triggerName && 
                        animator.parameters[i].type == AnimatorControllerParameterType.Trigger)
                    {
                        triggerFound = true;
                        animator.SetTrigger(triggerName);
                        actionsPerformed.Add($"Triggered '{triggerName}'");
                        break;
                    }
                }
                
                if (!triggerFound)
                {
                    Debug.LogWarning($"[{GetType().Name}] Trigger '{triggerName}' not found in animator");
                }
            }
            
            // Play state directly if provided
            if (!string.IsNullOrEmpty(stateName))
            {
                try
                {
                    animator.Play(stateName);
                    actionsPerformed.Add($"Playing state '{stateName}'");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[{GetType().Name}] Could not play state '{stateName}': {ex.Message}");
                }
            }
            
            // Build result
            return new JObject
            {
                ["status"] = "success",
                ["data"] = "Animation operation completed",
                ["animatorObject"] = animatorObjectName,
                ["actionsPerformed"] = new JArray(actionsPerformed),
                ["parameterCount"] = animator.parameterCount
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
