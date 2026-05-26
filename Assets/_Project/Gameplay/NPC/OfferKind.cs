namespace ChaosWorld.Gameplay.NPC
{
    /// <summary>
    /// Direction of a trade <em>from the NPC's point of view</em>. The
    /// spec lists both "buy" and "sell" as trade rules; the same NPC can
    /// expose both kinds of offers simultaneously.
    ///
    ///   • <see cref="Sell"/> — NPC is selling, the visitor is buying.
    ///     The visitor pays <c>basePrice × (200 − affinity)/100</c>
    ///     (the spec formula). The NPC's inventory decreases.
    ///
    ///   • <see cref="Buy"/> — NPC is buying, the visitor is selling.
    ///     The visitor receives <c>basePrice × 100 / (200 − affinity)</c>
    ///     (the natural inverse of the buy formula — see ARCHITECTURE
    ///     §15 for the design note). The NPC's inventory increases.
    /// </summary>
    public enum OfferKind
    {
        /// <summary>NPC sells to visitor (visitor buys).</summary>
        Sell = 0,

        /// <summary>NPC buys from visitor (visitor sells).</summary>
        Buy = 1,
    }
}
