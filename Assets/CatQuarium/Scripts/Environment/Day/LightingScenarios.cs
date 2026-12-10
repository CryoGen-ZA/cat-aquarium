namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// The times of day the bounce light is baked for, and how the game blends between them.
    /// </summary>
    public static class LightingScenarios
    {
        /// Name and point in the day, from 0 to 1, of each bake, in order.
        public static readonly (string Name, float Progress)[] All =
        {
            ("Morning", 0.05f),
            ("Midday", 0.4f),
            ("Evening", 0.78f),
            ("Night", 1f)
        };

        /// The two bakes either side of a point in the day, and how far it is from the first to the second.
        public static (string From, string To, float Blend) At(float progress)
        {
            int next = 1;
            while (next < All.Length - 1 && progress > All[next].Progress)
            {
                next++;
            }

            (string from, float start) = All[next - 1];
            (string to, float end) = All[next];
            float blend = (progress - start) / (end - start);
            return (from, to, blend < 0f ? 0f : blend > 1f ? 1f : blend);
        }
    }
}
