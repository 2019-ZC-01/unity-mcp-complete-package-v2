// UpdateGameObjectTool.cs
// v1.00 09/06/2025 15:28
// Update GameObject properties and hierarchy management
// Controls GameObject states, transforms, and hierarchy organization

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    public class UpdateGameObjectTool : McpToolBase
    {
        public UpdateGameObjectTool()
        {
            Name = "update_gameobject";
            Description = "Update GameObject properties and hierarchy management";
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
                        var result = PerformGameObjectUpdate(parameters);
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

        private JObject PerformGameObjectUpdate(JObject parameters)
        {
            var instanceId = parameters["instanceId"]?.ToObject<int>();
            var objectPath = parameters["objectPath"]?.ToString();
            var gameObjectData = parameters["gameObjectData"] as JObject;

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

            if (gameObjectData != null)
            {
                if (gameObjectData.ContainsKey("name"))
                    targetObject.name = gameObjectData["name"].ToString();
                    
                if (gameObjectData.ContainsKey("activeSelf"))
                    targetObject.SetActive(gameObjectData["activeSelf"].ToObject<bool>());
                    
                if (gameObjectData.ContainsKey("tag"))
                    targetObject.tag = gameObjectData["tag"].ToString();
                    
                if (gameObjectData.ContainsKey("layer"))
                    targetObject.layer = gameObjectData["layer"].ToObject<int>();
                    
                if (gameObjectData.ContainsKey("isStatic"))
                    targetObject.isStatic = gameObjectData["isStatic"].ToObject<bool>();
            }

            EditorUtility.SetDirty(targetObject);

            return new JObject
            {
                ["instanceId"] = targetObject.GetInstanceID(),
                ["name"] = targetObject.name,
                ["activeSelf"] = targetObject.activeSelf,
                ["tag"] = targetObject.tag,
                ["layer"] = targetObject.layer,
                ["isStatic"] = targetObject.isStatic,
                ["status"] = "updated"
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
    }
}
