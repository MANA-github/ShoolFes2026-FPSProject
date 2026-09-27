using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TwoVsTwoFPSMap
{
    public sealed class MapMaterialLibrary
    {
        private readonly Dictionary<MapMaterialId, Material> materials;

        public MapMaterialLibrary(Dictionary<MapMaterialId, Material> materials)
        {
            this.materials = materials;
        }

        public Material Get(MapMaterialId id)
        {
            return materials[id];
        }
    }

    public static class MapMaterialGenerator
    {
        private const string TextureFolder = "Assets/Materials/MapGreybox/Textures";

        private enum TexturePattern
        {
            ConcreteTiles,
            WallPanels,
            MetalPanels,
            SoftPanels,
            PlatformTiles,
            PaintedPillar,
            CrateStripes,
            SpawnPad,
            Objective,
            TrimPlaster,
            RoofTiles,
            LeafNoise,
            GrassBlades,
            CableRubber,
            ClothBanner,
            DoorPanel,
            PipeMetal
            ,
            Asphalt,
            Glass,
            Warning,
            SignPanel,
            Emissive
        }

        public static MapMaterialLibrary CreateOrLoadMaterials()
        {
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets/Materials", "MapGreybox");
            EnsureFolder(MapConstants.MaterialFolder, "Textures");

            var result = new Dictionary<MapMaterialId, Material>
            {
                { MapMaterialId.Floor, CreateOrUpdate("M_Floor", new Color(0.43f, 0.45f, 0.43f), TexturePattern.ConcreteTiles, new Vector2(12f, 8f), 0.24f) },
                { MapMaterialId.GridLine, CreateOrUpdate("M_GridLine", new Color(0.25f, 0.27f, 0.26f), TexturePattern.SoftPanels, new Vector2(1f, 1f), 0.16f) },
                { MapMaterialId.Wall, CreateOrUpdate("M_Wall", new Color(0.62f, 0.45f, 0.39f), TexturePattern.WallPanels, new Vector2(2.5f, 1.5f), 0.26f) },
                { MapMaterialId.DarkCover, CreateOrUpdate("M_DarkCover", new Color(0.18f, 0.22f, 0.24f), TexturePattern.MetalPanels, new Vector2(1.5f, 1f), 0.46f) },
                { MapMaterialId.LowCover, CreateOrUpdate("M_LowCover", new Color(0.54f, 0.57f, 0.52f), TexturePattern.SoftPanels, new Vector2(1.5f, 1f), 0.25f) },
                { MapMaterialId.CenterPlatform, CreateOrUpdate("M_CenterPlatform", new Color(0.39f, 0.42f, 0.40f), TexturePattern.PlatformTiles, new Vector2(3f, 3f), 0.34f) },
                { MapMaterialId.CenterPillar, CreateOrUpdate("M_CenterPillar", new Color(0.91f, 0.68f, 0.18f), TexturePattern.PaintedPillar, new Vector2(1.25f, 1.25f), 0.30f) },
                { MapMaterialId.RightCoverBox, CreateOrUpdate("M_RightCoverBox", new Color(0.70f, 0.29f, 0.22f), TexturePattern.CrateStripes, new Vector2(1f, 1f), 0.42f) },
                { MapMaterialId.TeamA, CreateOrUpdate("M_TeamA", new Color(0.88f, 0.22f, 0.20f), TexturePattern.SpawnPad, new Vector2(1f, 1f), 0.36f) },
                { MapMaterialId.TeamB, CreateOrUpdate("M_TeamB", new Color(0.12f, 0.47f, 0.72f), TexturePattern.SpawnPad, new Vector2(1f, 1f), 0.36f) },
                { MapMaterialId.Objective, CreateOrUpdate("M_Objective", new Color(1.00f, 0.55f, 0.10f), TexturePattern.Objective, new Vector2(1f, 1f), 0.48f) },
                { MapMaterialId.PlasterTrim, CreateOrUpdate("M_PlasterTrim", new Color(0.76f, 0.69f, 0.59f), TexturePattern.TrimPlaster, new Vector2(2f, 1f), 0.20f) },
                { MapMaterialId.RoofTile, CreateOrUpdate("M_RoofTile", new Color(0.34f, 0.28f, 0.24f), TexturePattern.RoofTiles, new Vector2(2f, 1f), 0.32f) },
                { MapMaterialId.Vine, CreateOrUpdate("M_Vine", new Color(0.19f, 0.37f, 0.18f), TexturePattern.LeafNoise, new Vector2(1f, 1f), 0.18f) },
                { MapMaterialId.Grass, CreateOrUpdate("M_Grass", new Color(0.24f, 0.39f, 0.20f), TexturePattern.GrassBlades, new Vector2(1f, 1f), 0.18f) },
                { MapMaterialId.Cable, CreateOrUpdate("M_Cable", new Color(0.06f, 0.06f, 0.06f), TexturePattern.CableRubber, new Vector2(1f, 1f), 0.45f) },
                { MapMaterialId.BannerRed, CreateOrUpdate("M_BannerRed", new Color(0.72f, 0.18f, 0.17f), TexturePattern.ClothBanner, new Vector2(1f, 1f), 0.25f) },
                { MapMaterialId.BannerBlue, CreateOrUpdate("M_BannerBlue", new Color(0.13f, 0.44f, 0.58f), TexturePattern.ClothBanner, new Vector2(1f, 1f), 0.25f) },
                { MapMaterialId.Door, CreateOrUpdate("M_Door", new Color(0.55f, 0.43f, 0.32f), TexturePattern.DoorPanel, new Vector2(1.5f, 1f), 0.32f) },
                { MapMaterialId.Pipe, CreateOrUpdate("M_Pipe", new Color(0.20f, 0.21f, 0.20f), TexturePattern.PipeMetal, new Vector2(1f, 1f), 0.45f) },
                { MapMaterialId.WarehouseFloor, CreateOrUpdate("M_WarehouseFloor", new Color(0.50f, 0.49f, 0.43f), TexturePattern.ConcreteTiles, new Vector2(8f, 8f), 0.22f) },
                { MapMaterialId.Asphalt, CreateOrUpdate("M_Asphalt", new Color(0.12f, 0.13f, 0.13f), TexturePattern.Asphalt, new Vector2(8f, 4f), 0.12f) },
                { MapMaterialId.CleanFloor, CreateOrUpdate("M_CleanFloor", new Color(0.30f, 0.36f, 0.39f), TexturePattern.PlatformTiles, new Vector2(4f, 4f), 0.38f) },
                { MapMaterialId.UndergroundFloor, CreateOrUpdate("M_UndergroundFloor", new Color(0.20f, 0.21f, 0.19f), TexturePattern.MetalPanels, new Vector2(4f, 2f), 0.28f) },
                { MapMaterialId.MetalGrating, CreateOrUpdate("M_MetalGrating", new Color(0.12f, 0.15f, 0.16f), TexturePattern.MetalPanels, new Vector2(2f, 6f), 0.48f) },
                { MapMaterialId.Glass, CreateOrUpdate("M_Glass", new Color(0.36f, 0.58f, 0.68f), TexturePattern.Glass, new Vector2(1f, 1f), 0.70f) },
                { MapMaterialId.WarningStripe, CreateOrUpdate("M_WarningStripe", new Color(0.95f, 0.72f, 0.08f), TexturePattern.Warning, new Vector2(1f, 1f), 0.24f) },
                { MapMaterialId.SignPanel, CreateOrUpdate("M_SignPanel", new Color(0.88f, 0.90f, 0.84f), TexturePattern.SignPanel, new Vector2(1f, 1f), 0.18f) },
                { MapMaterialId.LightWarm, CreateOrUpdate("M_LightWarm", new Color(1.00f, 0.80f, 0.42f), TexturePattern.Emissive, new Vector2(1f, 1f), 0.60f) },
                { MapMaterialId.LightCool, CreateOrUpdate("M_LightCool", new Color(0.58f, 0.78f, 1.00f), TexturePattern.Emissive, new Vector2(1f, 1f), 0.60f) }
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return new MapMaterialLibrary(result);
        }

        private static Material CreateOrUpdate(string materialName, Color color, TexturePattern pattern, Vector2 textureScale, float smoothness)
        {
            Texture2D texture = CreateOrUpdateTexture(materialName + "_Albedo", color, pattern);
            string path = $"{MapConstants.MaterialFolder}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(FindUsableShader());
                AssetDatabase.CreateAsset(material, path);
            }

            material.color = color;
            SetColor(material, "_Color", color);
            SetColor(material, "_BaseColor", color);
            SetTexture(material, "_MainTex", texture, textureScale);
            SetTexture(material, "_BaseMap", texture, textureScale);
            SetFloat(material, "_Glossiness", smoothness);
            SetFloat(material, "_Smoothness", smoothness);
            SetFloat(material, "_Metallic", pattern == TexturePattern.MetalPanels || pattern == TexturePattern.CrateStripes ? 0.18f : 0f);
            if (pattern == TexturePattern.Glass)
            {
                SetFloat(material, "_AlphaClip", 0f);
                material.color = new Color(color.r, color.g, color.b, 0.42f);
                SetColor(material, "_Color", material.color);
                SetColor(material, "_BaseColor", material.color);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D CreateOrUpdateTexture(string textureName, Color baseColor, TexturePattern pattern)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
            texture.name = textureName;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, EvaluatePixel(x, y, size, baseColor, pattern));
                }
            }

            texture.Apply(true, false);

            string path = $"{TextureFolder}/{textureName}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Color EvaluatePixel(int x, int y, int size, Color baseColor, TexturePattern pattern)
        {
            float noise = Noise01(x, y);
            Color color = Adjust(baseColor, Mathf.Lerp(-0.055f, 0.055f, noise));

            switch (pattern)
            {
                case TexturePattern.ConcreteTiles:
                    color = ApplyGrid(color, x, y, 64, 3, -0.20f);
                    color = ApplyGrid(color, x + 11, y + 19, 16, 1, -0.035f);
                    break;
                case TexturePattern.WallPanels:
                    color = ApplyGrid(color, x, y, 96, 4, -0.22f);
                    color = ApplyLine(color, y, 30, 2, 0.08f);
                    color = ApplyLine(color, y, 210, 2, -0.10f);
                    break;
                case TexturePattern.MetalPanels:
                    color = ApplyGrid(color, x, y, 64, 2, -0.16f);
                    color = ApplyDiagonalStripe(color, x, y, 48, 4, 0.12f);
                    break;
                case TexturePattern.SoftPanels:
                    color = ApplyGrid(color, x, y, 80, 2, -0.12f);
                    color = ApplyLine(color, x, 128, 2, 0.06f);
                    break;
                case TexturePattern.PlatformTiles:
                    color = ApplyGrid(color, x, y, 48, 3, -0.18f);
                    color = ApplyDiagonalStripe(color, x, y, 96, 3, 0.08f);
                    break;
                case TexturePattern.PaintedPillar:
                    color = ApplyGrid(color, x, y, 80, 2, -0.14f);
                    color = ApplyDiagonalStripe(color, x, y, 38, 7, 0.10f);
                    color = ApplyDiagonalStripe(color, x + 18, y, 38, 7, -0.09f);
                    break;
                case TexturePattern.CrateStripes:
                    color = ApplyGrid(color, x, y, 64, 3, -0.18f);
                    color = ApplyDiagonalStripe(color, x, y, 36, 9, 0.16f);
                    color = ApplyDiagonalStripe(color, x + 16, y, 36, 4, -0.12f);
                    break;
                case TexturePattern.SpawnPad:
                    color = ApplyRing(color, x, y, size, 74f, 92f, 0.20f);
                    color = ApplyRing(color, x, y, size, 98f, 104f, -0.16f);
                    break;
                case TexturePattern.Objective:
                    color = ApplyRing(color, x, y, size, 46f, 92f, 0.12f);
                    color = ApplyDiagonalStripe(color, x, y, 34, 6, 0.12f);
                    break;
                case TexturePattern.TrimPlaster:
                    color = ApplyGrid(color, x, y, 128, 3, -0.10f);
                    color = ApplyLine(color, y, 52, 2, 0.08f);
                    break;
                case TexturePattern.RoofTiles:
                    color = ApplyGrid(color, x, y, 48, 3, -0.18f);
                    color = ApplyLine(color, y, 24, 2, 0.10f);
                    color = ApplyLine(color, y, 72, 2, -0.10f);
                    break;
                case TexturePattern.LeafNoise:
                    color = ApplyDiagonalStripe(color, x, y, 23, 4, 0.10f);
                    color = ApplyDiagonalStripe(color, x + 9, y, 29, 3, -0.08f);
                    break;
                case TexturePattern.GrassBlades:
                    color = ApplyLine(color, x, 32, 2, 0.10f);
                    color = ApplyLine(color, x, 96, 2, -0.08f);
                    color = ApplyLine(color, x, 172, 2, 0.08f);
                    break;
                case TexturePattern.CableRubber:
                    color = ApplyLine(color, y, 128, 6, 0.05f);
                    break;
                case TexturePattern.ClothBanner:
                    color = ApplyGrid(color, x, y, 32, 1, -0.08f);
                    color = ApplyDiagonalStripe(color, x, y, 64, 2, 0.05f);
                    break;
                case TexturePattern.DoorPanel:
                    color = ApplyGrid(color, x, y, 80, 4, -0.16f);
                    color = ApplyLine(color, y, 52, 2, 0.08f);
                    color = ApplyLine(color, y, 128, 2, -0.08f);
                    break;
                case TexturePattern.PipeMetal:
                    color = ApplyLine(color, x, 96, 2, 0.07f);
                    color = ApplyLine(color, x, 164, 2, -0.08f);
                    break;
                case TexturePattern.Asphalt:
                    color = Adjust(color, Mathf.Lerp(-0.05f, 0.04f, Noise01(x + 41, y + 17)));
                    color = ApplyLine(color, y, 52, 1, 0.04f);
                    color = ApplyLine(color, y, 198, 1, -0.05f);
                    break;
                case TexturePattern.Glass:
                    color = ApplyDiagonalStripe(color, x, y, 54, 2, 0.08f);
                    color = ApplyLine(color, x, 126, 2, 0.10f);
                    break;
                case TexturePattern.Warning:
                    color = ApplyDiagonalStripe(color, x, y, 32, 12, -0.28f);
                    break;
                case TexturePattern.SignPanel:
                    color = ApplyGrid(color, x, y, 128, 2, -0.08f);
                    color = ApplyLine(color, y, 36, 2, -0.12f);
                    break;
                case TexturePattern.Emissive:
                    color = ApplyLine(color, y, 128, 24, 0.10f);
                    break;
            }

            return new Color(color.r, color.g, color.b, 1f);
        }

        private static Color ApplyGrid(Color color, int x, int y, int interval, int thickness, float amount)
        {
            if (x % interval < thickness || y % interval < thickness)
            {
                return Adjust(color, amount);
            }

            return color;
        }

        private static Color ApplyLine(Color color, int value, int center, int thickness, float amount)
        {
            if (Mathf.Abs(value - center) <= thickness)
            {
                return Adjust(color, amount);
            }

            return color;
        }

        private static Color ApplyDiagonalStripe(Color color, int x, int y, int interval, int thickness, float amount)
        {
            int v = PositiveModulo(x + y, interval);
            if (v < thickness)
            {
                return Adjust(color, amount);
            }

            return color;
        }

        private static Color ApplyRing(Color color, int x, int y, int size, float innerRadius, float outerRadius, float amount)
        {
            float center = (size - 1) * 0.5f;
            float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
            if (distance >= innerRadius && distance <= outerRadius)
            {
                return Adjust(color, amount);
            }

            return color;
        }

        private static int PositiveModulo(int value, int modulo)
        {
            return (value % modulo + modulo) % modulo;
        }

        private static float Noise01(int x, int y)
        {
            int n = x * 73856093 ^ y * 19349663;
            n = (n << 13) ^ n;
            return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f;
        }

        private static Color Adjust(Color color, float amount)
        {
            return new Color(
                Mathf.Clamp01(color.r + amount),
                Mathf.Clamp01(color.g + amount),
                Mathf.Clamp01(color.b + amount),
                color.a);
        }

        private static void SetColor(Material material, string propertyName, Color color)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetColor(propertyName, color);
            }
        }

        private static void SetTexture(Material material, string propertyName, Texture texture, Vector2 scale)
        {
            if (!material.HasProperty(propertyName))
            {
                return;
            }

            material.SetTexture(propertyName, texture);
            material.SetTextureScale(propertyName, scale);
        }

        private static void SetFloat(Material material, string propertyName, float value)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetFloat(propertyName, value);
            }
        }

        private static Shader FindUsableShader()
        {
            return Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("HDRP/Lit")
                ?? Shader.Find("Standard");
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
