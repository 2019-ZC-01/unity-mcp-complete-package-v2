// UpdateUIElementTool.cs
// v1.00 09/01/2025 00:45
// Second Generation tool for updating Unity UI Canvas elements including text, images, and buttons

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;
using TMPro;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Second Generation update_ui_element tool with proper McpToolBase integration
    /// Updates UI Canvas elements for Mars colonization game HUD and mission interfaces
    /// </summary>
    public class UpdateUIElementTool : McpToolBase
    {
        public UpdateUIElementTool()
        {
            Name = "update_ui_element";
            Description = "Modify UI Canvas elements including text, images, buttons for HUD resource levels, crew status, and mission progress";
            IsAsync = true; // UI operations must run on main thread
        }

        public override void ExecuteAsync(JObject parameters, TaskCompletionSource<JObject> tcs)
        {
            try
            {
                Debug.Log($"[UpdateUIElementTool] Starting execution with parameters: {parameters?.ToString()}");
                
                // Enhanced validation from archive patterns
                var validationResult = ValidateParameters(parameters);
                if (!validationResult.IsValid)
                {
                    Debug.LogError($"[UpdateUIElementTool] Validation failed: {validationResult.ErrorMessage}");
                    tcs.TrySetResult(CreateErrorResult(validationResult.ErrorMessage));
                    return;
                }

                // Execute on main thread for UI operations
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = ExecuteUIUpdate(parameters);
                        tcs.TrySetResult(result);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[UpdateUIElementTool] Main thread execution failed: {ex.Message}");
                        tcs.TrySetResult(CreateErrorResult($"UI update failed: {ex.Message}"));
                    }
                };
            }
            catch (Exception ex)
            {
                Debug.LogError($"[UpdateUIElementTool] ExecuteAsync failed: {ex.Message}");
                Debug.LogError($"[UpdateUIElementTool] Stack trace: {ex.StackTrace}");
                tcs.TrySetResult(CreateErrorResult($"update_ui_element execution failed: {ex.Message}"));
            }
        }

        private JObject ExecuteUIUpdate(JObject parameters)
        {
            var canvasPath = parameters["canvasPath"]?.ToString();
            var elementType = parameters["elementType"]?.ToString();
            var properties = parameters["properties"] as JObject;

            Debug.Log($"[UpdateUIElementTool] Updating UI element - Canvas: {canvasPath}, Type: {elementType}");

            // Find the canvas or UI element
            GameObject targetObject = null;
            
            // Try to find by path in hierarchy
            if (!string.IsNullOrEmpty(canvasPath))
            {
                targetObject = GameObject.Find(canvasPath);
                
                // If not found, try as a path from root
                if (targetObject == null)
                {
                    var rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                    foreach (var root in rootObjects)
                    {
                        var child = root.transform.Find(canvasPath);
                        if (child != null)
                        {
                            targetObject = child.gameObject;
                            break;
                        }
                    }
                }
            }

            if (targetObject == null)
            {
                return CreateErrorResult($"UI element not found at path: {canvasPath}");
            }

            // Update based on element type
            var updateResult = elementType?.ToLower() switch
            {
                "text" => UpdateTextElement(targetObject, properties),
                "image" => UpdateImageElement(targetObject, properties),
                "button" => UpdateButtonElement(targetObject, properties),
                "slider" => UpdateSliderElement(targetObject, properties),
                "toggle" => UpdateToggleElement(targetObject, properties),
                "inputfield" => UpdateInputFieldElement(targetObject, properties),
                _ => UpdateGenericElement(targetObject, properties)
            };

            if (!updateResult.Success)
            {
                return CreateErrorResult(updateResult.ErrorMessage);
            }

            // Force UI refresh
            Canvas.ForceUpdateCanvases();
            
            Debug.Log($"[UpdateUIElementTool] Successfully updated {elementType} at {canvasPath}");
            
            return CreateSuccessResult(new
            {
                canvasPath = canvasPath,
                elementType = elementType,
                updatedProperties = updateResult.UpdatedProperties,
                message = $"Successfully updated {elementType} element"
            });
        }

        private UpdateResult UpdateTextElement(GameObject target, JObject properties)
        {
            var updatedProps = new Dictionary<string, object>();
            
            // Try TextMeshProUGUI first (modern UI)
            var tmpText = target.GetComponent<TextMeshProUGUI>();
            if (tmpText != null)
            {
                if (properties.ContainsKey("text"))
                {
                    tmpText.text = properties["text"].ToString();
                    updatedProps["text"] = tmpText.text;
                }
                if (properties.ContainsKey("color"))
                {
                    tmpText.color = ParseColor(properties["color"]);
                    updatedProps["color"] = ColorUtility.ToHtmlStringRGBA(tmpText.color);
                }
                if (properties.ContainsKey("fontSize"))
                {
                    tmpText.fontSize = properties["fontSize"].Value<float>();
                    updatedProps["fontSize"] = tmpText.fontSize;
                }
                if (properties.ContainsKey("enabled"))
                {
                    tmpText.enabled = properties["enabled"].Value<bool>();
                    updatedProps["enabled"] = tmpText.enabled;
                }
                return new UpdateResult(true, updatedProps);
            }

            // Fall back to legacy Text component
            var legacyText = target.GetComponent<Text>();
            if (legacyText != null)
            {
                if (properties.ContainsKey("text"))
                {
                    legacyText.text = properties["text"].ToString();
                    updatedProps["text"] = legacyText.text;
                }
                if (properties.ContainsKey("color"))
                {
                    legacyText.color = ParseColor(properties["color"]);
                    updatedProps["color"] = ColorUtility.ToHtmlStringRGBA(legacyText.color);
                }
                if (properties.ContainsKey("fontSize"))
                {
                    legacyText.fontSize = properties["fontSize"].Value<int>();
                    updatedProps["fontSize"] = legacyText.fontSize;
                }
                if (properties.ContainsKey("enabled"))
                {
                    legacyText.enabled = properties["enabled"].Value<bool>();
                    updatedProps["enabled"] = legacyText.enabled;
                }
                return new UpdateResult(true, updatedProps);
            }

            return new UpdateResult(false, "No Text or TextMeshProUGUI component found on target GameObject");
        }

        private UpdateResult UpdateImageElement(GameObject target, JObject properties)
        {
            var image = target.GetComponent<Image>();
            if (image == null)
            {
                return new UpdateResult(false, "No Image component found on target GameObject");
            }

            var updatedProps = new Dictionary<string, object>();

            if (properties.ContainsKey("color"))
            {
                image.color = ParseColor(properties["color"]);
                updatedProps["color"] = ColorUtility.ToHtmlStringRGBA(image.color);
            }
            if (properties.ContainsKey("fillAmount"))
            {
                image.fillAmount = properties["fillAmount"].Value<float>();
                updatedProps["fillAmount"] = image.fillAmount;
            }
            if (properties.ContainsKey("enabled"))
            {
                image.enabled = properties["enabled"].Value<bool>();
                updatedProps["enabled"] = image.enabled;
            }
            if (properties.ContainsKey("sprite"))
            {
                var spritePath = properties["sprite"].ToString();
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null)
                {
                    image.sprite = sprite;
                    updatedProps["sprite"] = spritePath;
                }
            }

            return new UpdateResult(true, updatedProps);
        }

        private UpdateResult UpdateButtonElement(GameObject target, JObject properties)
        {
            var button = target.GetComponent<Button>();
            if (button == null)
            {
                return new UpdateResult(false, "No Button component found on target GameObject");
            }

            var updatedProps = new Dictionary<string, object>();

            if (properties.ContainsKey("interactable"))
            {
                button.interactable = properties["interactable"].Value<bool>();
                updatedProps["interactable"] = button.interactable;
            }
            if (properties.ContainsKey("enabled"))
            {
                button.enabled = properties["enabled"].Value<bool>();
                updatedProps["enabled"] = button.enabled;
            }
            if (properties.ContainsKey("normalColor"))
            {
                var colors = button.colors;
                colors.normalColor = ParseColor(properties["normalColor"]);
                button.colors = colors;
                updatedProps["normalColor"] = ColorUtility.ToHtmlStringRGBA(colors.normalColor);
            }

            // Update button text if specified
            if (properties.ContainsKey("text"))
            {
                var textComponent = target.GetComponentInChildren<TextMeshProUGUI>();
                if (textComponent == null)
                {
                    textComponent = target.GetComponentInChildren<Text>()?.GetComponent<TextMeshProUGUI>();
                }
                if (textComponent != null)
                {
                    textComponent.text = properties["text"].ToString();
                    updatedProps["text"] = textComponent.text;
                }
                else
                {
                    var legacyText = target.GetComponentInChildren<Text>();
                    if (legacyText != null)
                    {
                        legacyText.text = properties["text"].ToString();
                        updatedProps["text"] = legacyText.text;
                    }
                }
            }

            return new UpdateResult(true, updatedProps);
        }

        private UpdateResult UpdateSliderElement(GameObject target, JObject properties)
        {
            var slider = target.GetComponent<Slider>();
            if (slider == null)
            {
                return new UpdateResult(false, "No Slider component found on target GameObject");
            }

            var updatedProps = new Dictionary<string, object>();

            if (properties.ContainsKey("value"))
            {
                slider.value = properties["value"].Value<float>();
                updatedProps["value"] = slider.value;
            }
            if (properties.ContainsKey("minValue"))
            {
                slider.minValue = properties["minValue"].Value<float>();
                updatedProps["minValue"] = slider.minValue;
            }
            if (properties.ContainsKey("maxValue"))
            {
                slider.maxValue = properties["maxValue"].Value<float>();
                updatedProps["maxValue"] = slider.maxValue;
            }
            if (properties.ContainsKey("interactable"))
            {
                slider.interactable = properties["interactable"].Value<bool>();
                updatedProps["interactable"] = slider.interactable;
            }
            if (properties.ContainsKey("enabled"))
            {
                slider.enabled = properties["enabled"].Value<bool>();
                updatedProps["enabled"] = slider.enabled;
            }

            return new UpdateResult(true, updatedProps);
        }

        private UpdateResult UpdateToggleElement(GameObject target, JObject properties)
        {
            var toggle = target.GetComponent<Toggle>();
            if (toggle == null)
            {
                return new UpdateResult(false, "No Toggle component found on target GameObject");
            }

            var updatedProps = new Dictionary<string, object>();

            if (properties.ContainsKey("isOn"))
            {
                toggle.isOn = properties["isOn"].Value<bool>();
                updatedProps["isOn"] = toggle.isOn;
            }
            if (properties.ContainsKey("interactable"))
            {
                toggle.interactable = properties["interactable"].Value<bool>();
                updatedProps["interactable"] = toggle.interactable;
            }
            if (properties.ContainsKey("enabled"))
            {
                toggle.enabled = properties["enabled"].Value<bool>();
                updatedProps["enabled"] = toggle.enabled;
            }

            return new UpdateResult(true, updatedProps);
        }

        private UpdateResult UpdateInputFieldElement(GameObject target, JObject properties)
        {
            // Try TMP_InputField first
            var tmpInput = target.GetComponent<TMP_InputField>();
            if (tmpInput != null)
            {
                var updatedProps = new Dictionary<string, object>();
                
                if (properties.ContainsKey("text"))
                {
                    tmpInput.text = properties["text"].ToString();
                    updatedProps["text"] = tmpInput.text;
                }
                if (properties.ContainsKey("placeholder"))
                {
                    var placeholder = tmpInput.placeholder as TextMeshProUGUI;
                    if (placeholder != null)
                    {
                        placeholder.text = properties["placeholder"].ToString();
                        updatedProps["placeholder"] = placeholder.text;
                    }
                }
                if (properties.ContainsKey("interactable"))
                {
                    tmpInput.interactable = properties["interactable"].Value<bool>();
                    updatedProps["interactable"] = tmpInput.interactable;
                }
                if (properties.ContainsKey("enabled"))
                {
                    tmpInput.enabled = properties["enabled"].Value<bool>();
                    updatedProps["enabled"] = tmpInput.enabled;
                }
                
                return new UpdateResult(true, updatedProps);
            }

            // Fall back to legacy InputField
            var legacyInput = target.GetComponent<InputField>();
            if (legacyInput != null)
            {
                var updatedProps = new Dictionary<string, object>();
                
                if (properties.ContainsKey("text"))
                {
                    legacyInput.text = properties["text"].ToString();
                    updatedProps["text"] = legacyInput.text;
                }
                if (properties.ContainsKey("placeholder"))
                {
                    var placeholder = legacyInput.placeholder as Text;
                    if (placeholder != null)
                    {
                        placeholder.text = properties["placeholder"].ToString();
                        updatedProps["placeholder"] = placeholder.text;
                    }
                }
                if (properties.ContainsKey("interactable"))
                {
                    legacyInput.interactable = properties["interactable"].Value<bool>();
                    updatedProps["interactable"] = legacyInput.interactable;
                }
                if (properties.ContainsKey("enabled"))
                {
                    legacyInput.enabled = properties["enabled"].Value<bool>();
                    updatedProps["enabled"] = legacyInput.enabled;
                }
                
                return new UpdateResult(true, updatedProps);
            }

            return new UpdateResult(false, "No InputField or TMP_InputField component found on target GameObject");
        }

        private UpdateResult UpdateGenericElement(GameObject target, JObject properties)
        {
            var updatedProps = new Dictionary<string, object>();

            // Update generic GameObject properties
            if (properties.ContainsKey("active"))
            {
                target.SetActive(properties["active"].Value<bool>());
                updatedProps["active"] = target.activeSelf;
            }
            if (properties.ContainsKey("name"))
            {
                target.name = properties["name"].ToString();
                updatedProps["name"] = target.name;
            }

            // Update RectTransform if it's a UI element
            var rectTransform = target.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                if (properties.ContainsKey("anchoredPosition"))
                {
                    var pos = properties["anchoredPosition"];
                    rectTransform.anchoredPosition = new Vector2(
                        pos["x"]?.Value<float>() ?? rectTransform.anchoredPosition.x,
                        pos["y"]?.Value<float>() ?? rectTransform.anchoredPosition.y
                    );
                    updatedProps["anchoredPosition"] = rectTransform.anchoredPosition;
                }
                if (properties.ContainsKey("sizeDelta"))
                {
                    var size = properties["sizeDelta"];
                    rectTransform.sizeDelta = new Vector2(
                        size["x"]?.Value<float>() ?? rectTransform.sizeDelta.x,
                        size["y"]?.Value<float>() ?? rectTransform.sizeDelta.y
                    );
                    updatedProps["sizeDelta"] = rectTransform.sizeDelta;
                }
                if (properties.ContainsKey("rotation"))
                {
                    var rot = properties["rotation"];
                    rectTransform.rotation = Quaternion.Euler(
                        rot["x"]?.Value<float>() ?? 0,
                        rot["y"]?.Value<float>() ?? 0,
                        rot["z"]?.Value<float>() ?? 0
                    );
                    updatedProps["rotation"] = rectTransform.rotation.eulerAngles;
                }
                if (properties.ContainsKey("scale"))
                {
                    var scale = properties["scale"];
                    rectTransform.localScale = new Vector3(
                        scale["x"]?.Value<float>() ?? 1,
                        scale["y"]?.Value<float>() ?? 1,
                        scale["z"]?.Value<float>() ?? 1
                    );
                    updatedProps["scale"] = rectTransform.localScale;
                }
            }

            return new UpdateResult(true, updatedProps);
        }

        private Color ParseColor(JToken colorToken)
        {
            if (colorToken.Type == JTokenType.String)
            {
                var colorStr = colorToken.ToString();
                
                // Handle hex color
                if (colorStr.StartsWith("#"))
                {
                    if (ColorUtility.TryParseHtmlString(colorStr, out Color color))
                    {
                        return color;
                    }
                }
                
                // Handle named colors
                return colorStr.ToLower() switch
                {
                    "red" => Color.red,
                    "green" => Color.green,
                    "blue" => Color.blue,
                    "white" => Color.white,
                    "black" => Color.black,
                    "yellow" => Color.yellow,
                    "cyan" => Color.cyan,
                    "magenta" => Color.magenta,
                    "gray" or "grey" => Color.gray,
                    _ => Color.white
                };
            }
            else if (colorToken.Type == JTokenType.Object)
            {
                var colorObj = colorToken as JObject;
                return new Color(
                    colorObj["r"]?.Value<float>() ?? 1f,
                    colorObj["g"]?.Value<float>() ?? 1f,
                    colorObj["b"]?.Value<float>() ?? 1f,
                    colorObj["a"]?.Value<float>() ?? 1f
                );
            }

            return Color.white;
        }

        private ValidationResult ValidateParameters(JObject parameters)
        {
            if (parameters == null)
            {
                return new ValidationResult(false, "Parameters cannot be null");
            }

            var canvasPath = parameters["canvasPath"]?.ToString();
            if (string.IsNullOrEmpty(canvasPath))
            {
                return new ValidationResult(false, "canvasPath parameter is required");
            }

            var elementType = parameters["elementType"]?.ToString();
            if (string.IsNullOrEmpty(elementType))
            {
                return new ValidationResult(false, "elementType parameter is required");
            }

            var properties = parameters["properties"];
            if (properties == null || properties.Type != JTokenType.Object)
            {
                return new ValidationResult(false, "properties parameter must be an object");
            }

            // Validate element type
            var validTypes = new[] { "text", "image", "button", "slider", "toggle", "inputfield", "generic" };
            if (!Array.Exists(validTypes, t => t.Equals(elementType.ToLower(), StringComparison.OrdinalIgnoreCase)))
            {
                Debug.LogWarning($"[UpdateUIElementTool] Element type '{elementType}' not in predefined list, will use generic update");
            }

            return new ValidationResult(true);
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

        private class UpdateResult
        {
            public bool Success { get; }
            public string ErrorMessage { get; }
            public Dictionary<string, object> UpdatedProperties { get; }

            public UpdateResult(bool success, Dictionary<string, object> updatedProperties)
            {
                Success = success;
                UpdatedProperties = updatedProperties;
            }

            public UpdateResult(bool success, string errorMessage)
            {
                Success = success;
                ErrorMessage = errorMessage;
            }
        }
    }
}
