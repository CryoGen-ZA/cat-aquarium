namespace CatQuarium.Fishing
{
    /// One caught fish.
    public readonly struct FishCatch
    {
        public readonly FishSO Species;
        public readonly float LengthCm;

        public FishCatch(FishSO species, float lengthCm)
        {
            Species = species;
            LengthCm = lengthCm;
        }

        /// How the fish reads in a list.
        public string Describe()
        {
            return $"{Species.DisplayName}   {LengthCm:0.0} cm   {Species.Water}";
        }
    }
}
