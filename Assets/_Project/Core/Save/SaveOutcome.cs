namespace ChaosWorld.Core.Save
{
    /// <summary>
    /// Result of a Save call. Immutable. Carries either fresh metadata
    /// (success) or a human-readable failure reason.
    /// </summary>
    public sealed class SaveOutcome
    {
        public bool          Success  { get; }
        public string        Message  { get; }
        public SaveMetadata  Metadata { get; }

        private SaveOutcome(bool success, string message, SaveMetadata metadata)
        {
            Success  = success;
            Message  = message;
            Metadata = metadata;
        }

        public static SaveOutcome Ok(SaveMetadata metadata)
            => new SaveOutcome(true, null, metadata);

        public static SaveOutcome Fail(string message)
            => new SaveOutcome(false, message ?? "save failed", null);
    }
}
