// PhysicsSimulationTool.cs
// v1.02 09/02/2025 18:30
// Control Unity physics simulation and Rigidbody properties for Mars colonization game
// Handle container movement, construction physics, and vehicle dynamics for astronaut missions

using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Newtonsoft.Json.Linq;
using McpUnity.Tools;

namespace Assets.Scripts.MCP.Tools
{
    /// <summary>
    /// Main implementation of physics_simulation tool for Mars game physics control
    /// </summary>
    public class PhysicsSimulationTool : McpToolBase
    {
        public PhysicsSimulationTool()
        {
            Name = "physics_simulation";
            Description = "Control Unity physics simulation and Rigidbody properties - handle container movement, construction physics, vehicle dynamics";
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

                // Execute on main thread for Unity physics operations
                EditorApplication.delayCall += () =>
                {
                    try
                    {
                        var result = PerformPhysicsOperation(parameters);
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
            
            var targetObject = parameters["targetObject"]?.ToString();
            if (string.IsNullOrEmpty(targetObject))
                return new ValidationResult(false, "targetObject parameter is required");

            var physicsAction = parameters["physicsAction"]?.ToString();
            if (string.IsNullOrEmpty(physicsAction))
                return new ValidationResult(false, "physicsAction parameter is required");

            var validActions = new[] { "apply_force", "set_velocity", "enable_gravity", "disable_gravity", "set_mass", "set_drag", "freeze_rotation", "unfreeze_rotation", "simulate_step", "pause_simulation", "resume_simulation" };
            if (!Array.Exists(validActions, a => a.Equals(physicsAction, StringComparison.OrdinalIgnoreCase)))
                return new ValidationResult(false, $"Invalid physicsAction '{physicsAction}'. Valid actions: {string.Join(", ", validActions)}");

            // Validate values parameter for actions that require it
            var needsValues = new[] { "apply_force", "set_velocity", "set_mass", "set_drag" };
            if (Array.Exists(needsValues, a => a.Equals(physicsAction, StringComparison.OrdinalIgnoreCase)))
            {
                var values = parameters["values"];
                if (values == null)
                    return new ValidationResult(false, $"values parameter is required for action '{physicsAction}'");
            }

            return new ValidationResult(true);
        }

        private JObject PerformPhysicsOperation(JObject parameters)
        {
            var targetObjectName = parameters["targetObject"].ToString();
            var physicsAction = parameters["physicsAction"].ToString().ToLower();
            var values = parameters["values"];
            
            Debug.Log($"[{GetType().Name}] Performing physics operation: {physicsAction} on {targetObjectName}");

            // Handle simulation controls that don't require GameObjects
            if (physicsAction == "pause_simulation" || physicsAction == "resume_simulation" || physicsAction == "simulate_step")
            {
                return physicsAction switch
                {
                    "simulate_step" => SimulateStep(values),
                    "pause_simulation" => PauseSimulation(),
                    "resume_simulation" => ResumeSimulation(),
                    _ => throw new ArgumentException($"Unsupported physics action: {physicsAction}")
                };
            }

            // Find target GameObject for object-specific operations
            GameObject targetObject = FindGameObject(targetObjectName);
            if (targetObject == null)
            {
                throw new Exception($"GameObject '{targetObjectName}' not found in scene");
            }

            return physicsAction switch
            {
                "apply_force" => ApplyForce(targetObject, values),
                "set_velocity" => SetVelocity(targetObject, values),
                "enable_gravity" => EnableGravity(targetObject, true),
                "disable_gravity" => EnableGravity(targetObject, false),
                "set_mass" => SetMass(targetObject, values),
                "set_drag" => SetDrag(targetObject, values),
                "freeze_rotation" => FreezeRotation(targetObject, true),
                "unfreeze_rotation" => FreezeRotation(targetObject, false),
                _ => throw new ArgumentException($"Unsupported physics action: {physicsAction}")
            };
        }

        private GameObject FindGameObject(string objectName)
        {
            // Try by name first - most efficient
            var obj = GameObject.Find(objectName);
            if (obj != null) return obj;

            // Try finding by contains - limited search to avoid timeout
            var allObjects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in allObjects)
            {
                if (go.name.IndexOf(objectName, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return go;
                }
            }

            return null;
        }

        private Rigidbody GetOrAddRigidbody(GameObject target)
        {
            var rb = target.GetComponent<Rigidbody>();
            if (rb == null)
            {
                rb = target.AddComponent<Rigidbody>();
                Debug.Log($"[PhysicsSimulationTool] Added Rigidbody component to {target.name}");
            }
            return rb;
        }

        private JObject ApplyForce(GameObject target, JToken values)
        {
            var rb = GetOrAddRigidbody(target);
            
            Vector3 force = Vector3.zero;
            if (values != null && values.Type == JTokenType.Object)
            {
                var valuesObj = values as JObject;
                force.x = valuesObj["x"]?.Value<float>() ?? 0f;
                force.y = valuesObj["y"]?.Value<float>() ?? 0f;
                force.z = valuesObj["z"]?.Value<float>() ?? 0f;
            }
            
            rb.AddForce(force, ForceMode.Force);
            
            return new JObject
            {
                ["operation"] = "apply_force",
                ["targetObject"] = target.name,
                ["force"] = new JObject { ["x"] = force.x, ["y"] = force.y, ["z"] = force.z },
                ["mass"] = rb.mass,
                ["velocity"] = new JObject { ["x"] = rb.linearVelocity.x, ["y"] = rb.linearVelocity.y, ["z"] = rb.linearVelocity.z },
                ["message"] = $"Applied force {force} to {target.name}"
            };
        }

        private JObject SetVelocity(GameObject target, JToken values)
        {
            var rb = GetOrAddRigidbody(target);
            
            Vector3 velocity = Vector3.zero;
            if (values != null && values.Type == JTokenType.Object)
            {
                var valuesObj = values as JObject;
                velocity.x = valuesObj["x"]?.Value<float>() ?? 0f;
                velocity.y = valuesObj["y"]?.Value<float>() ?? 0f;
                velocity.z = valuesObj["z"]?.Value<float>() ?? 0f;
            }
            
            rb.linearVelocity = velocity;
            
            return new JObject
            {
                ["operation"] = "set_velocity",
                ["targetObject"] = target.name,
                ["velocity"] = new JObject { ["x"] = velocity.x, ["y"] = velocity.y, ["z"] = velocity.z },
                ["mass"] = rb.mass,
                ["message"] = $"Set velocity {velocity} on {target.name}"
            };
        }

        private JObject EnableGravity(GameObject target, bool enable)
        {
            var rb = GetOrAddRigidbody(target);
            rb.useGravity = enable;
            
            return new JObject
            {
                ["operation"] = enable ? "enable_gravity" : "disable_gravity",
                ["targetObject"] = target.name,
                ["useGravity"] = rb.useGravity,
                ["mass"] = rb.mass,
                ["message"] = $"Gravity {(enable ? "enabled" : "disabled")} for {target.name}"
            };
        }

        private JObject SetMass(GameObject target, JToken values)
        {
            var rb = GetOrAddRigidbody(target);
            
            float mass = 1f;
            if (values != null)
            {
                if (values.Type == JTokenType.Float || values.Type == JTokenType.Integer)
                {
                    mass = values.Value<float>();
                }
                else if (values.Type == JTokenType.Object)
                {
                    mass = ((JObject)values)["mass"]?.Value<float>() ?? 1f;
                }
            }
            
            mass = Mathf.Clamp(mass, 0.1f, 1000f); // Reasonable limits for Mars objects
            rb.mass = mass;
            
            return new JObject
            {
                ["operation"] = "set_mass",
                ["targetObject"] = target.name,
                ["mass"] = rb.mass,
                ["message"] = $"Set mass to {mass} for {target.name}"
            };
        }

        private JObject SetDrag(GameObject target, JToken values)
        {
            var rb = GetOrAddRigidbody(target);
            
            float drag = 0f;
            float angularDrag = 0.05f;
            
            if (values != null && values.Type == JTokenType.Object)
            {
                var valuesObj = values as JObject;
                drag = valuesObj["drag"]?.Value<float>() ?? 0f;
                angularDrag = valuesObj["angularDrag"]?.Value<float>() ?? 0.05f;
            }
            
            rb.linearDamping = Mathf.Clamp(drag, 0f, 10f);
            rb.angularDamping = Mathf.Clamp(angularDrag, 0f, 10f);
            
            return new JObject
            {
                ["operation"] = "set_drag",
                ["targetObject"] = target.name,
                ["drag"] = rb.linearDamping,
                ["angularDrag"] = rb.angularDamping,
                ["message"] = $"Set drag to {rb.linearDamping}, angular drag to {rb.angularDamping} for {target.name}"
            };
        }

        private JObject FreezeRotation(GameObject target, bool freeze)
        {
            var rb = GetOrAddRigidbody(target);
            
            if (freeze)
            {
                rb.freezeRotation = true;
            }
            else
            {
                rb.freezeRotation = false;
            }
            
            return new JObject
            {
                ["operation"] = freeze ? "freeze_rotation" : "unfreeze_rotation",
                ["targetObject"] = target.name,
                ["freezeRotation"] = rb.freezeRotation,
                ["message"] = $"Rotation {(freeze ? "frozen" : "unfrozen")} for {target.name}"
            };
        }

        private JObject SimulateStep(JToken values)
        {
            float deltaTime = 0.02f; // Default physics timestep
            
            if (values != null)
            {
                if (values.Type == JTokenType.Float || values.Type == JTokenType.Integer)
                {
                    deltaTime = values.Value<float>();
                }
                else if (values.Type == JTokenType.Object)
                {
                    deltaTime = ((JObject)values)["deltaTime"]?.Value<float>() ?? 0.02f;
                }
            }
            
            deltaTime = Mathf.Clamp(deltaTime, 0.001f, 1f);
            Physics.Simulate(deltaTime);
            
            return new JObject
            {
                ["operation"] = "simulate_step",
                ["deltaTime"] = deltaTime,
                ["message"] = $"Simulated physics step with deltaTime {deltaTime}"
            };
        }

        private JObject PauseSimulation()
        {
            Physics.autoSimulation = false;
            
            return new JObject
            {
                ["operation"] = "pause_simulation",
                ["autoSimulation"] = Physics.autoSimulation,
                ["message"] = "Physics simulation paused"
            };
        }

        private JObject ResumeSimulation()
        {
            Physics.autoSimulation = true;
            
            return new JObject
            {
                ["operation"] = "resume_simulation",
                ["autoSimulation"] = Physics.autoSimulation,
                ["message"] = "Physics simulation resumed"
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