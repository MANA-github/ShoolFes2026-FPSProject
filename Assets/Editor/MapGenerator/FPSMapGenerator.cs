using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TwoVsTwoFPSMap
{
    public static class FPSMapGenerator
    {
        [MenuItem("Tools/Generate 2v2 FPS Map")]
        public static void GenerateMap()
        {
            BackupActiveSceneAsset();
            ClearMap();

            var materials = MapMaterialGenerator.CreateOrLoadMaterials();
            EnvironmentPrefabFactory.CreateOrRefreshPrefabs(materials);
            var builder = new MapBuilder(materials);
            GameObject root = builder.Build();

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            SceneView.lastActiveSceneView?.FrameSelected();

            if (!Application.isPlaying)
            {
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }

            Debug.Log("Generated 2v2 FPS map without catwalk, underground route, or building architecture.");
        }

        [MenuItem("Tools/Clear 2v2 FPS Map")]
        public static void ClearMap()
        {
            GameObject existing = GameObject.Find(MapConstants.RootName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
                if (!Application.isPlaying)
                {
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }
            }

            GameObject legacy = GameObject.Find(MapConstants.LegacyRootName);
            if (legacy != null)
            {
                UnityEngine.Object.DestroyImmediate(legacy);
                if (!Application.isPlaying)
                {
                    EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                }
            }
        }

        [MenuItem("Tools/Refresh 2v2 FPS Map Materials")]
        public static void RefreshMaterials()
        {
            MapMaterialGenerator.CreateOrLoadMaterials();
            Debug.Log("Refreshed 2v2 FPS map materials and procedural textures.");
        }

        private static void BackupActiveSceneAsset()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            {
                Debug.LogWarning("Scene backup skipped: save the scene once before generating if you want an automatic .unity backup.");
                return;
            }

            string directory = Path.GetDirectoryName(scene.path)?.Replace("\\", "/");
            if (string.IsNullOrEmpty(directory))
            {
                return;
            }

            string fileName = Path.GetFileNameWithoutExtension(scene.path);
            string backupPath = $"{directory}/{fileName}_Backup_{DateTime.Now:yyyyMMdd_HHmmss}.unity";
            if (AssetDatabase.CopyAsset(scene.path, backupPath))
            {
                AssetDatabase.Refresh();
                Debug.Log($"Backed up current scene to {backupPath}");
            }
            else
            {
                Debug.LogWarning($"Scene backup failed for {scene.path}");
            }
        }
    }

    [InitializeOnLoad]
    public static class MapMarkerGizmoDrawer
    {
        static MapMarkerGizmoDrawer()
        {
            SceneView.duringSceneGui -= DrawSceneMarkers;
            SceneView.duringSceneGui += DrawSceneMarkers;
        }

        private static void DrawSceneMarkers(SceneView sceneView)
        {
            DrawMarker("PlayerSpawn_A1", Color.red, "A1");
            DrawMarker("PlayerSpawn_A2", Color.red, "A2");
            DrawMarker("PlayerSpawn_B1", Color.cyan, "B1");
            DrawMarker("PlayerSpawn_B2", Color.cyan, "B2");
            DrawMarker("CentralObjective", Color.yellow, "Objective");
        }

        private static void DrawMarker(string objectName, Color color, string label)
        {
            GameObject target = GameObject.Find(objectName);
            if (target == null)
            {
                return;
            }

            Handles.color = color;
            Vector3 position = target.transform.position + Vector3.up * 0.35f;
            Handles.DrawWireDisc(position, Vector3.up, 1.05f);
            Handles.Label(position + Vector3.up * 0.35f, label);
        }
    }
}
