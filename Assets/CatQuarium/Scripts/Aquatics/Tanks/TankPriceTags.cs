using System;
using System.Collections.Generic;
using CatQuarium.Shop.Economy;
using CatQuarium.Aquatics.Fishing;
using UnityEngine;

namespace CatQuarium.Aquatics.Tanks
{
    /// Price tags on a tank's glass, one for each species in it.
    public class TankPriceTags : PriceTagGroup
    {
        [SerializeField] private FishTank tank;

        private readonly List<string> _lines = new List<string>();

        protected override void Start()
        {
            tank.Changed += Refresh;
            base.Start();
        }

        protected override void OnDestroy()
        {
            tank.Changed -= Refresh;
            base.OnDestroy();
        }

        protected override void Refresh()
        {
            Describe(tank.Contents, PriceOf, LineCount, _lines);
            // Tags are numbered from the bottom up, so that the lines sit low on the glass and read downwards.
            for (int i = 0; i < LineCount; i++)
            {
                SetLine(i, i < _lines.Count ? _lines[_lines.Count - 1 - i] : null);
            }
        }

        /// <summary>
        /// Fills <paramref name="lines"/> with a line per species. When there are more species than
        /// <paramref name="maxLines"/>, the last line counts the ones left out.
        /// </summary>
        public static void Describe(IReadOnlyList<FishCatch> fish, Func<ISellable, int> priceOf, int maxLines,
            List<string> lines)
        {
            List<FishSO> species = new List<FishSO>();
            for (int i = 0; i < fish.Count; i++)
            {
                if (!species.Contains(fish[i].Species))
                {
                    species.Add(fish[i].Species);
                }
            }

            lines.Clear();
            int named = species.Count > maxLines ? maxLines - 1 : species.Count;
            for (int i = 0; i < named; i++)
            {
                lines.Add(Format(species[i].DisplayName, priceOf(species[i])));
            }

            if (named < species.Count)
            {
                lines.Add($"+{species.Count - named} more");
            }
        }
    }
}
