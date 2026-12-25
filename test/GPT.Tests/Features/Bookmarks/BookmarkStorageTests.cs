using GPT.Common.Storage;
using GPT.Features.Bookmarks;

namespace GPT.Tests.Features.Bookmarks;

/// <summary>
/// The order of the <see cref="BookmarkStorage"/>: the user's, new bookmarks last.
/// </summary>
public sealed class BookmarkStorageTests : IAsyncDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"gpt-tests-{Guid.NewGuid():N}.sqlite3");
    private readonly DocumentStorage _user;
    private readonly BookmarkStorage _bookmarks;

    public BookmarkStorageTests()
    {
        _user = new DocumentStorage(_path);
        _bookmarks = new BookmarkStorage(_user);
    }

    [Test]
    public async Task A_new_bookmark_goes_last()
    {
        await Save(Stop("1"));
        await Save(Stop("2"));
        await Save(Stop("3"));

        await Assert.That(await Ids()).IsEquivalentTo(["oasa/stops/1", "oasa/stops/2", "oasa/stops/3"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    [Test]
    public async Task A_saved_bookmark_keeps_its_place_and_takes_the_new_hint()
    {
        await Save(Stop("1"));
        await Save(Stop("2"));
        await Save(Stop("1") with { Hint = "to work" });

        var list = await List();
        await Assert.That(list.Select(static bookmark => bookmark.Id)).IsEquivalentTo(["oasa/stops/1", "oasa/stops/2"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(list[0].Hint).IsEqualTo("to work");
    }

    [Test]
    public async Task The_order_is_the_users()
    {
        await Save(Stop("1"));
        await Save(Stop("2"));
        await Save(Stop("3"));

        var list = await List();
        await _bookmarks.Reorder([list[2], list[0], list[1]]);
        await Save(Stop("4"));

        await Assert.That(await Ids()).IsEquivalentTo(["oasa/stops/3", "oasa/stops/1", "oasa/stops/2", "oasa/stops/4"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    public async ValueTask DisposeAsync()
    {
        await _user.DisposeAsync();
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(_path)!, Path.GetFileName(_path) + "*"))
        {
            File.Delete(file);
        }
    }

    private static Bookmark Stop(string id) => new()
    {
        Id = $"oasa/stops/{id}",
        Name = $"STOP {id}",
    };

    private async Task Save(Bookmark bookmark)
    {
        if ((await _bookmarks.Save(bookmark)).IsEr(out var problem))
        {
            throw new InvalidOperationException($"The bookmark was not saved: {problem.Detail}", problem.Exception);
        }
    }

    private async Task<Bookmark[]> List()
    {
        if (!(await _bookmarks.List()).IsOk(out var list, out var problem))
        {
            throw new InvalidOperationException($"The bookmarks did not load: {problem.Detail}", problem.Exception);
        }
        return list;
    }

    private async Task<string[]> Ids() => [.. (await List()).Select(static bookmark => bookmark.Id)];
}
