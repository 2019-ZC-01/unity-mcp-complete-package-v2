// UpdateComponentTool.cs
// v1.00 09/06/2025 15:29
// Component management with automatic add functionality
// Includes add_component functionality - adds component if not found, updates if exists

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using System.Reflection;

namespace Assets.Scripts.MCP.Tools
{
    public class UpdateComponentTool : McpToolBase
    {
        public UpdateComponentTool()
        {
            Name = "update_component";
            Description = "Component management with automatic add functionality";
            IsAsync = true;
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            try
            {
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformComponentUpdate(parameters);
                        tcs.TrySetResult(CreateSuccessResult(result));
                    }
                    catch (Exception ex)
                    {
                        tcs.TrySetResult(CreateErrorResult(ex.Message));
                    }
                };
            }
            catch (Exception ex)
            {
                tcs.TrySetResult(CreateErrorResult(ex.Message));
            }
        }

        private JObject PerformComponentUpdate(JObject parameters)
        {
            var instanceId = parameters["instanceId"]?.ToObject<int>();
            var objectPath = parameters["objectPath"]?.ToString();
            var componentName = parameters["componentName"]?.ToString();
            var componentData = parameters["componentData"] as JObject;

            GameObject targetObject = null;
            
            if (instanceId.HasValue)
            {
                targetObject = EditorUtility.InstanceIDToObject(instanceId.Value) as GameObject;
            }
            else if (!string.IsNullOrEmpty(objectPath))
            {
                targetObject = GameObject.Find(objectPath);
            }

            if (targetObject == null)
                throw new Exception("GameObject not found");

            if (string.IsNullOrEmpty(componentName))
                throw new Exception("Component name is required");

            // Try to find existing component
            Component component = targetObject.GetComponent(componentName);
            bool wasAdded = false;

            // If component doesn't exist, add it
            if (component == null)
            {
                Type componentType = Type.GetType(componentName) ?? 
                                   Type.GetType($"UnityEngine.{componentName}, UnityEngine") ??
                                   Type.GetType($"{componentName}, Assembly-CSharp");
                
                if (componentType != null && typeof(Component).IsAssignableFrom(componentType))
                {
                    component = targetObject.AddComponent(componentType);
                    wasAdded = true;
                }
                else
                {
                    throw new Exception($"Component type '{componentName}' not found");
                }
            }

            // Update component properties if provided
            if (componentData != null && component != null)
            {
                var componentType = component.GetType();
                foreach (var property in componentData.Properties())
                {
                    try
                    {
                        var fieldInfo = componentType.GetField(property.Name);
                        var propInfo = componentType.GetProperty(property.Name);
                        
                        if (fieldInfo != null)
                        {
                            var value = ConvertValue(property.Value, fieldInfo.FieldType);
                            fieldInfo.SetValue(component, value);
                        }
                        else if (propInfo != null && propInfo.CanWrite)
                        {
                            var value = ConvertValue(property.Value, propInfo.PropertyType);
                            propInfo.SetValue(component, value);
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning($"Failed to set {property.Name}: {ex.Message}");
                    }
                }
            }

            EditorUtility.SetDirty(targetObject);

            return new JObject
            {
                ["gameObjectInstanceId"] = targetObject.GetInstanceID(),
                ["componentName"] = componentName,
                ["componentType"] = component.GetType().Name,
                ["wasAdded"] = wasAdded,
                ["status"] = wasAdded ? "added" : "updated"
            };
        }

        private object ConvertValue(JToken token, Type targetType)
        {
            if (targetType == typeof(string))
                return token.ToString();
            if (targetType == typeof(int))
                return token.ToObject<int>();
            if (targetType == typeof(float))
                return token.ToObject<float>();
            if (targetType == typeof(bool))
                return token.ToObject<bool>();
            if (targetType == typeof(Vector3))
            {
                var obj = token.ToObject<JObject>();
                return new Vector3(
                    obj["x"]?.ToObject<float>() ?? 0,
                    obj["y"]?.ToObject<float>() ?? 0,
                    obj["z"]?.ToObject<float>() ?? 0
                );
            }
            
            return token.ToObject(targetType);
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
    }
}
