namespace ChaosWorld.Core.Save
{
    /// <summary>
    /// Result of a Load call. Immutable. On success holds the deserialized
    /// state and its metadata.
    /// </summary>
    public sealed class LoadOutcome<TState> where TState : class
    {
        public bool          Success  { get; }
        public string        Message  { get; }
        public TState        State    { get; }
        public SaveMetadata  Metadata { get; }

        private LoadOutcome(bool success, string message, TState state, SaveMetadata metadata)
        {
            Success  = success;
            Message  = message;
            State    = state;
            Metadata = metadata;
        }

        public static LoadOutcome<TState> Ok(TState state, SaveMetadata metadata)
            => new LoadOutcome<TState>(true, null, state, metadata);

        public static LoadOutcome<TState> Fail(string message)
            => new LoadOutcome<TState>(false, message ?? "load failed", null, null);
    }
}
