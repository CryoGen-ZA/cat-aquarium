using System.Linq;
using CatQuarium.Day;
using CatQuarium.Shop;
using CatQuarium.UI;
using CatQuarium.World;
using FishNet.Object;
using UnityEngine;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Hangs the open/closed sign beside the door of the shop that can be entered.
    internal static class ShopSignBuilder
    {
        private const float Width = 1.2f;
        private const float Height = 0.6f;
        private const float FaceThickness = 0.04f;
        private const float StandOff = 0.08f;
        private const float TextMargin = 0.1f;
        // Between the doorway and the window to the right of someone facing the shop.
        private const float FromDoorMiddle = -1.97f;
        private const float AboveGround = 1.35f;
        private const float PixelsPerMetre = 100f;

        internal static void Build(TownSO town, ReserveHeightmap heightmap, DayCycle cycle)
        {
            TownBuilding shop = town.Buildings.First(building => building.Enterable);
            Vector2 centre = town.Centre + shop.Offset;
            Vector3 ground = new Vector3(centre.x, heightmap.GroundHeight(centre.x, centre.y), centre.y);
            Quaternion facing = Quaternion.LookRotation(new Vector3(shop.Facing.x, 0f, shop.Facing.y));

            GameObject root = new GameObject("ShopSign", typeof(NetworkObject));
            root.transform.SetPositionAndRotation(
                ground + facing * new Vector3(FromDoorMiddle, AboveGround, shop.Size.z * 0.5f), facing);

            // Closed to begin with, so the open face is turned to the wall.
            Transform board = new GameObject("Board").transform;
            board.SetParent(root.transform, false);
            board.localPosition = new Vector3(0f, 0f, StandOff);
            board.localRotation = Quaternion.Euler(0f, 180f, 0f);
            CreateFace(board, "OPEN", CreateLitMaterial("SignOpen", new Color(0.13f, 0.5f, 0.2f)), Vector3.forward);
            CreateFace(board, "CLOSED", CreateLitMaterial("SignClosed", new Color(0.65f, 0.14f, 0.12f)), Vector3.back);

            ShopSign sign = root.AddComponent<ShopSign>();
            Set(sign, "cycle", cycle);
            Set(sign, "board", board);
            Set(sign, "standOff", StandOff);
            Set(sign, "halfWidth", Width * 0.5f);
        }

        // Half of the board's thickness, with its word on the outer side.
        private static void CreateFace(Transform board, string word, Material material, Vector3 side)
        {
            CreateSolid(word, board, material, side * (FaceThickness * 0.5f),
                new Vector3(Width, Height, FaceThickness));
            // Text is readable from its negative Z side.
            DocumentLabel label = CreateWorldText("Sign", board, side * (FaceThickness + 0.005f),
                Quaternion.LookRotation(-side), new Vector2(Width - TextMargin * 2f, Height), PixelsPerMetre);
            label.Text = word;
        }
    }
}
