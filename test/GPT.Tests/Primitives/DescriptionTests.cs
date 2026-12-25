using GPT.Primitives;

namespace GPT.Tests.Primitives;

/// <summary>
/// The text of a <see cref="Description"/> falls back to the other language when the current one has none.
/// </summary>
public sealed class DescriptionTests
{
    // OASA sends "" for a missing text, eg: master line 217-229 has a Greek text and an English "".
    [Test]
    [Arguments("", "ΠΕΙΡΑΙΑΣ-ΑΓ. ΔΗΜΗΤΡΙΟΣ-ΣΤ. ΔΑΦΝΗ")]
    [Arguments("PIRAEUS - AG. DIMITRIOS", "")]
    [Arguments(null, "ΠΕΙΡΑΙΑΣ-ΑΓ. ΔΗΜΗΤΡΙΟΣ-ΣΤ. ΔΑΦΝΗ")]
    [Arguments("PIRAEUS - AG. DIMITRIOS", null)]
    public async Task An_empty_text_falls_back_to_the_other_language(string? english, string? greek)
    {
        var description = new Description { English = english, Greek = greek };

        await Assert.That(description.ToString()).IsNotEmpty();
    }
}
