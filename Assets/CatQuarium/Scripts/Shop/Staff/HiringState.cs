namespace CatQuarium.Shop.Staff
{
    /// How far the search for a worker has got. Saved by number, so only add to the end.
    public enum HiringStage : byte
    {
        /// No listing and no worker.
        None,
        /// A listing is up, waiting for a reply.
        Listed,
        /// Someone has replied and awaits an answer.
        Applied,
        Hired
    }

    /// <summary>
    /// The job listing, the applicant or the worker. Each step does nothing unless it makes sense from where things
    /// stand, so a request that arrives late or twice is harmless.
    /// </summary>
    public struct HiringState
    {
        public HiringStage Stage;
        public string Name;
        public string Message;
        /// Cents a day.
        public int Wage;
        /// The first day of work. Set on hiring.
        public int StartDay;
        /// Counts the applicants, so an answer meant for an earlier one is ignored.
        public int Number;

        public bool Post()
        {
            if (Stage != HiringStage.None) return false;

            Stage = HiringStage.Listed;
            return true;
        }

        public bool Withdraw()
        {
            if (Stage != HiringStage.Listed && Stage != HiringStage.Applied) return false;

            Clear();
            return true;
        }

        public bool Apply(string name, string message, int wage)
        {
            if (Stage != HiringStage.Listed) return false;

            Stage = HiringStage.Applied;
            Name = name;
            Message = message;
            Wage = wage;
            Number++;
            return true;
        }

        /// Hires the applicant, to start the day after <paramref name="today"/>.
        public bool Accept(int number, int today)
        {
            if (Stage != HiringStage.Applied || number != Number) return false;

            Stage = HiringStage.Hired;
            StartDay = today + 1;
            return true;
        }

        /// Turns the applicant down. The listing stays up.
        public bool Decline(int number)
        {
            if (Stage != HiringStage.Applied || number != Number) return false;

            Clear();
            Stage = HiringStage.Listed;
            return true;
        }

        public bool Dismiss()
        {
            if (Stage != HiringStage.Hired) return false;

            Clear();
            return true;
        }

        /// Whether there is a worker whose first day has come.
        public bool HasStarted(int today)
        {
            return Stage == HiringStage.Hired && today >= StartDay;
        }

        /// What is owed for a day, in cents.
        public int WageDue(int today)
        {
            return HasStarted(today) ? Wage : 0;
        }

        // The count carries on, so numbers are never reused.
        private void Clear()
        {
            this = new HiringState { Number = Number };
        }
    }
}
