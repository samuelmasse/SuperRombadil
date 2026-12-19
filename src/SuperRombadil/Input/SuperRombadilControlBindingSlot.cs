namespace SuperRombadil;

/// <summary>One existing binding pill rendered inside a control row.</summary>
public readonly record struct SuperRombadilControlBindingSlot(int BindingIndex, string Label, bool IsGamepad);
