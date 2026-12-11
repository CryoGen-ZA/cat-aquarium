using CatQuarium.Aquatics.Fishing;
using CatQuarium.Aquatics.Tanks;
using UnityEngine;

namespace CatQuarium.Aquatics.Breeding
{
    /// Lets the pair in a tank have young overnight.
    [RequireComponent(typeof(FishTank))]
    public class BreedingTank : MonoBehaviour, ITankNote
    {
        [SerializeField] private BreedingSO config;
        [SerializeField] private FishingSO fishing;

        private FishTank _tank;

        public FishTank Tank => _tank != null ? _tank : _tank = GetComponent<FishTank>();

        public string Note
        {
            get
            {
                switch (BreedingRules.Check(Tank.Tank, Tank.Contents))
                {
                    case BreedingRefusal.NeedsPair: return "Breeds with exactly two fish of one species";
                    case BreedingRefusal.DifferentSpecies: return "Will not breed: the two are different species";
                    case BreedingRefusal.NoRoom: return "Will not breed: no room for young";
                    default: return $"{Tank.Contents[0].Species.DisplayName} pair: breeds overnight";
                }
            }
        }

        /// Adds the night's young, if the tank's fish breed. Host only.
        public void Breed()
        {
            foreach (FishCatch young in BreedingRules.Offspring(Tank.Tank, Tank.Contents, config,
                         fishing.MutationChance, () => Random.value))
            {
                Tank.TryAdd(young);
            }
        }
    }
}
