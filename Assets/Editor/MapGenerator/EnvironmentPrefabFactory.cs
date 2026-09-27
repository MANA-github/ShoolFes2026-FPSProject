using UnityEditor;
using UnityEngine;

namespace TwoVsTwoFPSMap
{
    public static class EnvironmentPrefabFactory
    {
        [MenuItem("Tools/Create Industrial Environment Prefabs")]
        public static void CreatePrefabsFromMenu()
        {
            CreateOrRefreshPrefabs(MapMaterialGenerator.CreateOrLoadMaterials());
            Debug.Log("Created industrial environment prefab kit.");
        }

        public static void CreateOrRefreshPrefabs(MapMaterialLibrary materials)
        {
            EnsureFolder("Assets", "Prefabs");
            EnsureFolder("Assets/Prefabs", "Environment");

            SavePrefab("Wall_Industrial_Straight", CreateWallIndustrialStraight(materials));
            SavePrefab("Wall_Industrial_Corner", CreateWallIndustrialCorner(materials));
            SavePrefab("Wall_Concrete", CreateWallConcrete(materials));
            SavePrefab("Column_Industrial", CreateColumnIndustrial(materials));
            SavePrefab("Beam_Industrial", CreateBeamIndustrial(materials));
            SavePrefab("DoorFrame_Industrial", CreateDoorFrameIndustrial(materials));
            SavePrefab("WindowFrame_Industrial", CreateWindowFrameIndustrial(materials));
            SavePrefab("Floor_Concrete", CreateFloor(materials, MapMaterialId.Floor));
            SavePrefab("Floor_Metal", CreateFloor(materials, MapMaterialId.DarkCover));
            SavePrefab("Floor_Grating", CreateFloor(materials, MapMaterialId.MetalGrating));
            SavePrefab("Stairs_Industrial", CreateStairsIndustrial(materials));
            SavePrefab("Railing_Industrial", CreateRailingIndustrial(materials));
            SavePrefab("Catwalk_Straight", CreateCatwalkStraight(materials));
            SavePrefab("Catwalk_Corner", CreateCatwalkCorner(materials));
            SavePrefab("Pipe_Large", CreatePipePrefab(materials, 0.22f, 4f));
            SavePrefab("Pipe_Small", CreatePipePrefab(materials, 0.10f, 3f));
            SavePrefab("Vent", CreateVent(materials));
            SavePrefab("Generator", CreateGenerator(materials));
            SavePrefab("ControlPanel", CreateControlPanel(materials));
            SavePrefab("ConcreteCover", CreateConcreteCover(materials));
            SavePrefab("CargoContainer", CreateCargoContainer(materials));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static GameObject CreateWallIndustrialStraight(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Wall_Industrial_Straight");
            Cube("Concrete_Panel", root.transform, Vector3.up * 1.45f, new Vector3(4f, 2.9f, 0.35f), materials.Get(MapMaterialId.Wall));
            Cube("Base_Trim", root.transform, new Vector3(0f, 0.18f, -0.19f), new Vector3(4.2f, 0.26f, 0.12f), materials.Get(MapMaterialId.PlasterTrim));
            Cube("Top_Beam", root.transform, new Vector3(0f, 2.95f, -0.03f), new Vector3(4.35f, 0.22f, 0.44f), materials.Get(MapMaterialId.DarkCover));
            Cube("Cable_Tray", root.transform, new Vector3(0f, 2.25f, -0.26f), new Vector3(3.6f, 0.14f, 0.12f), materials.Get(MapMaterialId.Pipe));
            return root;
        }

        private static GameObject CreateWallIndustrialCorner(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Wall_Industrial_Corner");
            Cube("Wall_A", root.transform, new Vector3(0f, 1.45f, 0f), new Vector3(4f, 2.9f, 0.35f), materials.Get(MapMaterialId.Wall));
            Cube("Wall_B", root.transform, new Vector3(-1.82f, 1.45f, 1.82f), new Vector3(0.35f, 2.9f, 4f), materials.Get(MapMaterialId.Wall));
            Cube("Corner_Column", root.transform, new Vector3(-1.82f, 1.65f, 0f), new Vector3(0.55f, 3.3f, 0.55f), materials.Get(MapMaterialId.DarkCover));
            return root;
        }

        private static GameObject CreateWallConcrete(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Wall_Concrete");
            Cube("Concrete_Core", root.transform, Vector3.up * 1.2f, new Vector3(3.5f, 2.4f, 0.4f), materials.Get(MapMaterialId.LowCover));
            Cube("Concrete_Cap", root.transform, new Vector3(0f, 2.48f, 0f), new Vector3(3.7f, 0.18f, 0.5f), materials.Get(MapMaterialId.PlasterTrim));
            return root;
        }

        private static GameObject CreateColumnIndustrial(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Column_Industrial");
            Cube("Column_Core", root.transform, Vector3.up * 1.75f, new Vector3(0.7f, 3.5f, 0.7f), materials.Get(MapMaterialId.DarkCover));
            Cube("Safety_Base", root.transform, Vector3.up * 0.42f, new Vector3(0.9f, 0.84f, 0.9f), materials.Get(MapMaterialId.CenterPillar));
            Cube("Top_Plate", root.transform, Vector3.up * 3.57f, new Vector3(1.1f, 0.18f, 1.1f), materials.Get(MapMaterialId.Pipe));
            return root;
        }

        private static GameObject CreateBeamIndustrial(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Beam_Industrial");
            Cube("Main_IBeam", root.transform, Vector3.zero, new Vector3(5.0f, 0.28f, 0.42f), materials.Get(MapMaterialId.DarkCover));
            Cube("Top_Flange", root.transform, Vector3.up * 0.22f, new Vector3(5.2f, 0.12f, 0.72f), materials.Get(MapMaterialId.Pipe));
            Cube("Bottom_Flange", root.transform, Vector3.down * 0.22f, new Vector3(5.2f, 0.12f, 0.72f), materials.Get(MapMaterialId.Pipe));
            Cube("Safety_Stripe", root.transform, new Vector3(0f, -0.32f, -0.38f), new Vector3(4.6f, 0.06f, 0.08f), materials.Get(MapMaterialId.WarningStripe));
            return root;
        }

        private static GameObject CreateDoorFrameIndustrial(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("DoorFrame_Industrial");
            Cube("Left_Post", root.transform, new Vector3(-1.1f, 1.35f, 0f), new Vector3(0.25f, 2.7f, 0.42f), materials.Get(MapMaterialId.DarkCover));
            Cube("Right_Post", root.transform, new Vector3(1.1f, 1.35f, 0f), new Vector3(0.25f, 2.7f, 0.42f), materials.Get(MapMaterialId.DarkCover));
            Cube("Header", root.transform, new Vector3(0f, 2.62f, 0f), new Vector3(2.45f, 0.28f, 0.42f), materials.Get(MapMaterialId.DarkCover));
            Cube("Door_Warning_Panel", root.transform, new Vector3(0f, 1.35f, -0.03f), new Vector3(1.6f, 1.9f, 0.08f), materials.Get(MapMaterialId.Door));
            return root;
        }

        private static GameObject CreateWindowFrameIndustrial(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("WindowFrame_Industrial");
            Cube("Glass_Panel", root.transform, new Vector3(0f, 1.35f, 0f), new Vector3(2.6f, 1.5f, 0.08f), materials.Get(MapMaterialId.Glass));
            Cube("Top_Frame", root.transform, new Vector3(0f, 2.16f, 0f), new Vector3(2.9f, 0.16f, 0.18f), materials.Get(MapMaterialId.DarkCover));
            Cube("Bottom_Frame", root.transform, new Vector3(0f, 0.54f, 0f), new Vector3(2.9f, 0.16f, 0.18f), materials.Get(MapMaterialId.DarkCover));
            Cube("Left_Frame", root.transform, new Vector3(-1.4f, 1.35f, 0f), new Vector3(0.16f, 1.7f, 0.18f), materials.Get(MapMaterialId.DarkCover));
            Cube("Right_Frame", root.transform, new Vector3(1.4f, 1.35f, 0f), new Vector3(0.16f, 1.7f, 0.18f), materials.Get(MapMaterialId.DarkCover));
            Cube("Center_Mullion", root.transform, new Vector3(0f, 1.35f, -0.01f), new Vector3(0.12f, 1.55f, 0.16f), materials.Get(MapMaterialId.DarkCover));
            return root;
        }

        private static GameObject CreateFloor(MapMaterialLibrary materials, MapMaterialId materialId)
        {
            GameObject root = NewRoot("Floor_Module");
            Cube("Floor", root.transform, Vector3.zero, new Vector3(4f, 0.16f, 4f), materials.Get(materialId));
            return root;
        }

        private static GameObject CreateStairsIndustrial(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Stairs_Industrial");
            for (int i = 0; i < 6; i++)
            {
                Cube("Step_" + (i + 1).ToString("00"), root.transform, new Vector3(0f, 0.1f + i * 0.2f, i * 0.42f), new Vector3(2.6f, 0.2f + i * 0.2f, 0.42f), materials.Get(MapMaterialId.DarkCover));
            }

            Cube("Left_Stringer", root.transform, new Vector3(-1.42f, 0.75f, 1.15f), new Vector3(0.14f, 1.4f, 2.8f), materials.Get(MapMaterialId.Pipe));
            Cube("Right_Stringer", root.transform, new Vector3(1.42f, 0.75f, 1.15f), new Vector3(0.14f, 1.4f, 2.8f), materials.Get(MapMaterialId.Pipe));
            return root;
        }

        private static GameObject CreateRailingIndustrial(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Railing_Industrial");
            Cube("Top_Rail", root.transform, new Vector3(0f, 1.1f, 0f), new Vector3(4f, 0.12f, 0.12f), materials.Get(MapMaterialId.Pipe));
            Cube("Mid_Rail", root.transform, new Vector3(0f, 0.62f, 0f), new Vector3(4f, 0.10f, 0.10f), materials.Get(MapMaterialId.Pipe));
            for (int i = 0; i < 5; i++)
            {
                Cube("Post_" + (i + 1).ToString("00"), root.transform, new Vector3(-2f + i, 0.55f, 0f), new Vector3(0.10f, 1.1f, 0.10f), materials.Get(MapMaterialId.Pipe));
            }

            return root;
        }

        private static GameObject CreateCatwalkStraight(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Catwalk_Straight");
            Cube("Grating_Floor", root.transform, Vector3.zero, new Vector3(4f, 0.18f, 2f), materials.Get(MapMaterialId.MetalGrating));
            Cube("Left_Rail", root.transform, new Vector3(0f, 0.72f, -1.08f), new Vector3(4f, 1.0f, 0.12f), materials.Get(MapMaterialId.Pipe));
            Cube("Right_Rail", root.transform, new Vector3(0f, 0.72f, 1.08f), new Vector3(4f, 1.0f, 0.12f), materials.Get(MapMaterialId.Pipe));
            return root;
        }

        private static GameObject CreateCatwalkCorner(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Catwalk_Corner");
            Cube("Corner_Grating_A", root.transform, new Vector3(0f, 0f, -0.5f), new Vector3(4f, 0.18f, 2f), materials.Get(MapMaterialId.MetalGrating));
            Cube("Corner_Grating_B", root.transform, new Vector3(-1f, 0f, 0.5f), new Vector3(2f, 0.18f, 4f), materials.Get(MapMaterialId.MetalGrating));
            Cube("Outer_Rail_A", root.transform, new Vector3(0f, 0.72f, -1.58f), new Vector3(4f, 1.0f, 0.12f), materials.Get(MapMaterialId.Pipe));
            Cube("Outer_Rail_B", root.transform, new Vector3(-2.08f, 0.72f, 0.5f), new Vector3(0.12f, 1.0f, 4f), materials.Get(MapMaterialId.Pipe));
            return root;
        }

        private static GameObject CreatePipePrefab(MapMaterialLibrary materials, float diameter, float length)
        {
            GameObject root = NewRoot("Pipe");
            GameObject pipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pipe.name = "Pipe_Body";
            pipe.transform.SetParent(root.transform, false);
            pipe.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            pipe.transform.localScale = new Vector3(diameter, length * 0.5f, diameter);
            pipe.GetComponent<Renderer>().sharedMaterial = materials.Get(MapMaterialId.Pipe);
            return root;
        }

        private static GameObject CreateVent(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Vent");
            Cube("Vent_Box", root.transform, Vector3.up * 0.35f, new Vector3(1.4f, 0.7f, 0.45f), materials.Get(MapMaterialId.DarkCover));
            for (int i = 0; i < 5; i++)
            {
                Cube("Louver_" + (i + 1).ToString("00"), root.transform, new Vector3(0f, 0.12f + i * 0.12f, -0.25f), new Vector3(1.2f, 0.035f, 0.05f), materials.Get(MapMaterialId.Pipe));
            }

            return root;
        }

        private static GameObject CreateGenerator(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("Generator");
            Cube("Generator_Base", root.transform, Vector3.up * 0.3f, new Vector3(2.4f, 0.6f, 1.5f), materials.Get(MapMaterialId.DarkCover));
            Cube("Generator_Body", root.transform, Vector3.up * 1.0f, new Vector3(2.0f, 1.2f, 1.2f), materials.Get(MapMaterialId.Pipe));
            Cube("Warning_Panel", root.transform, new Vector3(0f, 1.05f, -0.63f), new Vector3(1.4f, 0.45f, 0.06f), materials.Get(MapMaterialId.WarningStripe));
            return root;
        }

        private static GameObject CreateControlPanel(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("ControlPanel");
            Cube("Panel_Body", root.transform, Vector3.up * 0.9f, new Vector3(1.4f, 1.8f, 0.55f), materials.Get(MapMaterialId.DarkCover));
            Cube("Screen", root.transform, new Vector3(0f, 1.25f, -0.31f), new Vector3(1.05f, 0.55f, 0.06f), materials.Get(MapMaterialId.LightCool));
            Cube("Button_Row", root.transform, new Vector3(0f, 0.65f, -0.32f), new Vector3(1.0f, 0.16f, 0.06f), materials.Get(MapMaterialId.Objective));
            return root;
        }

        private static GameObject CreateConcreteCover(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("ConcreteCover");
            Cube("Barrier", root.transform, Vector3.up * 0.55f, new Vector3(2.6f, 1.1f, 0.75f), materials.Get(MapMaterialId.LowCover));
            Cube("Black_Base", root.transform, new Vector3(0f, 0.12f, 0f), new Vector3(2.8f, 0.24f, 0.9f), materials.Get(MapMaterialId.DarkCover));
            return root;
        }

        private static GameObject CreateCargoContainer(MapMaterialLibrary materials)
        {
            GameObject root = NewRoot("CargoContainer");
            Cube("Container_Body", root.transform, Vector3.up, new Vector3(6.0f, 2.0f, 2.4f), materials.Get(MapMaterialId.RightCoverBox));
            for (int i = 0; i < 7; i++)
            {
                float x = -2.7f + i * 0.9f;
                Cube("Vertical_Rib_" + i.ToString("00"), root.transform, new Vector3(x, 1.03f, -1.24f), new Vector3(0.10f, 2.05f, 0.08f), materials.Get(MapMaterialId.DarkCover));
                Cube("Back_Rib_" + i.ToString("00"), root.transform, new Vector3(x, 1.03f, 1.24f), new Vector3(0.10f, 2.05f, 0.08f), materials.Get(MapMaterialId.DarkCover));
            }

            Cube("Door_Frame_L", root.transform, new Vector3(-3.04f, 1.0f, 0f), new Vector3(0.10f, 2.1f, 2.55f), materials.Get(MapMaterialId.DarkCover));
            Cube("Door_Frame_R", root.transform, new Vector3(3.04f, 1.0f, 0f), new Vector3(0.10f, 2.1f, 2.55f), materials.Get(MapMaterialId.DarkCover));
            Cube("Container_Label", root.transform, new Vector3(0f, 1.45f, -1.29f), new Vector3(1.4f, 0.36f, 0.06f), materials.Get(MapMaterialId.SignPanel));
            return root;
        }

        private static GameObject NewRoot(string name)
        {
            return new GameObject(name);
        }

        private static void Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);
        }

        private static void SavePrefab(string name, GameObject prefabRoot)
        {
            string path = $"{MapConstants.EnvironmentPrefabFolder}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
            Object.DestroyImmediate(prefabRoot);
        }

        private static void EnsureFolder(string parent, string child)
        {
            string fullPath = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
