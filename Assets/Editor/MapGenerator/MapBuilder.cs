using UnityEditor;
using UnityEngine;

namespace TwoVsTwoFPSMap
{
    public sealed class MapBuilder
    {
        private readonly MapMaterialLibrary materials;

        public MapBuilder(MapMaterialLibrary materials)
        {
            this.materials = materials;
        }

        public GameObject Build()
        {
            GameObject root = new GameObject(MapConstants.RootName);
            root.transform.position = Vector3.zero;

            Transform architecture = CreateGroup("Architecture", root.transform);
            Transform gameplay = CreateGroup("Gameplay", root.transform);
            Transform lighting = CreateGroup("Lighting", root.transform);
            Transform blockoutReference = CreateGroup("BlockoutReference", root.transform);

            Transform spawnPoints = CreateGroup("Spawn", gameplay);
            Transform gameplayObjective = CreateGroup("Objective", gameplay);
            Transform gameplayCover = CreateGroup("Cover", gameplay);

            BuildFloorAndOuterWalls(architecture);
            BuildCenterObjective(gameplayObjective, gameplayCover);
            BuildLaneCover(gameplayCover);
            BuildSpawnPoints(spawnPoints, gameplayCover);
            BuildLighting(lighting);
            BuildNavigation(gameplay);
            BuildBlockoutReference(blockoutReference);

            return root;
        }

        private void BuildFloorAndOuterWalls(Transform parent)
        {
            Transform floor = CreateGroup("Floor", parent);
            CreateCube("Floor_Main_Unified", floor, new Vector3(0f, -MapConstants.FloorThickness * 0.5f, 0f), new Vector3(MapConstants.MapWidth, MapConstants.FloorThickness, MapConstants.MapLength), MapMaterialId.Floor);

            for (float x = -32.5f; x <= 32.5f; x += 2.5f)
            {
                CreateCube("Grid_X_" + x.ToString("0.0"), floor, new Vector3(x, 0.015f, 0f), new Vector3(0.035f, 0.025f, MapConstants.MapLength), MapMaterialId.GridLine, 0f, false);
            }

            for (float z = -20f; z <= 20f; z += 2.5f)
            {
                CreateCube("Grid_Z_" + z.ToString("0.0"), floor, new Vector3(0f, 0.018f, z), new Vector3(MapConstants.MapWidth, 0.025f, 0.035f), MapMaterialId.GridLine, 0f, false);
            }

            Transform walls = CreateGroup("OuterWalls", parent);
            BuildWallArray(walls, new[]
            {
                new WallData("OuterWall_North_BackAlley", new Vector3(0f, 1.65f, 21.25f), new Vector3(70.8f, 3.3f, 0.55f)),
                new WallData("OuterWall_South_ServiceYard", new Vector3(0f, 1.65f, -21.25f), new Vector3(70.8f, 3.3f, 0.55f)),
                new WallData("OuterWall_West_BSide", new Vector3(-35.25f, 1.65f, 0f), new Vector3(0.55f, 3.3f, 42.8f)),
                new WallData("OuterWall_East_ASide", new Vector3(35.25f, 1.65f, 0f), new Vector3(0.55f, 3.3f, 42.8f))
            });

            // Keep route readability in the cover layout itself; long colored floor strips read as debug artifacts.
        }

        private void BuildMajorAreas(Transform parent)
        {
            Transform warehouse = CreateGroup("B_Side_Warehouse_LoadingYard", parent);
            BuildWarehouse(warehouse);

            Transform control = CreateGroup("A_Side_Control_Plaza_Generator", parent);
            BuildControlSide(control);

            Transform lanes = CreateGroup("LaneDividers_And_Chokes", parent);
            BuildWallArray(lanes, new[]
            {
                new WallData("BackAlley_B_StackRoom_Wall", new Vector3(-22f, 1.45f, 13.8f), new Vector3(0.55f, 2.9f, 8.0f)),
                new WallData("BackAlley_B_StackRoom_Return", new Vector3(-18.4f, 1.45f, 10.0f), new Vector3(7.6f, 2.9f, 0.55f)),
                new WallData("ServiceCorridor_Left_Block", new Vector3(-7.0f, 1.45f, 14.2f), new Vector3(0.55f, 2.9f, 6.8f)),
                new WallData("ServiceCorridor_Right_Block", new Vector3(7.0f, 1.45f, 14.2f), new Vector3(0.55f, 2.9f, 6.8f)),
                new WallData("BackAlley_A_Return", new Vector3(19.2f, 1.45f, 14.6f), new Vector3(8.0f, 2.9f, 0.55f)),
                new WallData("CenterLeft_Choke_WarehouseSide", new Vector3(-15.2f, 1.35f, 2.7f), new Vector3(0.55f, 2.7f, 7.6f)),
                new WallData("CenterLeft_Connector_Return", new Vector3(-19.0f, 1.35f, -1.2f), new Vector3(7.6f, 2.7f, 0.55f)),
                new WallData("CenterRight_Choke_PlazaSide", new Vector3(15.2f, 1.35f, -1.4f), new Vector3(0.55f, 2.7f, 8.0f)),
                new WallData("CenterRight_Connector_Return", new Vector3(19.0f, 1.35f, 2.2f), new Vector3(7.6f, 2.7f, 0.55f)),
                new WallData("LowerB_Connector_L", new Vector3(-20.5f, 1.25f, -8.2f), new Vector3(8.0f, 2.5f, 0.55f)),
                new WallData("LowerA_Connector_L", new Vector3(20.5f, 1.25f, -8.2f), new Vector3(8.0f, 2.5f, 0.55f))
            });
        }

        private void BuildWarehouse(Transform parent)
        {
            BuildWallArray(parent, new[]
            {
                new WallData("Warehouse_NorthWall", new Vector3(-27.3f, 1.45f, 13.0f), new Vector3(10.8f, 2.9f, 0.55f)),
                new WallData("Warehouse_WestWall", new Vector3(-32.4f, 1.45f, 7.4f), new Vector3(0.55f, 2.9f, 11.4f)),
                new WallData("Warehouse_SouthWall_A", new Vector3(-30.2f, 1.45f, 1.8f), new Vector3(4.5f, 2.9f, 0.55f)),
                new WallData("Warehouse_SouthWall_B", new Vector3(-24.0f, 1.45f, 1.8f), new Vector3(3.2f, 2.9f, 0.55f)),
                new WallData("Warehouse_EastReturn", new Vector3(-22.0f, 1.45f, 5.8f), new Vector3(0.55f, 2.9f, 5.2f)),
                new WallData("LoadingYard_NorthLowWall", new Vector3(-27.0f, 0.7f, -7.3f), new Vector3(10.0f, 1.4f, 0.55f), MapMaterialId.LowCover),
                new WallData("LoadingYard_WestWall", new Vector3(-32.2f, 1.35f, -12.6f), new Vector3(0.55f, 2.7f, 7.6f)),
                new WallData("LoadingYard_SouthReturn", new Vector3(-28.4f, 1.35f, -16.2f), new Vector3(7.6f, 2.7f, 0.55f))
            });

            CreateCube("Warehouse_Roof_Slab", parent, new Vector3(-27.6f, 3.05f, 7.5f), new Vector3(11.0f, 0.22f, 11.6f), MapMaterialId.RoofTile, 0f, false);
            CreateCube("Warehouse_Door_Blue", parent, new Vector3(-21.72f, 1.05f, 9.1f), new Vector3(0.12f, 2.1f, 2.2f), MapMaterialId.TeamB, 0f, false);
            CreateCube("LoadingYard_RedContainer", parent, new Vector3(-28.6f, 1.0f, -18.3f), new Vector3(8.6f, 2.0f, 2.3f), MapMaterialId.RightCoverBox);
            CreateCube("LoadingYard_Truck_Block", parent, new Vector3(-21.8f, 0.9f, -14.4f), new Vector3(3.6f, 1.8f, 2.0f), MapMaterialId.DarkCover);
        }

        private void BuildControlSide(Transform parent)
        {
            BuildWallArray(parent, new[]
            {
                new WallData("ControlRoom_NorthWall", new Vector3(27.0f, 1.45f, 15.4f), new Vector3(11.2f, 2.9f, 0.55f)),
                new WallData("ControlRoom_EastWall", new Vector3(32.4f, 1.45f, 10.1f), new Vector3(0.55f, 2.9f, 10.8f)),
                new WallData("ControlRoom_SouthWall_A", new Vector3(29.6f, 1.45f, 4.8f), new Vector3(5.0f, 2.9f, 0.55f)),
                new WallData("ControlRoom_SouthWall_B", new Vector3(22.8f, 1.45f, 4.8f), new Vector3(3.0f, 2.9f, 0.55f)),
                new WallData("ControlRoom_WestReturn", new Vector3(21.7f, 1.45f, 9.0f), new Vector3(0.55f, 2.9f, 6.0f)),
                new WallData("Plaza_ScreenWall_N", new Vector3(24.0f, 1.35f, 1.2f), new Vector3(0.55f, 2.7f, 6.8f)),
                new WallData("Plaza_ScreenWall_S", new Vector3(24.0f, 1.35f, -7.7f), new Vector3(0.55f, 2.7f, 5.2f)),
                new WallData("GeneratorRoom_NorthWall", new Vector3(28.0f, 1.35f, -9.6f), new Vector3(9.4f, 2.7f, 0.55f)),
                new WallData("GeneratorRoom_EastWall", new Vector3(32.5f, 1.35f, -14.2f), new Vector3(0.55f, 2.7f, 8.8f)),
                new WallData("GeneratorRoom_SouthReturn", new Vector3(28.6f, 1.35f, -18.2f), new Vector3(7.8f, 2.7f, 0.55f))
            });

            CreateCube("ControlRoom_Roof_Slab", parent, new Vector3(27.0f, 3.05f, 10.2f), new Vector3(11.4f, 0.22f, 10.6f), MapMaterialId.RoofTile, 0f, false);
            CreateCube("ControlRoom_Red_Door", parent, new Vector3(21.42f, 1.05f, 12.4f), new Vector3(0.12f, 2.1f, 2.0f), MapMaterialId.TeamA, 0f, false);
            CreateCube("GeneratorRoom_Yellow_Door", parent, new Vector3(24.6f, 1.05f, -9.32f), new Vector3(2.1f, 2.1f, 0.12f), MapMaterialId.CenterPillar, 0f, false);
        }

        private void BuildCenterObjective(Transform parent, Transform coverParent)
        {
            CreateCube("Objective_RaisedPlatform", parent, new Vector3(0f, MapConstants.CenterHeight * 0.5f, 0f), new Vector3(14.5f, MapConstants.CenterHeight, 10.8f), MapMaterialId.CenterPlatform);
            CreateCube("Objective_HazardRing_North", parent, new Vector3(0f, 0.74f, 5.3f), new Vector3(14.2f, 0.08f, 0.18f), MapMaterialId.Objective, 0f, false);
            CreateCube("Objective_HazardRing_South", parent, new Vector3(0f, 0.74f, -5.3f), new Vector3(14.2f, 0.08f, 0.18f), MapMaterialId.Objective, 0f, false);
            CreateCube("Objective_HazardRing_East", parent, new Vector3(7.1f, 0.74f, 0f), new Vector3(0.18f, 0.08f, 10.6f), MapMaterialId.Objective, 0f, false);
            CreateCube("Objective_HazardRing_West", parent, new Vector3(-7.1f, 0.74f, 0f), new Vector3(0.18f, 0.08f, 10.6f), MapMaterialId.Objective, 0f, false);
            CreateCylinder("CentralObjective", parent, new Vector3(0f, 0f, 0f), 2.4f, 0.24f, MapConstants.CenterHeight, MapMaterialId.Objective);

            float pillarY = MapConstants.CenterHeight + 1.2f;
            CreateCube("Objective_Pillar_NW", coverParent, new Vector3(-5.1f, pillarY, 3.6f), new Vector3(1.6f, 2.4f, 1.6f), MapMaterialId.CenterPillar);
            CreateCube("Objective_Pillar_NE", coverParent, new Vector3(5.1f, pillarY, 3.6f), new Vector3(1.6f, 2.4f, 1.6f), MapMaterialId.CenterPillar);
            CreateCube("Objective_Pillar_SW", coverParent, new Vector3(-5.1f, pillarY, -3.6f), new Vector3(1.6f, 2.4f, 1.6f), MapMaterialId.CenterPillar);
            CreateCube("Objective_Pillar_SE", coverParent, new Vector3(5.1f, pillarY, -3.6f), new Vector3(1.6f, 2.4f, 1.6f), MapMaterialId.CenterPillar);
            CreateCube("Objective_LowCover_W", coverParent, new Vector3(-2.7f, 1.25f, 0f), new Vector3(2.4f, 1.1f, 1.0f), MapMaterialId.LowCover);
            CreateCube("Objective_LowCover_E", coverParent, new Vector3(2.7f, 1.25f, 0f), new Vector3(2.4f, 1.1f, 1.0f), MapMaterialId.LowCover);

            BuildStairArray(parent, new[]
            {
                new StairData("Objective_Stairs_BSide", new Vector3(-8.9f, 0f, 0f), new Vector3(1f, 0f, 0f), 4.0f, 3.2f, MapConstants.CenterHeight, 5),
                new StairData("Objective_Stairs_ASide", new Vector3(8.9f, 0f, 0f), new Vector3(-1f, 0f, 0f), 4.0f, 3.2f, MapConstants.CenterHeight, 5),
                new StairData("Objective_Stairs_North", new Vector3(0f, 0f, 7.0f), new Vector3(0f, 0f, -1f), 4.8f, 3.0f, MapConstants.CenterHeight, 5),
                new StairData("Objective_Stairs_South", new Vector3(0f, 0f, -7.0f), new Vector3(0f, 0f, 1f), 4.8f, 3.0f, MapConstants.CenterHeight, 5)
            }, MapMaterialId.Wall);
        }

        private void BuildCatwalk(Transform parent, Transform coverParent)
        {
            Transform group = CreateGroup("2F_Catwalk", parent);
            CreateCube("Catwalk_Main_Bridge", group, new Vector3(0f, 2.65f, 7.8f), new Vector3(27.8f, 0.28f, 2.3f), MapMaterialId.DarkCover);
            CreateCube("Catwalk_Left_Landing", group, new Vector3(-15.4f, 2.65f, 7.8f), new Vector3(4.5f, 0.28f, 4.2f), MapMaterialId.DarkCover);
            CreateCube("Catwalk_Right_Landing", group, new Vector3(15.4f, 2.65f, 7.8f), new Vector3(4.5f, 0.28f, 4.2f), MapMaterialId.DarkCover);
            CreateCube("Catwalk_Rail_North", group, new Vector3(0f, 3.1f, 9.1f), new Vector3(27.8f, 0.55f, 0.18f), MapMaterialId.LowCover);
            CreateCube("Catwalk_Rail_South_L", group, new Vector3(-8.0f, 3.1f, 6.5f), new Vector3(9.5f, 0.55f, 0.18f), MapMaterialId.LowCover);
            CreateCube("Catwalk_Rail_South_R", group, new Vector3(8.0f, 3.1f, 6.5f), new Vector3(9.5f, 0.55f, 0.18f), MapMaterialId.LowCover);

            BuildStairArray(group, new[]
            {
                new StairData("Catwalk_Stairs_BSide", new Vector3(-18.6f, 0f, 4.7f), new Vector3(1f, 0f, 0.35f), 3.2f, 7.2f, 2.65f, 9),
                new StairData("Catwalk_Stairs_ASide", new Vector3(18.6f, 0f, 4.7f), new Vector3(-1f, 0f, 0.35f), 3.2f, 7.2f, 2.65f, 9)
            }, MapMaterialId.DarkCover);

            CreateCube("Catwalk_Choke_Crate_B", coverParent, new Vector3(-4.2f, 3.45f, 7.8f), new Vector3(1.6f, 1.3f, 1.4f), MapMaterialId.RightCoverBox);
            CreateCube("Catwalk_Choke_Crate_A", coverParent, new Vector3(4.2f, 3.45f, 7.8f), new Vector3(1.6f, 1.3f, 1.4f), MapMaterialId.RightCoverBox);
        }

        private void BuildUndergroundRoute(Transform geometry, Transform props)
        {
            Transform tunnel = CreateGroup("Underground_Tunnel", geometry);
            CreateCube("Underground_LoweredFloor", tunnel, new Vector3(0f, -0.9f, -14.5f), new Vector3(48f, 0.2f, 5.5f), MapMaterialId.DarkCover);
            CreateCube("Underground_NorthWall", tunnel, new Vector3(0f, 0.15f, -11.65f), new Vector3(48.5f, 1.7f, 0.45f), MapMaterialId.Wall);
            CreateCube("Underground_SouthWall", tunnel, new Vector3(0f, 0.15f, -17.35f), new Vector3(48.5f, 1.7f, 0.45f), MapMaterialId.Wall);
            CreateCube("Underground_Ceiling_Left", tunnel, new Vector3(-12.5f, 1.35f, -14.5f), new Vector3(9f, 0.22f, 5.5f), MapMaterialId.Pipe, 0f, false);
            CreateCube("Underground_Ceiling_Right", tunnel, new Vector3(12.5f, 1.35f, -14.5f), new Vector3(9f, 0.22f, 5.5f), MapMaterialId.Pipe, 0f, false);

            BuildStairArray(tunnel, new[]
            {
                new StairData("Underground_B_EntryStairs", new Vector3(-24.6f, -0.9f, -14.5f), new Vector3(1f, 0f, 0f), 3.2f, 5.2f, 0.9f, 6),
                new StairData("Underground_B_CenterStairs", new Vector3(-9.0f, -0.9f, -14.5f), new Vector3(0f, 0f, 1f), 3.0f, 4.4f, 0.9f, 6),
                new StairData("Underground_A_CenterStairs", new Vector3(9.0f, -0.9f, -14.5f), new Vector3(0f, 0f, 1f), 3.0f, 4.4f, 0.9f, 6),
                new StairData("Underground_A_EntryStairs", new Vector3(24.6f, -0.9f, -14.5f), new Vector3(-1f, 0f, 0f), 3.2f, 5.2f, 0.9f, 6)
            }, MapMaterialId.Wall);

            CreateCube("Underground_MidValveCover", props, new Vector3(0f, -0.25f, -14.4f), new Vector3(2.2f, 1.0f, 1.2f), MapMaterialId.Pipe);
            CreatePipe("Underground_Pipe_North", props, new Vector3(-2f, 0.85f, -11.45f), Vector3.right, 28f, 0.08f);
            CreatePipe("Underground_Pipe_South", props, new Vector3(4f, 0.75f, -17.55f), Vector3.right, 22f, 0.08f);
        }

        private void BuildLaneCover(Transform parent)
        {
            Transform backAlley = CreateGroup("BackAlley_Cover", parent);
            BuildCoverArray(backAlley, new[]
            {
                new CoverData("BackAlley_B_Crates_01", new Vector3(-29.0f, 0.75f, 17.3f), new Vector3(3.4f, 1.5f, 1.5f), MapMaterialId.LowCover),
                new CoverData("BackAlley_B_FullCover", new Vector3(-18.5f, 1.15f, 17.1f), new Vector3(1.3f, 2.3f, 3.2f), MapMaterialId.LowCover),
                new CoverData("ServiceCorridor_Crate_L", new Vector3(-3.2f, 0.8f, 16.4f), new Vector3(2.5f, 1.6f, 1.8f), MapMaterialId.RightCoverBox),
                new CoverData("ServiceCorridor_Crate_R", new Vector3(3.2f, 0.8f, 16.4f), new Vector3(2.5f, 1.6f, 1.8f), MapMaterialId.RightCoverBox),
                new CoverData("BackAlley_A_ForkCover", new Vector3(16.7f, 0.75f, 17.5f), new Vector3(3.4f, 1.5f, 1.4f), MapMaterialId.LowCover),
                new CoverData("BackAlley_A_FullCover", new Vector3(27.6f, 1.15f, 17.1f), new Vector3(1.3f, 2.3f, 3.2f), MapMaterialId.LowCover)
            });

            Transform center = CreateGroup("CenterRoute_Cover", parent);
            BuildCoverArray(center, new[]
            {
                new CoverData("B_Center_Connector_Low", new Vector3(-22.5f, 0.55f, 4.2f), new Vector3(3.4f, 1.1f, 1.0f), MapMaterialId.LowCover),
                new CoverData("B_Center_Connector_Full", new Vector3(-13.0f, 1.15f, -4.6f), new Vector3(1.3f, 2.3f, 3.6f), MapMaterialId.Wall),
                new CoverData("Mid_Cross_Crate_B", new Vector3(-8.3f, 0.85f, -1.5f), new Vector3(2.6f, 1.7f, 1.6f), MapMaterialId.RightCoverBox),
                new CoverData("Mid_Cross_Crate_A", new Vector3(8.3f, 0.85f, 1.6f), new Vector3(2.6f, 1.7f, 1.6f), MapMaterialId.RightCoverBox),
                new CoverData("A_Center_Connector_Full", new Vector3(13.0f, 1.15f, 4.6f), new Vector3(1.3f, 2.3f, 3.6f), MapMaterialId.Wall),
                new CoverData("A_Center_Connector_Low", new Vector3(22.5f, 0.55f, -3.5f), new Vector3(3.4f, 1.1f, 1.0f), MapMaterialId.LowCover)
            });

            Transform lower = CreateGroup("LowerRoute_Cover", parent);
            BuildCoverArray(lower, new[]
            {
                new CoverData("B_Lower_Sandbag_01", new Vector3(-27.0f, 0.48f, -10.5f), new Vector3(3.6f, 0.95f, 1.1f), MapMaterialId.LowCover),
                new CoverData("B_Lower_ContainerPeek", new Vector3(-18.2f, 0.9f, -18.4f), new Vector3(3.8f, 1.8f, 1.7f), MapMaterialId.TeamB),
                new CoverData("LowerRoute_Center_Baffle_L", new Vector3(-3.5f, 0.75f, -15.8f), new Vector3(2.0f, 1.5f, 0.8f), MapMaterialId.LowCover),
                new CoverData("LowerRoute_Center_Baffle_R", new Vector3(3.5f, 0.75f, -13.2f), new Vector3(2.0f, 1.5f, 0.8f), MapMaterialId.LowCover),
                new CoverData("A_Lower_ContainerPeek", new Vector3(18.2f, 0.9f, -18.4f), new Vector3(3.8f, 1.8f, 1.7f), MapMaterialId.TeamA),
                new CoverData("A_Lower_Sandbag_01", new Vector3(27.0f, 0.48f, -10.5f), new Vector3(3.6f, 0.95f, 1.1f), MapMaterialId.LowCover)
            });
        }

        private void BuildSpawnPoints(Transform spawnParent, Transform coverParent)
        {
            CreateSpawn("PlayerSpawn_A1", spawnParent, MapConstants.TeamASpawn1, MapMaterialId.TeamA, -90f);
            CreateSpawn("PlayerSpawn_A2", spawnParent, MapConstants.TeamASpawn2, MapMaterialId.TeamA, -90f);
            CreateSpawn("PlayerSpawn_B1", spawnParent, MapConstants.TeamBSpawn1, MapMaterialId.TeamB, 90f);
            CreateSpawn("PlayerSpawn_B2", spawnParent, MapConstants.TeamBSpawn2, MapMaterialId.TeamB, 90f);

            BuildCoverArray(coverParent, new[]
            {
                new CoverData("A1_SpawnSafety_Screen", new Vector3(28.7f, 1.10f, 9.5f), new Vector3(0.55f, 2.2f, 3.6f), MapMaterialId.Wall),
                new CoverData("A2_SpawnSafety_Screen", new Vector3(28.7f, 1.10f, -9.5f), new Vector3(0.55f, 2.2f, 3.6f), MapMaterialId.Wall),
                new CoverData("B1_SpawnSafety_Screen", new Vector3(-28.7f, 1.10f, 9.5f), new Vector3(0.55f, 2.2f, 3.6f), MapMaterialId.Wall),
                new CoverData("B2_SpawnSafety_Screen", new Vector3(-28.7f, 1.10f, -9.5f), new Vector3(0.55f, 2.2f, 3.6f), MapMaterialId.Wall),
                new CoverData("A_SpawnFork_Low", new Vector3(27.1f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 3.8f), MapMaterialId.TeamA),
                new CoverData("B_SpawnFork_Low", new Vector3(-27.1f, 0.55f, 0f), new Vector3(1.1f, 1.1f, 3.8f), MapMaterialId.TeamB)
            });
        }

        private void BuildIndustrialProps(Transform parent)
        {
            Transform crates = CreateGroup("Crates_Containers_Equipment", parent);
            CreateCrate("Warehouse_CrateStack_01", crates, new Vector3(-29.4f, 0.75f, 9.7f), new Vector3(2.0f, 1.5f, 1.7f), MapMaterialId.RightCoverBox);
            CreateCrate("Warehouse_CrateStack_02", crates, new Vector3(-25.2f, 0.75f, 5.3f), new Vector3(2.2f, 1.5f, 1.7f), MapMaterialId.LowCover);
            CreateCrate("ControlRoom_ServerRack_01", crates, new Vector3(25.2f, 1.2f, 12.1f), new Vector3(1.4f, 2.4f, 1.2f), MapMaterialId.DarkCover);
            CreateCrate("ControlRoom_ServerRack_02", crates, new Vector3(29.3f, 1.2f, 8.2f), new Vector3(1.4f, 2.4f, 1.2f), MapMaterialId.DarkCover);
            CreateCube("ControlRoom_ScreenWall_Glow", crates, new Vector3(31.9f, 1.8f, 10.4f), new Vector3(0.08f, 1.1f, 3.8f), MapMaterialId.TeamA, 0f, false);

            for (int i = 0; i < 3; i++)
            {
                CreateCylinder("GeneratorRoom_Generator_" + (i + 1).ToString("00"), crates, new Vector3(27.0f + i * 2.5f, 0f, -14.2f), 0.95f, 1.6f, 0f, MapMaterialId.Pipe);
                CreateCube("GeneratorRoom_Base_" + (i + 1).ToString("00"), crates, new Vector3(27.0f + i * 2.5f, 0.25f, -14.2f), new Vector3(1.8f, 0.5f, 2.0f), MapMaterialId.DarkCover);
            }

            Transform pipes = CreateGroup("Pipes_Cables_Antenna", parent);
            CreatePipe("BackAlley_OverheadPipe", pipes, new Vector3(0f, 3.05f, 19.4f), Vector3.right, 53f, 0.08f);
            CreatePipe("B_Warehouse_VerticalPipe", pipes, new Vector3(-32.75f, 1.8f, 11.6f), Vector3.up, 2.6f, 0.08f);
            CreatePipe("A_Control_VerticalPipe", pipes, new Vector3(32.75f, 1.8f, 12.6f), Vector3.up, 2.6f, 0.08f);
            CreateCylinderBetween("OverheadCable_B_To_Center", pipes, new Vector3(-25f, 3.3f, 15.5f), new Vector3(-4f, 3.1f, 9.8f), 0.04f, MapMaterialId.Cable);
            CreateCylinderBetween("OverheadCable_A_To_Center", pipes, new Vector3(25f, 3.3f, 15.5f), new Vector3(4f, 3.1f, 9.8f), 0.04f, MapMaterialId.Cable);

            Transform tower = CreateGroup("Landmark_CommsTower", parent);
            CreateCube("CommsTower_Base", tower, new Vector3(-5.8f, 0.25f, 18.8f), new Vector3(1.4f, 0.5f, 1.4f), MapMaterialId.DarkCover);
            CreatePipe("CommsTower_Mast", tower, new Vector3(-5.8f, 3.0f, 18.8f), Vector3.up, 5.2f, 0.10f);
            CreatePipe("CommsTower_Antenna_X", tower, new Vector3(-5.8f, 5.1f, 18.8f), Vector3.right, 2.6f, 0.045f);
            CreatePipe("CommsTower_Antenna_Z", tower, new Vector3(-5.8f, 4.55f, 18.8f), Vector3.forward, 2.2f, 0.045f);
        }

        private void BuildEnvironmentDetails(Transform parent)
        {
            Transform trims = CreateGroup("Trim_Decals_Greenery", parent);
            CreateCube("NorthWall_IndustrialTrim", trims, new Vector3(0f, 2.85f, 20.94f), new Vector3(68f, 0.22f, 0.12f), MapMaterialId.PlasterTrim, 0f, false);
            CreateCube("SouthWall_IndustrialTrim", trims, new Vector3(0f, 2.85f, -20.94f), new Vector3(68f, 0.22f, 0.12f), MapMaterialId.PlasterTrim, 0f, false);
            CreateCube("A_Side_Warm_WallStripe", trims, new Vector3(34.9f, 1.2f, 0f), new Vector3(0.08f, 0.4f, 30f), MapMaterialId.TeamA, 0f, false);
            CreateCube("B_Side_Cool_WallStripe", trims, new Vector3(-34.9f, 1.2f, 0f), new Vector3(0.08f, 0.4f, 30f), MapMaterialId.TeamB, 0f, false);
            CreateGrassPatch(trims, "Grass_LoadingYard_Edge", new Vector3(-33.5f, 0.04f, -6.8f), new Vector3(1.3f, 0.08f, 5.2f));
            CreateGrassPatch(trims, "Grass_Plaza_Edge", new Vector3(33.5f, 0.04f, -4.6f), new Vector3(1.3f, 0.08f, 5.5f));
            CreateVineCluster(trims, "Vine_ControlRoom_Outer", new Vector3(32.1f, 2.4f, 6.2f), false);
            CreateVineCluster(trims, "Vine_Warehouse_Outer", new Vector3(-32.1f, 2.4f, 5.5f), false);
            CreateBannerRun(trims, "BackAlley_TeamBanners", new Vector3(-20f, 3.0f, 19.6f), new Vector3(20f, 3.0f, 19.6f), 18);
        }

        private void BuildLighting(Transform parent)
        {
            CreatePointLight("Objective_Warm_Light", parent, new Vector3(0f, 4.3f, 0f), new Color(1f, 0.72f, 0.34f), 8.5f, 2.3f);
            CreatePointLight("LowerRoute_Amber_Light_B", parent, new Vector3(-14f, 2.2f, -14.5f), new Color(1f, 0.62f, 0.25f), 7.0f, 1.2f);
            CreatePointLight("LowerRoute_Amber_Light_A", parent, new Vector3(14f, 2.2f, -14.5f), new Color(1f, 0.62f, 0.25f), 7.0f, 1.2f);
            CreatePointLight("RightSide_Red_Tint", parent, new Vector3(27f, 3.0f, 10f), new Color(1f, 0.35f, 0.32f), 8.0f, 1.1f);
            CreatePointLight("LeftSide_Cool_Tint", parent, new Vector3(-27f, 3.0f, 8f), new Color(0.32f, 0.70f, 1f), 8.0f, 1.1f);
        }

        private void BuildNavigation(Transform parent)
        {
            CreateRoutePoint("Route_A1_To_BackAlley", parent, new Vector3(27.0f, 0.05f, 15.8f));
            CreateRoutePoint("Route_A2_To_LowerRoute", parent, new Vector3(25.0f, 0.05f, -14.0f));
            CreateRoutePoint("Route_B1_To_BackAlley", parent, new Vector3(-27.0f, 0.05f, 15.8f));
            CreateRoutePoint("Route_B2_To_LowerRoute", parent, new Vector3(-25.0f, 0.05f, -14.0f));
            CreateRoutePoint("Route_Objective_Main", parent, new Vector3(0f, 0.8f, 0f));
            CreateRoutePoint("Choke_B_Center", parent, new Vector3(-12.8f, 0.05f, 0f));
            CreateRoutePoint("Choke_A_Center", parent, new Vector3(12.8f, 0.05f, 0f));
        }

        private void BuildLaneConnectorArchitecture(Transform backAlley, Transform serviceCorridor, Transform loadingYard, Transform generatorRoom)
        {
            CreateAreaFloor("BackAlley_Asphalt_Floor", backAlley, new Vector3(0f, 0.025f, 17.2f), new Vector3(66f, 0.05f, 6.2f), MapMaterialId.Asphalt);
            CreateAreaFloor("ServiceCorridor_Metal_Floor", serviceCorridor, new Vector3(0f, 0.045f, 13.7f), new Vector3(18f, 0.05f, 5.6f), MapMaterialId.CleanFloor);
            CreateAreaFloor("LoadingYard_Marked_Concrete", loadingYard, new Vector3(-27.6f, 0.04f, -14.6f), new Vector3(14f, 0.06f, 9.4f), MapMaterialId.WarehouseFloor);
            CreateAreaFloor("GeneratorRoom_Dark_Floor", generatorRoom, new Vector3(28.0f, 0.05f, -14.4f), new Vector3(10.5f, 0.06f, 8.4f), MapMaterialId.UndergroundFloor);

            CreateWarningLine("LoadingYard_Dock_Stripe", loadingYard, new Vector3(-27.6f, 0.11f, -10.9f), new Vector3(12.0f, 0.04f, 0.22f));
            CreateWarningLine("GeneratorRoom_Hazard_Stripe", generatorRoom, new Vector3(28.0f, 0.12f, -10.7f), new Vector3(8.5f, 0.04f, 0.20f));
        }

        private void BuildWarehouseArchitecture(Transform parent, Transform props)
        {
            CreateAreaFloor("Warehouse_Concrete_Floor", parent, new Vector3(-27.5f, 0.04f, 7.4f), new Vector3(12.5f, 0.06f, 12.2f), MapMaterialId.WarehouseFloor);
            CreateLabel("Sign_WAREHOUSE_B02", parent, "WAREHOUSE B02", new Vector3(-27.8f, 2.25f, 1.52f), 0f, 0.42f, Color.white);

            CreateDoorFrame("Warehouse_Center_DoorFrame", parent, new Vector3(-21.68f, 1.35f, 9.1f), 90f, MapMaterialId.TeamB);
            CreateDoorFrame("Warehouse_Loading_DoorFrame", parent, new Vector3(-28.2f, 1.35f, 1.45f), 0f, MapMaterialId.WarningStripe);
            CreateCube("Warehouse_Shutter_Slats", parent, new Vector3(-27.2f, 1.55f, 1.43f), new Vector3(3.2f, 2.2f, 0.10f), MapMaterialId.Door, 0f, false);
            for (int i = 0; i < 5; i++)
            {
                CreateCube("Warehouse_Shutter_Slat_" + i.ToString("00"), parent, new Vector3(-27.2f, 0.65f + i * 0.38f, 1.36f), new Vector3(3.35f, 0.06f, 0.10f), MapMaterialId.Pipe, 0f, false);
            }

            Vector3[] columnPositions =
            {
                new Vector3(-32.0f, 1.75f, 12.4f),
                new Vector3(-22.5f, 1.75f, 12.4f),
                new Vector3(-32.0f, 1.75f, 2.2f),
                new Vector3(-22.5f, 1.75f, 2.2f),
                new Vector3(-27.2f, 1.75f, 7.4f)
            };

            for (int i = 0; i < columnPositions.Length; i++)
            {
                CreateIndustrialColumn("Warehouse_SteelColumn_" + (i + 1).ToString("00"), parent, columnPositions[i], 3.5f);
            }

            CreateCube("Warehouse_Overhead_CraneBeam", parent, new Vector3(-27.4f, 3.75f, 7.6f), new Vector3(10.5f, 0.28f, 0.38f), MapMaterialId.CenterPillar);
            CreateCube("Warehouse_Crane_Trolley", parent, new Vector3(-24.5f, 3.35f, 7.6f), new Vector3(1.2f, 0.55f, 0.75f), MapMaterialId.DarkCover);
            CreatePipe("Warehouse_Crane_HookCable", parent, new Vector3(-24.5f, 2.55f, 7.6f), Vector3.up, 1.35f, 0.035f);
            CreateCube("Warehouse_Crane_Hook", parent, new Vector3(-24.5f, 1.8f, 7.6f), new Vector3(0.35f, 0.25f, 0.28f), MapMaterialId.Pipe);

            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? 5.0f : 10.0f;
                CreateRack("Warehouse_Rack_" + row.ToString("00") + "_A", parent, new Vector3(-30.2f, 0f, z), 0f);
                CreateRack("Warehouse_Rack_" + row.ToString("00") + "_B", parent, new Vector3(-25.0f, 0f, z), 0f);
            }

            CreateForklift("Warehouse_Forklift", props, new Vector3(-30.2f, 0f, 3.4f), 18f, MapMaterialId.CenterPillar);
            CreatePalletStack("Warehouse_Pallets_A", props, new Vector3(-23.2f, 0f, 3.4f), 0f);
            CreatePalletStack("Warehouse_Pallets_B", props, new Vector3(-31.0f, 0f, 11.0f), 90f);
            CreateRoofPieces(parent, "Warehouse", new Vector3(-27.5f, 4.15f, 7.4f), new Vector3(12.7f, 0.22f, 12.3f));
        }

        private void BuildLoadingYardArchitecture(Transform parent, Transform props)
        {
            CreateLabel("Sign_LOADING", parent, "LOADING", new Vector3(-28.4f, 2.15f, -7.58f), 0f, 0.36f, Color.white);
            CreateDoorFrame("LoadingYard_DockDoor_A", parent, new Vector3(-30.0f, 1.35f, -7.62f), 0f, MapMaterialId.WarningStripe);
            CreateDoorFrame("LoadingYard_DockDoor_B", parent, new Vector3(-24.2f, 1.35f, -7.62f), 0f, MapMaterialId.WarningStripe);
            CreateCube("LoadingYard_DockBumper_A", parent, new Vector3(-30.0f, 0.35f, -7.95f), new Vector3(3.0f, 0.38f, 0.25f), MapMaterialId.DarkCover);
            CreateCube("LoadingYard_DockBumper_B", parent, new Vector3(-24.2f, 0.35f, -7.95f), new Vector3(3.0f, 0.38f, 0.25f), MapMaterialId.DarkCover);

            CreateContainer("LoadingYard_RedContainer_Landmark", props, new Vector3(-29.0f, 1.0f, -18.2f), new Vector3(8.5f, 2.0f, 2.4f), MapMaterialId.RightCoverBox);
            CreateForklift("LoadingYard_Forklift", props, new Vector3(-21.5f, 0f, -12.6f), -35f, MapMaterialId.CenterPillar);
            CreateFenceRun("LoadingYard_Fence_West", parent, new Vector3(-33.6f, 0f, -16.6f), Vector3.forward, 7.2f, 5);
            CreateRoadArrow("LoadingYard_RoadArrow", parent, new Vector3(-27.0f, 0.12f, -12.2f), 90f, MapMaterialId.SignPanel);
        }

        private void BuildControlRoomArchitecture(Transform parent, Transform props)
        {
            CreateAreaFloor("ControlRoom_Clean_Floor", parent, new Vector3(27.0f, 0.76f, 10.2f), new Vector3(10.4f, 0.12f, 9.3f), MapMaterialId.CleanFloor);
            CreateCube("ControlRoom_Raised_Slab", parent, new Vector3(27.0f, 0.38f, 10.2f), new Vector3(10.8f, 0.76f, 9.7f), MapMaterialId.CenterPlatform);
            CreateGlassWall("ControlRoom_Glass_West", parent, new Vector3(21.35f, 1.95f, 10.6f), new Vector3(0.08f, 1.75f, 4.8f));
            CreateGlassWall("ControlRoom_Glass_South", parent, new Vector3(26.4f, 1.95f, 4.48f), new Vector3(6.2f, 1.75f, 0.08f));
            CreateDoorFrame("ControlRoom_BackAlley_Door", parent, new Vector3(21.35f, 1.45f, 12.4f), 90f, MapMaterialId.TeamA);
            CreateDoorFrame("ControlRoom_Plaza_Door", parent, new Vector3(24.3f, 1.45f, 4.43f), 0f, MapMaterialId.TeamA);
            CreateLabel("Sign_CONTROL_A01", parent, "CONTROL A01", new Vector3(27.5f, 2.8f, 4.37f), 0f, 0.36f, Color.white);

            CreateConsoleBank("ControlRoom_MainConsole", props, new Vector3(27.2f, 0.82f, 8.4f), 180f);
            CreateConsoleBank("ControlRoom_NorthConsole", props, new Vector3(29.6f, 0.82f, 12.7f), 90f);
            CreateCube("ControlRoom_ServerWall", props, new Vector3(31.3f, 1.72f, 10.2f), new Vector3(0.75f, 2.2f, 5.2f), MapMaterialId.DarkCover);
            for (int i = 0; i < 4; i++)
            {
                CreateCube("ControlRoom_Server_Light_" + i.ToString("00"), props, new Vector3(30.89f, 1.05f + i * 0.42f, 8.2f), new Vector3(0.06f, 0.14f, 0.9f), MapMaterialId.LightCool, 0f, false);
            }

            CreateRoofPieces(parent, "ControlRoom", new Vector3(27.0f, 4.2f, 10.2f), new Vector3(11.3f, 0.20f, 10.4f));
        }

        private void BuildPlazaAndGeneratorArchitecture(Transform plazaParent, Transform generatorParent, Transform props)
        {
            CreateAreaFloor("IndustrialPlaza_Concrete_Floor", plazaParent, new Vector3(25.7f, 0.04f, -2.5f), new Vector3(14.0f, 0.06f, 12.0f), MapMaterialId.Floor);
            CreateLabel("Sign_PLAZA", plazaParent, "PLAZA", new Vector3(24.1f, 2.1f, 1.8f), 90f, 0.34f, Color.white);
            CreateCube("Plaza_ConcreteBarrier_A", plazaParent, new Vector3(27.2f, 0.55f, -1.0f), new Vector3(3.4f, 1.1f, 0.75f), MapMaterialId.LowCover);
            CreateCube("Plaza_ConcreteBarrier_B", plazaParent, new Vector3(22.0f, 0.55f, -5.6f), new Vector3(0.75f, 1.1f, 3.1f), MapMaterialId.LowCover);
            CreateCube("Plaza_LightPole", plazaParent, new Vector3(30.6f, 2.0f, -4.2f), new Vector3(0.18f, 4.0f, 0.18f), MapMaterialId.Pipe);
            CreateCube("Plaza_LightHead", plazaParent, new Vector3(29.9f, 3.9f, -4.2f), new Vector3(1.2f, 0.22f, 0.32f), MapMaterialId.LightWarm, 0f, false);
            CreateCube("Plaza_ServiceVehicle", props, new Vector3(27.7f, 0.55f, -6.8f), new Vector3(2.8f, 1.1f, 1.6f), MapMaterialId.DarkCover);
            CreateCube("Plaza_ServiceVehicle_Cab", props, new Vector3(29.1f, 1.05f, -6.8f), new Vector3(1.0f, 1.0f, 1.4f), MapMaterialId.CleanFloor);

            CreateLabel("Sign_GENERATOR", generatorParent, "GENERATOR", new Vector3(28.1f, 2.25f, -9.9f), 0f, 0.32f, Color.white);
            CreateCube("GeneratorRoom_Transformer_A", props, new Vector3(29.0f, 1.1f, -15.7f), new Vector3(2.0f, 2.2f, 1.4f), MapMaterialId.DarkCover);
            CreateCube("GeneratorRoom_Transformer_Warning", props, new Vector3(29.0f, 1.5f, -16.43f), new Vector3(1.4f, 0.42f, 0.06f), MapMaterialId.WarningStripe, 0f, false);
            CreatePipe("GeneratorRoom_CeilingPipe_A", props, new Vector3(28.2f, 2.75f, -13.2f), Vector3.right, 7.0f, 0.12f);
            CreatePipe("GeneratorRoom_CableConduit", props, new Vector3(32.1f, 1.65f, -14.3f), Vector3.forward, 6.2f, 0.06f);
        }

        private void BuildObjectiveArchitecture(Transform parent, Transform coverParent, Transform platforms, Transform props)
        {
            CreateAreaFloor("Objective_MetalConcrete_Floor", parent, new Vector3(0f, 0.77f, 0f), new Vector3(13.8f, 0.07f, 10.0f), MapMaterialId.CleanFloor);
            CreateCylinder("ReactorControl_Device_Core", parent, new Vector3(0f, 0f, 0f), 1.25f, 2.35f, 0.78f, MapMaterialId.Objective);
            CreateCylinder("ReactorControl_InnerColumn", parent, new Vector3(0f, 0f, 0f), 0.62f, 3.2f, 0.78f, MapMaterialId.LightWarm);
            CreateCube("ReactorControl_NorthConsole", props, new Vector3(0f, 1.0f, 2.65f), new Vector3(2.6f, 0.65f, 0.9f), MapMaterialId.DarkCover);
            CreateCube("ReactorControl_SouthConsole", props, new Vector3(0f, 1.0f, -2.65f), new Vector3(2.6f, 0.65f, 0.9f), MapMaterialId.DarkCover);
            CreateCube("ReactorControl_EastPowerCabinet", props, new Vector3(4.9f, 1.45f, -0.2f), new Vector3(1.0f, 2.2f, 1.4f), MapMaterialId.Pipe);
            CreateCube("ReactorControl_WestPowerCabinet", props, new Vector3(-4.9f, 1.45f, 0.2f), new Vector3(1.0f, 2.2f, 1.4f), MapMaterialId.Pipe);
            CreateWarningLine("Objective_North_Hazard", parent, new Vector3(0f, 0.84f, 4.72f), new Vector3(11.0f, 0.04f, 0.18f));
            CreateWarningLine("Objective_South_Hazard", parent, new Vector3(0f, 0.84f, -4.72f), new Vector3(11.0f, 0.04f, 0.18f));
            CreateLabel("Sign_REACTOR", parent, "REACTOR CONTROL", new Vector3(-3.6f, 1.15f, 5.18f), 0f, 0.28f, Color.black);

            CreateCube("Objective_SightBaffle_NW", coverParent, new Vector3(-2.8f, 1.85f, 3.2f), new Vector3(1.0f, 2.0f, 1.0f), MapMaterialId.DarkCover);
            CreateCube("Objective_SightBaffle_SE", coverParent, new Vector3(2.8f, 1.85f, -3.2f), new Vector3(1.0f, 2.0f, 1.0f), MapMaterialId.DarkCover);
            CreateCube("Objective_LowPlatform_North", platforms, new Vector3(0f, 0.28f, 6.5f), new Vector3(8.0f, 0.55f, 1.6f), MapMaterialId.CenterPlatform);
            CreateCube("Objective_LowPlatform_South", platforms, new Vector3(0f, 0.28f, -6.5f), new Vector3(8.0f, 0.55f, 1.6f), MapMaterialId.CenterPlatform);
        }

        private void BuildCatwalkArchitecture(Transform parent, Transform stairs, Transform props)
        {
            CreateAreaFloor("Catwalk_Grating_Main", parent, new Vector3(0f, 2.86f, 7.8f), new Vector3(27.4f, 0.08f, 2.1f), MapMaterialId.MetalGrating);
            for (int i = 0; i < 8; i++)
            {
                float x = -12.0f + i * 3.4f;
                CreateCube("Catwalk_CrossBeam_" + i.ToString("00"), parent, new Vector3(x, 2.58f, 7.8f), new Vector3(0.16f, 0.28f, 2.6f), MapMaterialId.Pipe);
                CreateCube("Catwalk_Light_" + i.ToString("00"), parent, new Vector3(x, 3.45f, 8.9f), new Vector3(0.55f, 0.12f, 0.16f), MapMaterialId.LightWarm, 0f, false);
            }

            CreateRailingRun("Catwalk_Railing_N", parent, new Vector3(0f, 3.35f, 9.25f), Vector3.right, 27.0f, 10);
            CreateRailingRun("Catwalk_Railing_S_Left", parent, new Vector3(-8f, 3.35f, 6.35f), Vector3.right, 8.0f, 4);
            CreateRailingRun("Catwalk_Railing_S_Right", parent, new Vector3(8f, 3.35f, 6.35f), Vector3.right, 8.0f, 4);
            CreateCube("Catwalk_SightBlock_HVAC", props, new Vector3(0f, 3.55f, 7.85f), new Vector3(2.3f, 1.1f, 1.4f), MapMaterialId.DarkCover);
            CreateVent("Catwalk_HVAC_Vent", props, new Vector3(0f, 4.25f, 7.85f), 0f);
            CreateLabel("Sign_CATWALK", parent, "2F CATWALK", new Vector3(-13.2f, 3.35f, 6.25f), 0f, 0.24f, Color.white);

            CreateCube("Catwalk_StairLanding_B", stairs, new Vector3(-16.7f, 1.35f, 6.2f), new Vector3(3.0f, 0.22f, 2.0f), MapMaterialId.MetalGrating);
            CreateCube("Catwalk_StairLanding_A", stairs, new Vector3(16.7f, 1.35f, 6.2f), new Vector3(3.0f, 0.22f, 2.0f), MapMaterialId.MetalGrating);
        }

        private void BuildUndergroundArchitecture(Transform parent, Transform props)
        {
            CreateAreaFloor("Underground_ConcreteMetal_Floor", parent, new Vector3(0f, -0.78f, -14.5f), new Vector3(47.0f, 0.08f, 4.8f), MapMaterialId.UndergroundFloor);
            CreateLabel("Sign_UNDERGROUND", parent, "MAINTENANCE TUNNEL", new Vector3(-5.8f, 0.72f, -11.4f), 0f, 0.26f, Color.white);
            CreateCube("Underground_ObjectiveExit_Frame_L", parent, new Vector3(-1.4f, 0.35f, -11.45f), new Vector3(0.2f, 1.8f, 0.3f), MapMaterialId.WarningStripe);
            CreateCube("Underground_ObjectiveExit_Frame_R", parent, new Vector3(1.4f, 0.35f, -11.45f), new Vector3(0.2f, 1.8f, 0.3f), MapMaterialId.WarningStripe);
            CreateCube("Underground_Choke_BlastDoor", parent, new Vector3(0f, 0.8f, -11.25f), new Vector3(2.4f, 1.2f, 0.14f), MapMaterialId.Door, 0f, false);
            for (int i = 0; i < 6; i++)
            {
                float x = -20f + i * 8f;
                CreateCube("Underground_CeilingLight_" + i.ToString("00"), parent, new Vector3(x, 1.18f, -14.5f), new Vector3(1.2f, 0.10f, 0.26f), MapMaterialId.LightWarm, 0f, false);
                CreatePipe("Underground_ServicePipe_" + i.ToString("00"), props, new Vector3(x, 0.95f, -17.0f), Vector3.right, 3.5f, 0.07f);
            }
        }

        private void BuildBackAlleyAndServiceArchitecture(Transform backAlley, Transform serviceCorridor, Transform props)
        {
            CreateLabel("Sign_BACK_ALLEY", backAlley, "BACK ALLEY", new Vector3(-1.6f, 2.55f, 20.85f), 180f, 0.32f, Color.white);
            for (int i = 0; i < 6; i++)
            {
                float x = -28f + i * 11f;
                CreateVent("BackAlley_ACUnit_" + i.ToString("00"), props, new Vector3(x, 1.45f, 20.72f), 180f);
                CreateCube("BackAlley_Dumpster_" + i.ToString("00"), props, new Vector3(x + 2.6f, 0.55f, 18.9f), new Vector3(1.5f, 1.1f, 0.9f), i % 2 == 0 ? MapMaterialId.DarkCover : MapMaterialId.LowCover);
            }

            CreateFenceRun("BackAlley_ServiceFence_A", backAlley, new Vector3(12.5f, 0f, 18.05f), Vector3.right, 8.5f, 6);
            CreatePipe("BackAlley_LargePipe_Landmark", props, new Vector3(8.0f, 2.9f, 20.65f), Vector3.right, 34f, 0.18f);
            CreateDoorFrame("BackAlley_EmergencyDoor_B", backAlley, new Vector3(-20.5f, 1.35f, 20.76f), 180f, MapMaterialId.TeamB);
            CreateDoorFrame("BackAlley_EmergencyDoor_A", backAlley, new Vector3(22.5f, 1.35f, 20.76f), 180f, MapMaterialId.TeamA);

            CreateLabel("Sign_SERVICE", serviceCorridor, "SERVICE CORRIDOR", new Vector3(0f, 2.28f, 11.35f), 0f, 0.28f, Color.white);
            for (int i = 0; i < 5; i++)
            {
                float x = -5.5f + i * 2.8f;
                CreateCube("ServiceCorridor_Panel_" + i.ToString("00"), serviceCorridor, new Vector3(x, 1.15f, 11.25f), new Vector3(1.2f, 1.5f, 0.12f), MapMaterialId.DarkCover);
                CreateCube("ServiceCorridor_PanelLight_" + i.ToString("00"), serviceCorridor, new Vector3(x, 1.52f, 11.17f), new Vector3(0.8f, 0.15f, 0.06f), MapMaterialId.LightCool, 0f, false);
            }

            CreatePipe("ServiceCorridor_CeilingPipe_A", props, new Vector3(0f, 2.85f, 12.7f), Vector3.right, 15.0f, 0.10f);
            CreatePipe("ServiceCorridor_CeilingPipe_B", props, new Vector3(0f, 2.65f, 15.2f), Vector3.right, 13.0f, 0.07f);
        }

        private void BuildBlockoutReference(Transform parent)
        {
            CreateCube("Reference_Current_Playable_Bounds", parent, new Vector3(0f, 0.02f, 0f), new Vector3(MapConstants.MapWidth, 0.04f, MapConstants.MapLength), MapMaterialId.GridLine, 0f, false);
            CreateCube("Reference_Objective_Size", parent, new Vector3(0f, 0.42f, 0f), new Vector3(14.5f, 0.84f, 10.8f), MapMaterialId.Objective, 0f, false);
            CreateCube("Reference_A_Spawn_Zone", parent, new Vector3(31.5f, 0.12f, 0f), new Vector3(5.5f, 0.24f, 22.0f), MapMaterialId.TeamA, 0f, false);
            CreateCube("Reference_B_Spawn_Zone", parent, new Vector3(-31.5f, 0.12f, 0f), new Vector3(5.5f, 0.24f, 22.0f), MapMaterialId.TeamB, 0f, false);

            Renderer[] renderers = parent.GetComponentsInChildren<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].enabled = false;
            }
        }

        private void BuildSignage(Transform parent)
        {
            CreateLabel("WallSign_Warehouse_B02", parent, "WAREHOUSE B02", new Vector3(-28.6f, 2.45f, 1.36f), 0f, 0.24f, Color.black);
            CreateLabel("WallSign_Control_A01", parent, "CONTROL A01", new Vector3(27.0f, 2.75f, 4.32f), 0f, 0.22f, Color.black);
            CreateLabel("FloorMark_Reactor_Control", parent, "REACTOR", new Vector3(-3.9f, 0.86f, 4.35f), 0f, 0.20f, Color.black);
            CreateLabel("WallSign_Generator_HighVoltage", parent, "HIGH VOLTAGE", new Vector3(28.2f, 2.28f, -9.92f), 0f, 0.20f, Color.black);
            CreateLabel("WallSign_Maintenance_Tunnel", parent, "MAINTENANCE", new Vector3(4.4f, 0.82f, -11.38f), 0f, 0.18f, Color.black);
            CreateLabel("WallSign_Authorized", parent, "AUTHORIZED PERSONNEL ONLY", new Vector3(0f, 2.55f, 11.25f), 0f, 0.16f, Color.black);

            CreateRoadArrow("FloorArrow_A_To_Objective", parent, new Vector3(18.2f, 0.13f, -1.2f), -90f, MapMaterialId.SignPanel);
            CreateRoadArrow("FloorArrow_B_To_Objective", parent, new Vector3(-18.2f, 0.13f, 1.2f), 90f, MapMaterialId.SignPanel);
            CreateWarningLine("FloorDanger_Reactor_N", parent, new Vector3(0f, 0.88f, 5.65f), new Vector3(12.0f, 0.035f, 0.16f));
            CreateWarningLine("FloorDanger_Generator", parent, new Vector3(28.4f, 0.13f, -17.0f), new Vector3(7.0f, 0.035f, 0.16f));
        }

        private void CreateAreaFloor(string name, Transform parent, Vector3 position, Vector3 scale, MapMaterialId materialId)
        {
            CreateCube(name, parent, position, scale, materialId, 0f, false);
        }

        private void CreateWarningLine(string name, Transform parent, Vector3 position, Vector3 scale)
        {
            CreateCube(name + "_YellowBlack", parent, position, scale, MapMaterialId.WarningStripe, 0f, false);
            CreateCube(name + "_BlackEdge_A", parent, position + new Vector3(0f, 0.012f, scale.z * 0.66f), new Vector3(scale.x, scale.y, 0.045f), MapMaterialId.DarkCover, 0f, false);
            CreateCube(name + "_BlackEdge_B", parent, position - new Vector3(0f, -0.012f, scale.z * 0.66f), new Vector3(scale.x, scale.y, 0.045f), MapMaterialId.DarkCover, 0f, false);
        }

        private void CreateDoorFrame(string name, Transform parent, Vector3 center, float yaw, MapMaterialId accent)
        {
            Transform group = CreateGroup(name, parent);
            CreateCube("Left_Post", group, center + RotateOffset(new Vector3(-1.1f, 0f, 0f), yaw), new Vector3(0.24f, 2.7f, 0.42f), MapMaterialId.DarkCover, yaw);
            CreateCube("Right_Post", group, center + RotateOffset(new Vector3(1.1f, 0f, 0f), yaw), new Vector3(0.24f, 2.7f, 0.42f), MapMaterialId.DarkCover, yaw);
            CreateCube("Header", group, center + new Vector3(0f, 1.28f, 0f), new Vector3(2.46f, 0.28f, 0.42f), MapMaterialId.DarkCover, yaw);
            CreateCube("Accent_Plate", group, center + RotateOffset(new Vector3(0f, 0.22f, -0.23f), yaw), new Vector3(1.7f, 0.34f, 0.08f), accent, yaw, false);
        }

        private void CreateIndustrialColumn(string name, Transform parent, Vector3 center, float height)
        {
            CreateCube(name + "_Core", parent, center, new Vector3(0.56f, height, 0.56f), MapMaterialId.DarkCover);
            CreateCube(name + "_SafetyBase", parent, new Vector3(center.x, 0.38f, center.z), new Vector3(0.82f, 0.76f, 0.82f), MapMaterialId.CenterPillar);
            CreateCube(name + "_TopPlate", parent, new Vector3(center.x, height + 0.08f, center.z), new Vector3(1.0f, 0.16f, 1.0f), MapMaterialId.Pipe);
        }

        private void CreateRack(string name, Transform parent, Vector3 basePosition, float yaw)
        {
            Transform group = CreateGroup(name, parent);
            CreateCube("Rack_Left_Post", group, basePosition + RotateOffset(new Vector3(-1.2f, 0.9f, -0.55f), yaw), new Vector3(0.12f, 1.8f, 0.12f), MapMaterialId.Pipe, yaw);
            CreateCube("Rack_Right_Post", group, basePosition + RotateOffset(new Vector3(1.2f, 0.9f, -0.55f), yaw), new Vector3(0.12f, 1.8f, 0.12f), MapMaterialId.Pipe, yaw);
            CreateCube("Rack_Back_Left_Post", group, basePosition + RotateOffset(new Vector3(-1.2f, 0.9f, 0.55f), yaw), new Vector3(0.12f, 1.8f, 0.12f), MapMaterialId.Pipe, yaw);
            CreateCube("Rack_Back_Right_Post", group, basePosition + RotateOffset(new Vector3(1.2f, 0.9f, 0.55f), yaw), new Vector3(0.12f, 1.8f, 0.12f), MapMaterialId.Pipe, yaw);
            for (int i = 0; i < 3; i++)
            {
                CreateCube("Rack_Shelf_" + i.ToString("00"), group, basePosition + RotateOffset(new Vector3(0f, 0.35f + i * 0.58f, 0f), yaw), new Vector3(2.7f, 0.10f, 1.35f), MapMaterialId.DarkCover, yaw);
                CreateCube("Rack_Box_" + i.ToString("00"), group, basePosition + RotateOffset(new Vector3(-0.55f + i * 0.55f, 0.55f + i * 0.58f, 0.05f), yaw), new Vector3(0.6f, 0.36f, 0.72f), i % 2 == 0 ? MapMaterialId.LowCover : MapMaterialId.RightCoverBox, yaw);
            }
        }

        private void CreateForklift(string name, Transform parent, Vector3 basePosition, float yaw, MapMaterialId bodyMaterial)
        {
            Transform group = CreateGroup(name, parent);
            CreateCube("Body", group, basePosition + new Vector3(0f, 0.55f, 0f), new Vector3(1.5f, 1.1f, 1.1f), bodyMaterial, yaw);
            CreateCube("Cab", group, basePosition + RotateOffset(new Vector3(-0.35f, 1.25f, 0.1f), yaw), new Vector3(0.8f, 1.1f, 0.9f), MapMaterialId.DarkCover, yaw);
            CreateCube("Fork_A", group, basePosition + RotateOffset(new Vector3(0.95f, 0.18f, -0.32f), yaw), new Vector3(1.3f, 0.08f, 0.12f), MapMaterialId.Pipe, yaw);
            CreateCube("Fork_B", group, basePosition + RotateOffset(new Vector3(0.95f, 0.18f, 0.32f), yaw), new Vector3(1.3f, 0.08f, 0.12f), MapMaterialId.Pipe, yaw);
            CreateCube("Mast", group, basePosition + RotateOffset(new Vector3(0.45f, 1.0f, 0f), yaw), new Vector3(0.16f, 1.9f, 0.85f), MapMaterialId.Pipe, yaw);
        }

        private void CreatePalletStack(string name, Transform parent, Vector3 basePosition, float yaw)
        {
            Transform group = CreateGroup(name, parent);
            for (int i = 0; i < 4; i++)
            {
                CreateCube("Pallet_" + i.ToString("00"), group, basePosition + new Vector3(0f, 0.12f + i * 0.18f, 0f), new Vector3(1.8f, 0.12f, 1.1f), MapMaterialId.Door, yaw);
            }
        }

        private void CreateRoofPieces(Transform parent, string areaName, Vector3 center, Vector3 scale)
        {
            Transform roofGameplay = CreateGroup("Roof_Gameplay_" + areaName, parent);
            Transform roofVisual = CreateGroup("Roof_Visual_" + areaName, parent);
            CreateCube(areaName + "_PlayableRoofSlab", roofGameplay, center, scale, MapMaterialId.RoofTile, 0f, false);
            CreateCube(areaName + "_RoofEdge_N", roofVisual, center + new Vector3(0f, 0.18f, scale.z * 0.5f), new Vector3(scale.x + 0.5f, 0.24f, 0.24f), MapMaterialId.DarkCover, 0f, false);
            CreateCube(areaName + "_RoofEdge_S", roofVisual, center - new Vector3(0f, -0.18f, scale.z * 0.5f), new Vector3(scale.x + 0.5f, 0.24f, 0.24f), MapMaterialId.DarkCover, 0f, false);
            CreateCube(areaName + "_RoofEdge_E", roofVisual, center + new Vector3(scale.x * 0.5f, 0.18f, 0f), new Vector3(0.24f, 0.24f, scale.z + 0.5f), MapMaterialId.DarkCover, 0f, false);
            CreateCube(areaName + "_RoofEdge_W", roofVisual, center - new Vector3(scale.x * 0.5f, -0.18f, 0f), new Vector3(0.24f, 0.24f, scale.z + 0.5f), MapMaterialId.DarkCover, 0f, false);
        }

        private void CreateContainer(string name, Transform parent, Vector3 position, Vector3 scale, MapMaterialId materialId)
        {
            CreateCube(name + "_Body", parent, position, scale, materialId);
            for (int i = 0; i < 5; i++)
            {
                float x = -scale.x * 0.4f + i * scale.x * 0.2f;
                CreateCube(name + "_Rib_" + i.ToString("00"), parent, position + new Vector3(x, 0.02f, -scale.z * 0.52f), new Vector3(0.10f, scale.y * 1.05f, 0.08f), MapMaterialId.DarkCover, 0f, false);
            }
        }

        private void CreateFenceRun(string name, Transform parent, Vector3 start, Vector3 direction, float length, int posts)
        {
            Transform group = CreateGroup(name, parent);
            Vector3 normalized = new Vector3(direction.x, 0f, direction.z).normalized;
            float yaw = Mathf.Atan2(normalized.x, normalized.z) * Mathf.Rad2Deg;
            CreateCube("Fence_Rail_Top", group, start + normalized * (length * 0.5f) + Vector3.up * 1.45f, new Vector3(0.10f, 0.10f, length), MapMaterialId.Pipe, yaw);
            CreateCube("Fence_Rail_Mid", group, start + normalized * (length * 0.5f) + Vector3.up * 0.82f, new Vector3(0.10f, 0.10f, length), MapMaterialId.Pipe, yaw);
            for (int i = 0; i < posts; i++)
            {
                float t = posts == 1 ? 0f : (float)i / (posts - 1);
                CreateCube("Fence_Post_" + i.ToString("00"), group, start + normalized * (length * t) + Vector3.up * 0.75f, new Vector3(0.14f, 1.5f, 0.14f), MapMaterialId.Pipe);
            }
        }

        private void CreateRoadArrow(string name, Transform parent, Vector3 position, float yaw, MapMaterialId materialId)
        {
            CreateCube(name + "_Shaft", parent, position, new Vector3(0.35f, 0.04f, 2.2f), materialId, yaw, false);
            CreateCube(name + "_Head", parent, position + RotateOffset(new Vector3(0f, 0f, 1.25f), yaw), new Vector3(1.1f, 0.04f, 0.8f), materialId, yaw + 45f, false);
        }

        private void CreateGlassWall(string name, Transform parent, Vector3 position, Vector3 scale)
        {
            CreateCube(name + "_Panel", parent, position, scale, MapMaterialId.Glass, 0f, false);
            CreateCube(name + "_Frame_Top", parent, position + new Vector3(0f, scale.y * 0.55f, 0f), new Vector3(scale.x + 0.14f, 0.12f, scale.z + 0.14f), MapMaterialId.DarkCover, 0f, false);
            CreateCube(name + "_Frame_Bottom", parent, position - new Vector3(0f, scale.y * 0.55f, 0f), new Vector3(scale.x + 0.14f, 0.12f, scale.z + 0.14f), MapMaterialId.DarkCover, 0f, false);
        }

        private void CreateConsoleBank(string name, Transform parent, Vector3 position, float yaw)
        {
            Transform group = CreateGroup(name, parent);
            CreateCube("Console_Body", group, position, new Vector3(3.0f, 0.8f, 0.9f), MapMaterialId.DarkCover, yaw);
            CreateCube("Console_Screen_A", group, position + RotateOffset(new Vector3(-0.8f, 0.55f, -0.47f), yaw), new Vector3(0.75f, 0.38f, 0.06f), MapMaterialId.LightCool, yaw, false);
            CreateCube("Console_Screen_B", group, position + RotateOffset(new Vector3(0.1f, 0.55f, -0.47f), yaw), new Vector3(0.75f, 0.38f, 0.06f), MapMaterialId.LightCool, yaw, false);
            CreateCube("Console_Screen_C", group, position + RotateOffset(new Vector3(1.0f, 0.55f, -0.47f), yaw), new Vector3(0.55f, 0.38f, 0.06f), MapMaterialId.Objective, yaw, false);
        }

        private void CreateRailingRun(string name, Transform parent, Vector3 start, Vector3 direction, float length, int posts)
        {
            Transform group = CreateGroup(name, parent);
            Vector3 normalized = new Vector3(direction.x, 0f, direction.z).normalized;
            float yaw = Mathf.Atan2(normalized.x, normalized.z) * Mathf.Rad2Deg;
            CreateCube("TopRail", group, start + normalized * (length * 0.5f), new Vector3(0.12f, 0.12f, length), MapMaterialId.Pipe, yaw, false);
            CreateCube("MidRail", group, start + normalized * (length * 0.5f) + Vector3.down * 0.45f, new Vector3(0.10f, 0.10f, length), MapMaterialId.Pipe, yaw, false);
            for (int i = 0; i < posts; i++)
            {
                float t = posts == 1 ? 0f : (float)i / (posts - 1);
                CreateCube("Post_" + i.ToString("00"), group, start + normalized * (length * t) + Vector3.down * 0.45f, new Vector3(0.10f, 0.9f, 0.10f), MapMaterialId.Pipe, 0f, false);
            }
        }

        private void CreateVent(string name, Transform parent, Vector3 position, float yaw)
        {
            CreateCube(name + "_Box", parent, position, new Vector3(1.35f, 0.70f, 0.45f), MapMaterialId.DarkCover, yaw, false);
            for (int i = 0; i < 4; i++)
            {
                CreateCube(name + "_Louver_" + i.ToString("00"), parent, position + RotateOffset(new Vector3(0f, -0.18f + i * 0.12f, -0.25f), yaw), new Vector3(1.05f, 0.035f, 0.05f), MapMaterialId.Pipe, yaw, false);
            }
        }

        private void CreateLabel(string name, Transform parent, string text, Vector3 position, float yaw, float size, Color color)
        {
            Transform group = CreateGroup(name, parent);
            group.position = position;
            group.rotation = Quaternion.Euler(90f, yaw, 0f);

            CreateLocalCube("Sign_Backplate", group, new Vector3(0f, 0f, 0.015f), new Vector3(Mathf.Max(1.2f, text.Length * size * 0.34f), 0.28f, 0.03f), MapMaterialId.SignPanel, 0f, false);

            GameObject label = new GameObject("Text");
            label.transform.SetParent(group, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.015f);
            label.transform.localRotation = Quaternion.identity;

            TextMesh mesh = label.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.characterSize = size;
            mesh.fontSize = 64;
            mesh.color = color;

            GameObjectUtility.SetStaticEditorFlags(label, StaticEditorFlags.BatchingStatic);
        }

        private Vector3 RotateOffset(Vector3 offset, float yaw)
        {
            return Quaternion.Euler(0f, yaw, 0f) * offset;
        }

        private Transform CreateGroup(string name, Transform parent)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private void BuildWallArray(Transform parent, WallData[] walls)
        {
            for (int i = 0; i < walls.Length; i++)
            {
                WallData wall = walls[i];
                CreateCube(wall.Name, parent, wall.Position, wall.Scale, wall.MaterialId, wall.Yaw);
            }
        }

        private void BuildCoverArray(Transform parent, CoverData[] covers)
        {
            for (int i = 0; i < covers.Length; i++)
            {
                CoverData cover = covers[i];
                CreateCube(cover.Name, parent, cover.Position, cover.Scale, cover.MaterialId, cover.Yaw);
            }
        }

        private void BuildStairArray(Transform parent, StairData[] stairs, MapMaterialId materialId)
        {
            for (int i = 0; i < stairs.Length; i++)
            {
                BuildStairs(parent, stairs[i], materialId);
            }
        }

        private void BuildStairs(Transform parent, StairData stair, MapMaterialId materialId)
        {
            Transform group = CreateGroup(stair.Name, parent);
            Vector3 direction = new Vector3(stair.DirectionToTop.x, 0f, stair.DirectionToTop.z).normalized;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float stepDepth = stair.Depth / stair.StepCount;
            float stepHeight = stair.Height / stair.StepCount;

            for (int i = 0; i < stair.StepCount; i++)
            {
                float currentHeight = stepHeight * (i + 1);
                Vector3 position = stair.BottomCenter + direction * (stepDepth * (i + 0.5f));
                position.y = stair.BottomCenter.y + currentHeight * 0.5f;

                CreateCube(stair.Name + "_Step_" + (i + 1).ToString("00"), group, position, new Vector3(stair.Width, currentHeight, stepDepth), materialId, yaw);
            }
        }

        private void CreateSpawn(string name, Transform parent, Vector3 position, MapMaterialId materialId, float yaw)
        {
            GameObject spawn = new GameObject(name);
            spawn.transform.SetParent(parent, false);
            spawn.transform.position = new Vector3(position.x, 0.05f, position.z);
            spawn.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            CreateCylinder(name + "_Pad", spawn.transform, Vector3.zero, 2.2f, 0.1f, 0f, materialId);
            CreateLocalCube(name + "_ForwardMarker", spawn.transform, new Vector3(0f, 0.12f, 0.7f), new Vector3(0.35f, 0.08f, 1.1f), materialId, 0f, false);
        }

        private void CreateCrate(string name, Transform parent, Vector3 position, Vector3 scale, MapMaterialId materialId)
        {
            CreateCube(name, parent, position, scale, materialId);
            float topY = scale.y * 0.5f + 0.04f;
            CreateCube(name + "_Brace_A", parent, position + new Vector3(0f, topY, 0f), new Vector3(0.14f, 0.08f, scale.z * 1.25f), MapMaterialId.DarkCover, 40f, false);
            CreateCube(name + "_Brace_B", parent, position + new Vector3(0f, topY + 0.01f, 0f), new Vector3(0.14f, 0.08f, scale.z * 1.25f), MapMaterialId.DarkCover, -40f, false);
        }

        private void CreateRoutePoint(string name, Transform parent, Vector3 position)
        {
            GameObject route = new GameObject(name);
            route.transform.SetParent(parent, false);
            route.transform.position = position;
        }

        private void CreatePointLight(string name, Transform parent, Vector3 position, Color color, float range, float intensity)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.position = position;

            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
        }

        private void CreatePipe(string name, Transform parent, Vector3 center, Vector3 direction, float length, float diameter)
        {
            Vector3 normalized = direction.normalized;
            CreateCylinderBetween(name, parent, center - normalized * (length * 0.5f), center + normalized * (length * 0.5f), diameter, MapMaterialId.Pipe);
        }

        private void CreateCylinderBetween(string name, Transform parent, Vector3 start, Vector3 end, float diameter, MapMaterialId materialId)
        {
            Vector3 delta = end - start;
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.position = start + delta * 0.5f;
            cylinder.transform.rotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            cylinder.transform.localScale = new Vector3(diameter, delta.magnitude * 0.5f, diameter);
            ApplyMaterial(cylinder, materialId);

            Collider collider = cylinder.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            GameObjectUtility.SetStaticEditorFlags(cylinder, StaticEditorFlags.BatchingStatic);
        }

        private void CreateBannerRun(Transform parent, string name, Vector3 start, Vector3 end, int count)
        {
            Transform group = CreateGroup(name, parent);
            Vector3 delta = end - start;
            float yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;

            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                Vector3 position = Vector3.Lerp(start, end, t) + Vector3.down * 0.18f;
                MapMaterialId materialId = i % 2 == 0 ? MapMaterialId.BannerRed : MapMaterialId.BannerBlue;
                CreateCube(name + "_Flag_" + (i + 1).ToString("00"), group, position, new Vector3(0.52f, 0.38f, 0.035f), materialId, yaw, false);
            }
        }

        private void CreateVineCluster(Transform parent, string name, Vector3 anchor, bool onZWall)
        {
            Transform group = CreateGroup(name, parent);
            for (int i = 0; i < 6; i++)
            {
                float lateral = -0.75f + i * 0.30f;
                float drop = 0.35f + (i % 3) * 0.32f;
                Vector3 position = anchor + (onZWall ? new Vector3(lateral, -drop, 0f) : new Vector3(0f, -drop, lateral));
                Vector3 scale = onZWall ? new Vector3(0.16f, 0.62f, 0.035f) : new Vector3(0.035f, 0.62f, 0.16f);
                CreateCube(name + "_Strand_" + (i + 1).ToString("00"), group, position, scale, MapMaterialId.Vine, 0f, false);
            }

            for (int i = 0; i < 14; i++)
            {
                float lateral = -0.95f + (i % 7) * 0.32f;
                float vertical = -0.20f - (i / 7) * 0.52f;
                Vector3 position = anchor + (onZWall ? new Vector3(lateral, vertical, -0.01f) : new Vector3(-0.01f, vertical, lateral));
                Vector3 scale = onZWall ? new Vector3(0.22f, 0.14f, 0.04f) : new Vector3(0.04f, 0.14f, 0.22f);
                CreateCube(name + "_Leaf_" + (i + 1).ToString("00"), group, position, scale, MapMaterialId.Vine, (i % 4) * 12f, false);
            }
        }

        private void CreateGrassPatch(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            CreateCube(name + "_Base", parent, position, scale, MapMaterialId.Grass, 0f, false);
            for (int i = 0; i < 8; i++)
            {
                float x = -scale.x * 0.42f + (i % 4) * scale.x * 0.28f;
                float z = -scale.z * 0.32f + (i / 4) * scale.z * 0.42f;
                CreateCube(name + "_Blade_" + (i + 1).ToString("00"), parent, position + new Vector3(x, 0.18f, z), new Vector3(0.06f, 0.34f, 0.12f), MapMaterialId.Grass, i * 17f, false);
            }
        }

        private GameObject CreateCube(string name, Transform parent, Vector3 position, Vector3 scale, MapMaterialId materialId, float yaw = 0f, bool enableCollider = true)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            ApplyMaterial(cube, materialId);

            if (!enableCollider)
            {
                Collider collider = cube.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }

            GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);
            return cube;
        }

        private GameObject CreateLocalCube(string name, Transform parent, Vector3 localPosition, Vector3 scale, MapMaterialId materialId, float yaw = 0f, bool enableCollider = true)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = localPosition;
            cube.transform.localScale = scale;
            cube.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            ApplyMaterial(cube, materialId);

            if (!enableCollider)
            {
                Collider collider = cube.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.DestroyImmediate(collider);
                }
            }

            GameObjectUtility.SetStaticEditorFlags(cube, StaticEditorFlags.BatchingStatic | StaticEditorFlags.NavigationStatic);
            return cube;
        }

        private GameObject CreateCylinder(string name, Transform parent, Vector3 localPosition, float diameter, float height, float baseY, MapMaterialId materialId)
        {
            GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cylinder.name = name;
            cylinder.transform.SetParent(parent, false);
            cylinder.transform.localPosition = new Vector3(localPosition.x, baseY + height * 0.5f, localPosition.z);
            cylinder.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            ApplyMaterial(cylinder, materialId);
            return cylinder;
        }

        private void ApplyMaterial(GameObject target, MapMaterialId materialId)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = materials.Get(materialId);
            }
        }
    }
}
