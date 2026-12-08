using CatQuarium.Checkout;
using CatQuarium.Customers;
using CatQuarium.Building;
using CatQuarium.Cleaning;
using CatQuarium.Day;
using CatQuarium.Economy;
using CatQuarium.Equipment;
using CatQuarium.Fishing;
using CatQuarium.Interaction;
using CatQuarium.Player;
using CatQuarium.Stock;
using CatQuarium.Tanks;
using CatQuarium.UI;
using UnityEngine;
using UnityEngine.UIElements;
using static CatQuarium.Editor.BuilderUtility;

namespace CatQuarium.Editor
{
    /// Builds the HUD and the screens a player sees for their own cat.
    internal static class HudBuilder
    {
        /// The parts of the HUD other components need.
        internal struct Hud
        {
            public GameObject Root;
            public UIDocument Document;
            public DocumentLabel BuildHint;
            public DocumentLabel CarryHint;
            public PlayerInteractor Interactor;
        }

        internal static Hud Build(FishingController angler, PlayerFishBucket bucket, FirstPersonController player,
            PlayerHands hands, Transform aim, BuildCatalogSO catalog)
        {
            GameObject root = new GameObject("HUD");
            UIDocument document = AddDocument(root, "Hud");

            FishingHud fishing = root.AddComponent<FishingHud>();
            Set(fishing, "fishing", angler);
            Set(fishing, "bucket", bucket);
            Set(fishing, "document", document);

            PlayerInteractor interactor = root.AddComponent<PlayerInteractor>();
            Set(interactor, "player", player);
            Set(interactor, "hands", hands);
            Set(interactor, "aim", aim);
            Set(interactor, "catalog", catalog);
            Set(interactor, "interact", PlayerAction("Interact"));
            Set(interactor, "hint", AddLabel(root, document, "interactHint"));

            Set(root.AddComponent<DayTimelineHud>(), "document", document);
            Set(root.AddComponent<FinsHud>(), "document", document);
            Set(root.AddComponent<DirtHud>(), "document", document);

            FishInventoryPanel inventory = root.AddComponent<FishInventoryPanel>();
            Set(inventory, "player", player);
            Set(inventory, "document", document);
            Set(inventory, "bucket", bucket);
            Set(inventory, "toggle", PlayerAction("Inventory"));

            TankPanel tank = root.AddComponent<TankPanel>();
            Set(tank, "player", player);
            Set(tank, "document", document);
            Set(tank, "bucket", bucket);
            Set(tank, "interactor", interactor);

            PricePanel price = root.AddComponent<PricePanel>();
            Set(price, "player", player);
            Set(price, "document", document);
            Set(price, "interactor", interactor);

            HandOverPanel handOver = root.AddComponent<HandOverPanel>();
            Set(handOver, "player", player);
            Set(handOver, "document", document);
            Set(handOver, "interactor", interactor);
            Set(handOver, "bucket", bucket);

            TillPanel till = root.AddComponent<TillPanel>();
            Set(till, "player", player);
            Set(till, "document", document);
            Set(till, "interactor", interactor);

            return new Hud
            {
                Root = root,
                Document = document,
                BuildHint = AddLabel(root, document, "buildHint"),
                CarryHint = AddLabel(root, document, "carryHint"),
                Interactor = interactor
            };
        }

        internal static void BuildHotbar(Hud hud, PlayerHotbar hotbar)
        {
            HotbarHud view = hud.Root.AddComponent<HotbarHud>();
            Set(view, "hotbar", hotbar);
            Set(view, "document", hud.Document);
        }

        /// Added separately, once the player component that does the placing exists.
        internal static void BuildBuildMenu(Hud hud, FirstPersonController player, PlayerBuilder builder,
            BuildCatalogSO catalog)
        {
            BuildMenuPanel menu = hud.Root.AddComponent<BuildMenuPanel>();
            Set(menu, "player", player);
            Set(menu, "document", hud.Document);
            Set(menu, "catalog", catalog);
            Set(menu, "builder", builder);
            Set(menu, "toggle", PlayerAction("Build"));
            Set(menu, "previousTab", PlayerAction("Previous"));
            Set(menu, "nextTab", PlayerAction("Next"));
        }

        /// Added separately, once the player component it sends orders through exists.
        internal static void BuildOrderPanel(Hud hud, FirstPersonController player, PlayerCarrier carrier,
            ProductCatalogSO products)
        {
            EndDayButton endDay = hud.Root.AddComponent<EndDayButton>();
            Set(endDay, "document", hud.Document);

            OrderPanel order = hud.Root.AddComponent<OrderPanel>();
            Set(order, "player", player);
            Set(order, "document", hud.Document);
            Set(order, "interactor", hud.Interactor);
            Set(order, "catalog", products);
            Set(order, "carrier", carrier);
            Set(order, "endDay", endDay);
        }
    }
}
