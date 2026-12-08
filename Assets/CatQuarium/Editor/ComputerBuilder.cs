using CatQuarium.Computer;
using CatQuarium.Day;
using CatQuarium.Stock;
using FishNet.Object;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UIElements;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Makes the desk's monitor into a working computer.
    internal static class ComputerBuilder
    {
        private const string TexturePath = Root + "/Generated/ComputerScreen.renderTexture";
        private const int Width = 1200;
        private const int Height = 800;

        internal static void Build(ProductCatalogSO products)
        {
            Transform desk = GameObject.Find(TownBuilder.DeskName).transform;
            RenderTexture texture = CreateTexture();
            Transform screen = CreateScreen(desk, texture);

            // Its own object: one with a NetworkObject is switched off until a session spawns it, and the desk should
            // still be there before then.
            GameObject terminalObject = new GameObject("Terminal", typeof(NetworkObject));
            terminalObject.transform.SetParent(desk, false);
            BoxCollider reach = terminalObject.AddComponent<BoxCollider>();
            reach.center = new Vector3(0f, 1.1f, 0f);
            reach.size = new Vector3(0.7f, 0.56f, 0.4f);

            UIDocument document = AddDocument(terminalObject, "Computer", "ComputerPanel", settings =>
            {
                settings.targetTexture = texture;
                settings.scaleMode = PanelScaleMode.ConstantPixelSize;
                settings.scale = 1f;
                settings.clearColor = true;
                settings.colorClearValue = Color.black;
                // Ahead of the HUD, so that clicks on the monitor reach it; anywhere else they pass through.
                settings.sortingOrder = 1f;
            });

            EndDayButton endDay = terminalObject.AddComponent<EndDayButton>();
            Set(endDay, "document", document);
            ComputerDesktop desktop = terminalObject.AddComponent<ComputerDesktop>();
            Set(desktop, "document", document);
            Set(desktop, "screen", screen);
            Set(desktop, "products", products);
            Set(desktop, "endDay", endDay);
            Set(terminalObject.AddComponent<ComputerTerminal>(), "desktop", desktop);
        }

        private static RenderTexture CreateTexture()
        {
            RenderTexture texture = new RenderTexture(Width, Height, GraphicsFormat.R8G8B8A8_SRGB,
                GraphicsFormat.D24_UNorm_S8_UInt)
            {
                name = "ComputerScreen",
                filterMode = FilterMode.Trilinear
            };
            SaveGenerated(texture, "ComputerScreen.renderTexture");
            return AssetDatabase.LoadAssetAtPath<RenderTexture>(TexturePath);
        }

        // A quad is seen from its negative Z side, so it is turned to face the front of the desk.
        private static Transform CreateScreen(Transform desk, Texture texture)
        {
            Material material = CreateMaterial("Screen", "Universal Render Pipeline/Unlit", Color.white);
            material.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(material);

            Transform screen = CreateProp("Display", PrimitiveType.Quad, desk, material);
            screen.localPosition = new Vector3(0f, 1.12f, -0.12f);
            screen.localRotation = Quaternion.Euler(0f, 180f, 0f);
            screen.localScale = new Vector3(0.54f, 0.36f, 1f);
            return screen;
        }
    }
}
