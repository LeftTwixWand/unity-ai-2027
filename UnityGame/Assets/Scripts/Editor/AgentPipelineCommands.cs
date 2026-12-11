using System;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace UnityAi.Editor
{
    /// <summary>
    /// Custom [CliCommand] tools automatically exposed to the official `unity` CLI (`unity command ...`)
    /// and the official Unity CLI MCP server (`unity mcp`) via `com.unity.pipeline`.
    /// </summary>
    public static class AgentPipelineCommands
    {
        [CliCommand("agent_project_summary", "Return active scene, playmode state, Aspire backend URL, and root GameObject count")]
        public static string GetProjectSummary()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            string backendUrl = Environment.GetEnvironmentVariable("GAME_BACKEND_URL") ?? "(not set - run via `aspire run`)";

            return JsonUtility.ToJson(new ProjectSummaryDto
            {
                productName = Application.productName,
                unityVersion = Application.unityVersion,
                activeSceneName = activeScene.name,
                activeScenePath = activeScene.path,
                rootObjectCount = activeScene.rootCount,
                isPlaying = EditorApplication.isPlaying,
                runInBackground = Application.runInBackground,
                aspireBackendUrl = backendUrl
            }, prettyPrint: true);
        }

        [CliCommand("agent_spawn_primitive", "Spawn a 3D primitive GameObject in the active scene and mark the scene dirty")]
        public static string SpawnPrimitive(
            [CliArg("name", "Name of the new GameObject", Required = true)] string name,
            [CliArg("primitive", "Primitive type: Cube, Sphere, Capsule, Cylinder, Plane, Quad")] string primitive = "Cube",
            [CliArg("x", "World X position")] float x = 0f,
            [CliArg("y", "World Y position")] float y = 0f,
            [CliArg("z", "World Z position")] float z = 0f)
        {
            if (!Enum.TryParse(primitive, ignoreCase: true, out PrimitiveType primitiveType))
            {
                primitiveType = PrimitiveType.Cube;
            }

            GameObject go = GameObject.CreatePrimitive(primitiveType);
            go.name = name;
            go.transform.position = new Vector3(x, y, z);
            Undo.RegisterCreatedObjectUndo(go, $"Agent Spawn {name}");
            EditorSceneManager.MarkSceneDirty(go.scene);

            return $"Spawned {primitiveType} '{go.name}' at ({x}, {y}, {z}) in scene '{go.scene.name}'.";
        }

        [Serializable]
        private sealed class ProjectSummaryDto
        {
            public string productName;
            public string unityVersion;
            public string activeSceneName;
            public string activeScenePath;
            public int rootObjectCount;
            public bool isPlaying;
            public bool runInBackground;
            public string aspireBackendUrl;
        }
    }
}
