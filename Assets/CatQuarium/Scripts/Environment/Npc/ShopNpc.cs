using CatQuarium.Player.Interaction;
using UnityEngine;

namespace CatQuarium.Environment.Npc
{
    /// <summary>
    /// A shopkeeper who stands in a town shop and talks. It is part of the scene on every machine and keeps no state that
    /// others need to see, so it uses no network object.
    /// </summary>
    public class ShopNpc : MonoBehaviour, IInteractable
    {
        [SerializeField] private ShopNpcSO config;

        private int _spoken;

        public ShopNpcSO Config => config;

        /// The line to say after <paramref name="previous"/>, going round the list; the first line when none was said.
        public static int NextLine(int previous, int count)
        {
            return count <= 0 ? 0 : (previous + 1) % count;
        }

        public string GetPrompt(PlayerInteractor who)
        {
            return $"E: talk to {config.NpcName}";
        }

        public void Interact(PlayerInteractor who)
        {
            who.GetComponent<ShopNpcPanel>().Open(this, config.Lines[_spoken]);
            _spoken = NextLine(_spoken, config.Lines.Length);
        }

        private void OnValidate()
        {
            if (config == null)
            {
                Debug.LogError($"{name}: needs its shop NPC config.", this);
            }
        }
    }
}
