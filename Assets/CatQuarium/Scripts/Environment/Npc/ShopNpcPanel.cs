using CatQuarium.Player.Interaction;
using UnityEngine.UIElements;

namespace CatQuarium.Environment.Npc
{
    /// The screen for talking to a shopkeeper: their name, role and what they say.
    public class ShopNpcPanel : InteractionPanel
    {
        protected override string PanelName => "npcPanel";

        private void OnEnable()
        {
            Hide();
        }

        /// Shows the shopkeeper saying a line, unless another screen is open.
        public void Open(ShopNpc npc, string line)
        {
            if (!TryOpenPanel()) return;

            Panel.Q<Label>("npcName").text = $"{npc.Config.NpcName}, {npc.Config.Role}";
            Panel.Q<Label>("npcText").text = line;
        }
    }
}
