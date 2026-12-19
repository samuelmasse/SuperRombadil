namespace SuperRombadil;

public partial class SuperRombadilControls
{
    private static void AppendDefinitionRows(InputActionDefinition def, List<SuperRombadilControlRebindRow> rows)
    {
        var category = def.Id.Context is "BridgeTrigger" or "Emulator" or "Engine"
            ? "Emulator"
            : string.IsNullOrWhiteSpace(def.Category) ? def.Id.Context : def.Category;

        if (def.Kind == InputActionKind.Axis)
        {
            var neg = string.IsNullOrWhiteSpace(def.NegativeLabel) ? "Negative" : Capitalize(def.NegativeLabel);
            var pos = string.IsNullOrWhiteSpace(def.PositiveLabel) ? "Positive" : Capitalize(def.PositiveLabel);
            rows.Add(new(def.Id, 0, category, $"{def.DisplayName} ({neg})"));
            rows.Add(new(def.Id, 1, category, $"{def.DisplayName} ({pos})"));
            return;
        }

        if (def.Kind == InputActionKind.Vector2)
        {
            rows.Add(new(def.Id, 0, category, $"{def.DisplayName} Up"));
            rows.Add(new(def.Id, 1, category, $"{def.DisplayName} Down"));
            rows.Add(new(def.Id, 2, category, $"{def.DisplayName} Left"));
            rows.Add(new(def.Id, 3, category, $"{def.DisplayName} Right"));
            return;
        }

        rows.Add(new(def.Id, -1, category, def.DisplayName));
    }

    private static string Capitalize(string value) =>
        value.Length > 0 ? char.ToUpperInvariant(value[0]) + value[1..] : value;

    private static bool TryStripCompositeStep(InputBinding binding, InputStep step, out InputBinding? stripped)
    {
        var matched = false;
        var steps = binding.Steps.ToArray();

        for (var i = 0; i < steps.Length; i++)
        {
            if (steps[i] == step)
            {
                steps[i] = default;
                matched = true;
            }
        }

        if (!matched)
        {
            stripped = binding;
            return false;
        }

        stripped = HasAnyStep(steps) ? new(binding.Kind, steps, binding.Processors) : null;
        return true;
    }

    private static bool HasCompositeStep(
        List<InputBinding> bindings,
        InputBindingKind kind,
        int stepIndex,
        InputStep target)
    {
        for (var i = 0; i < bindings.Count; i++)
        {
            if (bindings[i].Kind == kind && bindings[i].Steps[stepIndex] == target)
                return true;
        }

        return false;
    }

    private static int FindCompositeWithEmptyStep(List<InputBinding> bindings, InputBindingKind kind, int stepIndex)
    {
        for (var i = 0; i < bindings.Count; i++)
        {
            if (bindings[i].Kind == kind && bindings[i].Steps[stepIndex].IsEmpty)
                return i;
        }

        return -1;
    }

    private static void ClearDuplicateCompositeStep(
        List<InputBinding> bindings,
        InputBindingKind kind,
        int stepIndex,
        int keepIndex,
        InputStep value)
    {
        for (var i = 0; i < bindings.Count; i++)
        {
            if (i != keepIndex && bindings[i].Kind == kind && bindings[i].Steps[stepIndex] == value)
                bindings[i] = ReplaceCompositeStep(bindings[i], stepIndex, default);
        }
    }

    private static InputBinding ReplaceCompositeStep(InputBinding binding, int stepIndex, InputStep replacement)
    {
        var steps = binding.Steps.ToArray();
        steps[stepIndex] = replacement;
        return new(binding.Kind, steps, binding.Processors);
    }

    private static void PruneEmptyComposites(List<InputBinding> bindings)
    {
        for (var i = bindings.Count - 1; i >= 0; i--)
        {
            if (bindings[i].Kind is InputBindingKind.AxisComposite or InputBindingKind.Vector2Composite
                && !HasAnyStep(bindings[i].Steps))
                bindings.RemoveAt(i);
        }
    }

    private static bool HasAnyStep(ReadOnlySpan<InputStep> steps)
    {
        for (var i = 0; i < steps.Length; i++)
        {
            if (!steps[i].IsEmpty)
                return true;
        }

        return false;
    }
}
