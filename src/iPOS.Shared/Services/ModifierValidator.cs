using iPOS.Shared.Models;

namespace iPOS.Shared.Services;

public sealed record ModifierValidationResult(bool IsValid, IReadOnlyList<string> Errors);

public static class ModifierValidator
{
    /// <summary>
    /// Validates selected modifier options against each ModifierGroup's min/max selection rules.
    /// </summary>
    public static ModifierValidationResult Validate(
        IEnumerable<ModifierGroup> groups,
        IEnumerable<SelectedModifier> selectedModifiers)
    {
        var errors = new List<string>();
        var selectedByGroup = selectedModifiers
            .GroupBy(m => m.GroupId)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var group in groups)
        {
            var count = selectedByGroup.TryGetValue(group.Id, out var list) ? list.Count : 0;

            if (count < group.MinSelections)
            {
                errors.Add(group.MinSelections == 1
                    ? $"Please select an option for '{group.Name}'."
                    : $"Please select at least {group.MinSelections} options for '{group.Name}'.");
            }

            if (count > group.MaxSelections)
            {
                errors.Add($"You can select at most {group.MaxSelections} option(s) for '{group.Name}'.");
            }

            if (list is not null)
            {
                var validOptionIds = group.Options.Select(o => o.Id).ToHashSet();
                foreach (var chosen in list)
                {
                    if (!validOptionIds.Contains(chosen.OptionId))
                    {
                        errors.Add($"Option '{chosen.OptionName}' is not valid for '{group.Name}'.");
                    }
                }
            }
        }

        return new ModifierValidationResult(errors.Count == 0, errors);
    }
}
