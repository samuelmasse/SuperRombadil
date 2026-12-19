namespace SuperRombadil;

/// <summary>One display row inside <see cref="SuperRombadilControlsMenu"/> representing a digital action or composite step.</summary>
public readonly record struct SuperRombadilControlRebindRow(
    InputActionId ActionId,
    int CompositeStep,
    string Category,
    string DisplayName);
