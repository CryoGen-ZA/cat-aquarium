namespace CatQuarium.Environment.Day
{
    /// <summary>
    /// A part of the day began, or was already under way when this machine joined.
    /// Morning with a higher day number means the day was ended.
    /// </summary>
    public readonly struct DayPhaseChanged
    {
        public DayPhaseChanged(int day, DayPhase phase)
        {
            Day = day;
            Phase = phase;
        }

        public int Day { get; }
        public DayPhase Phase { get; }
    }

    /// A time listed in the day config was reached.
    public readonly struct DayEventReached
    {
        public DayEventReached(int day, DayPhase phase, string name)
        {
            Day = day;
            Phase = phase;
            Name = name;
        }

        public int Day { get; }
        public DayPhase Phase { get; }
        public string Name { get; }
    }
}
