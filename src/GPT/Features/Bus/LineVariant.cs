using System.Text.Json.Serialization;

namespace GPT.Features.Bus;

/// <summary>
/// What a <see cref="Line"/> covers of its <see cref="MasterLine"/>.
/// OASA only gives this in the text of the line description.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum LineVariant
{
    /// <summary>No marker in the description eg: school lines.</summary>
    Other,
    /// <summary>The full circle, <c>(ΚΥΚΛΙΚΗ)</c>.</summary>
    Circular,
    /// <summary>The section that starts at the marked point, <c>(ΑΠΟ ...)</c>.</summary>
    From,
    /// <summary>The section that ends at the marked point, <c>(ΕΩΣ ...)</c>.</summary>
    To,
}
