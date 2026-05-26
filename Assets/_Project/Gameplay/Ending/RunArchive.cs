using System;
using System.Collections.Generic;

namespace ChaosWorld.Gameplay.Ending
{
    /// <summary>
    /// Append-only collection of completed <see cref="RunSummary"/>
    /// records. The spec is explicit: <em>"append only, no overwrite"</em>.
    /// Once a summary is appended:
    ///
    ///   • It can never be removed.
    ///   • Its index never changes.
    ///   • The entry itself is a value type and therefore unmodifiable.
    ///
    /// The archive lives in memory and is owned by <see cref="EndingRuntime"/>.
    /// Persistence — if and when it becomes a feature — is Bootstrap +
    /// Save's job; the Ending module never touches Save by contract.
    /// </summary>
    public sealed class RunArchive
    {
        private readonly List<RunSummary> _entries;

        public RunArchive()
        {
            _entries = new List<RunSummary>();
        }

        public int Count => _entries.Count;

        public IReadOnlyList<RunSummary> Entries => _entries;

        public RunSummary this[int index]
        {
            get
            {
                if (index < 0 || index >= _entries.Count)
                    throw new ArgumentOutOfRangeException(nameof(index), "archive index out of range");
                return _entries[index];
            }
        }

        /// <summary>
        /// Append a summary and return its index. Always succeeds for
        /// non-default summaries; throws on a default (uninitialized)
        /// struct to prevent silent corruption of the archive.
        /// </summary>
        internal int Append(in RunSummary summary)
        {
            if (string.IsNullOrEmpty(summary.Reward.Title))
                throw new ArgumentException("RunSummary missing Title — refusing to archive an uninitialized record", nameof(summary));

            int index = _entries.Count;
            _entries.Add(summary);
            return index;
        }
    }
}
