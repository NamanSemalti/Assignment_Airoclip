namespace GhostExpress.Domain
{
    /// <summary>Turns variable frame time into whole simulation steps.</summary>
    public sealed class StepClock
    {
        double accumulated;

        public StepClock(int tickMs)
        {
            TickMs = tickMs;
        }

        public int TickMs { get; }

        /// <summary>Progress from the last step towards the next, 0 to 1.</summary>
        public float Alpha => (float)(accumulated / TickMs);

        public void Add(double milliseconds)
        {
            if (milliseconds > 0) accumulated += milliseconds;
        }

        public bool TryConsumeStep()
        {
            if (accumulated < TickMs) return false;
            accumulated -= TickMs;
            return true;
        }

        public void Reset() => accumulated = 0;
    }
}
