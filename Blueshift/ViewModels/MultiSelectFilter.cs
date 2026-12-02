namespace Blueshift.ViewModels;

/// <summary>Everything the checkbox dropdown partial (_MultiSelect.cshtml) needs to render one filter.</summary>
/// <param name="Name">Query string key, e.g. "customer" (repeated once per ticked box).</param>
/// <param name="Label">Visible field label, e.g. "Customer".</param>
/// <param name="PluralNoun">Used in the summary when several are ticked, e.g. "3 customers".</param>
/// <param name="Options">Every value that can be ticked.</param>
/// <param name="Selected">Values currently ticked. None ticked means no filter (all).</param>
public record MultiSelectFilter(
    string Name,
    string Label,
    string PluralNoun,
    IReadOnlyList<string> Options,
    IReadOnlyList<string> Selected)
{
    public string Summary => Selected.Count switch
    {
        0 => $"All {PluralNoun}",
        1 => Selected[0],
        var n => $"{n} {PluralNoun}",
    };
}
