using System;
using UnityEngine;

namespace TwoVsTwoFPSMap
{
    public enum MapMaterialId
    {
        Floor,
        GridLine,
        Wall,
        DarkCover,
        LowCover,
        CenterPlatform,
        CenterPillar,
        RightCoverBox,
        TeamA,
        TeamB,
        Objective,
        PlasterTrim,
        RoofTile,
        Vine,
        Grass,
        Cable,
        BannerRed,
        BannerBlue,
        Door,
        Pipe,
        WarehouseFloor,
        Asphalt,
        CleanFloor,
        UndergroundFloor,
        MetalGrating,
        Glass,
        WarningStripe,
        SignPanel,
        LightWarm,
        LightCool
    }

    [Serializable]
    public struct WallData
    {
        public string Name;
        public Vector3 Position;
        public Vector3 Scale;
        public float Yaw;
        public MapMaterialId MaterialId;

        public WallData(string name, Vector3 position, Vector3 scale, MapMaterialId materialId = MapMaterialId.Wall, float yaw = 0f)
        {
            Name = name;
            Position = position;
            Scale = scale;
            Yaw = yaw;
            MaterialId = materialId;
        }
    }

    [Serializable]
    public struct CoverData
    {
        public string Name;
        public Vector3 Position;
        public Vector3 Scale;
        public float Yaw;
        public MapMaterialId MaterialId;

        public CoverData(string name, Vector3 position, Vector3 scale, MapMaterialId materialId, float yaw = 0f)
        {
            Name = name;
            Position = position;
            Scale = scale;
            Yaw = yaw;
            MaterialId = materialId;
        }
    }

    [Serializable]
    public struct StairData
    {
        public string Name;
        public Vector3 BottomCenter;
        public Vector3 DirectionToTop;
        public float Width;
        public float Depth;
        public float Height;
        public int StepCount;

        public StairData(string name, Vector3 bottomCenter, Vector3 directionToTop, float width, float depth, float height, int stepCount)
        {
            Name = name;
            BottomCenter = bottomCenter;
            DirectionToTop = directionToTop;
            Width = width;
            Depth = depth;
            Height = height;
            StepCount = stepCount;
        }
    }

    public static class MapConstants
    {
        public const string RootName = "MAP";
        public const string LegacyRootName = "Generated_2v2_Map";
        public const string MaterialFolder = "Assets/Materials/MapGreybox";
        public const string EnvironmentPrefabFolder = "Assets/Prefabs/Environment";

        public const float MapWidth = 70f;
        public const float MapLength = 42f;
        public const float FloorThickness = 0.2f;
        public const float WallHeight = 3f;
        public const float WallThickness = 0.45f;
        public const float FullCoverHeight = 2.25f;
        public const float LowCoverHeight = 1.1f;
        public const float CenterHeight = 0.7f;
        public const float CenterSize = 11.5f;

        public static readonly Vector3 TeamASpawn1 = new Vector3(31.5f, 0f, 9.5f);
        public static readonly Vector3 TeamASpawn2 = new Vector3(31.5f, 0f, -9.5f);
        public static readonly Vector3 TeamBSpawn1 = new Vector3(-31.5f, 0f, 9.5f);
        public static readonly Vector3 TeamBSpawn2 = new Vector3(-31.5f, 0f, -9.5f);
    }
}
