using CatQuarium.Shop.Economy;
using UnityEngine;

namespace CatQuarium.Aquatics.Fishing
{
    /// <summary>
    /// One caught fish. Its quality multiplies what it sells for: 1 plus its base quality, condition and mutation.
    /// </summary>
    public readonly struct FishCatch
    {
        public readonly FishSO Species;
        /// From 0 (normal) to 1 (great). Fixed for life.
        public readonly float BaseQuality;
        /// From -1 to 1, by how well it has been kept.
        public readonly float Condition;
        /// All the condition it has ever lost, which comes off the best it can reach.
        public readonly float ConditionLost;
        /// A rare colour.
        public readonly bool Mutated;

        public FishCatch(FishSO species, float baseQuality = 0f, bool mutated = false, float condition = 0f,
            float conditionLost = 0f)
        {
            Species = species;
            BaseQuality = Mathf.Clamp01(baseQuality);
            Mutated = mutated;
            Condition = Mathf.Clamp(condition, -1f, 1f);
            ConditionLost = Mathf.Max(0f, conditionLost);
        }

        public float Multiplier => 1f + BaseQuality + Condition + (Mutated ? 1f : 0f);
        public float BestCondition => Mathf.Max(-1f, 1f - ConditionLost);

        /// The same fish after its condition rises, or falls with a negative change.
        public FishCatch WithConditionChange(float change)
        {
            float condition = change < 0f
                ? Mathf.Max(-1f, Condition + change)
                : Mathf.Max(Condition, Mathf.Min(BestCondition, Condition + change));
            float lost = ConditionLost + Mathf.Max(0f, Condition - condition);
            return new FishCatch(Species, BaseQuality, Mutated, condition, lost);
        }

        /// What it sells for, in cents, at its species' price in cents.
        public int SaleValue(int price)
        {
            return Money.Round(price * (double)Multiplier);
        }

        /// How the fish reads in a list.
        public string Describe()
        {
            string rare = Mutated ? "   rare" : string.Empty;
            return $"{Species.DisplayName}   {Multiplier:0.00}x   cond {Condition:+0.00;-0.00;0.00}{rare}";
        }
    }
}
