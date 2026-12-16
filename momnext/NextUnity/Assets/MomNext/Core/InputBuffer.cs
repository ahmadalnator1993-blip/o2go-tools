namespace MomNext.Core
{
    /// Keeps one gesture for up to 120 ms so an early swipe still happens when it becomes valid.
    public sealed class InputBuffer
    {
        Act _act; float _at = -999;
        public float Window = RunRules.InputBuffer;
        public void Push(Act a, float now) { _act = a; _at = now; }
        public void Clear() { _act = Act.None; _at = -999; }
        public bool Pending(float now) => _act != Act.None && now - _at <= Window;
        /// Returns the buffered act if it is still fresh and valid now, and removes it.
        public Act Take(float now, System.Func<Act, bool> valid)
        {
            if (_act == Act.None) return Act.None;
            if (now - _at > Window) { Clear(); return Act.None; }
            if (!valid(_act)) return Act.None;
            var a = _act; Clear(); return a;
        }
    }
}
