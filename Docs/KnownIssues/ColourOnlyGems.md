# Normal gem identification and colour accessibility

**26 December 2026.** [Phase 18.3](../Phases/PHASE18_EXECUTION.md) added a distinct Orbital Energy symbol to each normal colour. Tiles and all three HUD tiers use the same precomposited sprites. Editor checks included grayscale and simulated protan, deutan and tritan vision at the smallest goal size. Phone readability remains open under [FEAT-009](../BACKLOG.md).

## Phase 12 observation and original proposal

The six normal gems (Red, Green, Blue, Yellow, Purple, Orange) share one octagonal gem silhouette and are told apart mainly by colour. Players with colour-vision deficiency may confuse some pairs (for example Red and Green, or Blue and Purple). The HUD goal icon uses the same sprites, so it inherits the issue. The specials are not affected: each has its own shape.

Possible later work: give each colour its own silhouette or inner symbol (a source-art change), check the set with a colour-blindness simulator and in grayscale, and consider an optional colour-blind mode. This is art/presentation only: `TileType` identity and every Core rule stay unchanged.
