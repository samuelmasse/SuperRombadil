namespace SuperRombadil;

/// <summary>Metadata summary for one numbered save-state slot of the active ROM.</summary>
public readonly record struct SuperRombadilStateSlotInfo(int Slot, bool Exists, DateTime? SavedLocalTime);
