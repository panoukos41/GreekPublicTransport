using Fisher;
using Fisher.Linq;
using Fisher.Patching;
using JasperFx.Events;
using System.Linq.Expressions;

namespace GPT.Common.Storage;

/// <summary>
/// Stores documents (the models, found by their <c>Id</c> property) in a SQLite file using Fisher.
/// </summary>
/// <remarks>
/// A failed operation is a <see cref="Problem"/> that holds the exception, a missing id is a
/// <c>Problem.NotFound</c> problem. Tables are created the first time a type is used
/// (Fisher prints the sql of that to the console).
/// A multi-tenanted storage keeps each tenant's documents apart in the same tables (a <c>tenant_id</c> column,
/// the key is the tenant and the id): <see cref="ForTenant"/> gives a storage that only sees one tenant.
/// </remarks>
public sealed class DocumentStorage : IAsyncDisposable
{
    private readonly DocumentStore store;
    private readonly string? tenant;
    private readonly bool ownsStore;

    /// <param name="path">The full path of the SQLite file, the directory is created when it is missing.</param>
    /// <param name="multiTenanted">True to keep documents per tenant, set when the file is created and kept after.</param>
    public DocumentStorage(string path, bool multiTenanted = false)
    {
        if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
        }

        store = DocumentStore.For(options =>
        {
            options.Connection($"Data Source={path}");
            if (multiTenanted) options.Policies.AllDocumentsAreMultiTenanted();
        });
        ownsStore = true;
    }

    private DocumentStorage(DocumentStore store, string tenant)
    {
        this.store = store;
        this.tenant = tenant;
    }

    /// <summary>
    /// The same file, seeing only the documents of <paramref name="tenantId"/>; what it saves belongs to it.
    /// Only for a multi-tenanted storage. It does not need to be disposed, the storage it came from does.
    /// </summary>
    public DocumentStorage ForTenant(string tenantId) => new(store, tenantId);

    private IQuerySession QuerySession() => tenant is null ? store.QuerySession() : store.QuerySession(tenant);

    private IDocumentSession WriteSession() => tenant is null ? store.LightweightSession() : store.LightweightSession(tenant);

    /// <summary>
    /// Find the document with the given <paramref name="id"/>.
    /// </summary>
    public async Task<Result<T>> Find<T>(string id, CancellationToken ct = default) where T : class
    {
        var result = await FindMany<T>([id], ct);
        if (!result.IsOk(out var items, out var problem)) return problem;

        return items.Length > 0
            ? items[0]
            : Problem.NotFound with { Detail = $"{typeof(T).Name} '{id}' is not stored." };
    }

    /// <summary>
    /// Find the documents with the given <paramref name="ids"/>, ids that are not stored are left out
    /// and the order is not guaranteed.
    /// </summary>
    public Task<Result<T[]>> FindMany<T>(IEnumerable<string> ids, CancellationToken ct = default) where T : class =>
        Result.From((storage: this, ids, ct), static async Task<T[]> (s) =>
        {
            await using var session = s.storage.QuerySession();
            return [.. await session.LoadManyAsync<T>(s.ct, [.. s.ids])];
        });

    /// <summary>
    /// Find all documents of the type.
    /// </summary>
    public Task<Result<T[]>> FindAll<T>(CancellationToken ct = default) where T : class =>
        Result.From((storage: this, ct), static async Task<T[]> (s) =>
        {
            await using var session = s.storage.QuerySession();
            return [.. await session.Query<T>().ToListAsync(s.ct)];
        });

    /// <summary>
    /// Find the documents that match the <paramref name="predicate"/>.
    /// </summary>
    public Task<Result<T[]>> Query<T>(Expression<Func<T, bool>> predicate, CancellationToken ct = default) where T : class =>
        Result.From((storage: this, predicate, ct), static async Task<T[]> (s) =>
        {
            await using var session = s.storage.QuerySession();
            return [.. await session.Query<T>().Where(s.predicate).ToListAsync(s.ct)];
        });

    /// <summary>
    /// Insert the documents, the ones that exist are replaced.
    /// </summary>
    public Task<Result<None>> Set<T>(IEnumerable<T> items, CancellationToken ct = default) where T : class =>
        Result.From((storage: this, items, ct), static async Task<None> (s) =>
        {
            await using var session = s.storage.WriteSession();
            session.Store([.. s.items]);
            await session.SaveChangesAsync(s.ct);
            return None.Value;
        });

    /// <summary>
    /// Change some fields of the document with the given <paramref name="id"/>, the others stay as they are.
    /// Nothing happens when it is not stored.
    /// </summary>
    /// <param name="patch">The fields to change, eg: <c>p => p.Set(x => x.Name, name)</c>.</param>
    public Task<Result<None>> Patch<T>(string id, Action<IPatchExpression<T>> patch, CancellationToken ct = default) where T : class =>
        Result.From((storage: this, id, patch, ct), static async Task<None> (s) =>
        {
            await using var session = s.storage.WriteSession();
            s.patch(session.Patch<T>(s.id));
            await session.SaveChangesAsync(s.ct);
            return None.Value;
        });

    /// <summary>
    /// Delete the document with the given <paramref name="id"/>.
    /// </summary>
    public Task<Result<None>> Delete<T>(string id, CancellationToken ct = default) where T : class =>
        Result.From((storage: this, id, ct), static async Task<None> (s) =>
        {
            await using var session = s.storage.WriteSession();
            session.Delete<T>(s.id);
            await session.SaveChangesAsync(s.ct);
            return None.Value;
        });

    /// <summary>
    /// Delete the documents that match the <paramref name="predicate"/>.
    /// </summary>
    public Task<Result<None>> Delete<T>(Expression<Func<T, bool>> predicate, CancellationToken ct = default) where T : class =>
        Result.From((storage: this, predicate, ct), static async Task<None> (s) =>
        {
            await using var session = s.storage.WriteSession();
            session.DeleteWhere(s.predicate);
            await session.SaveChangesAsync(s.ct);
            return None.Value;
        });

    /// <summary>
    /// Delete all documents of the type.
    /// </summary>
    public Task<Result<None>> Clear<T>(CancellationToken ct = default) where T : class =>
        Result.From((storage: this, ct), static async Task<None> (s) =>
        {
            await using var session = s.storage.WriteSession();
            session.DeleteWhere<T>(static _ => true);
            await session.SaveChangesAsync(s.ct);
            return None.Value;
        });

    /// <summary>
    /// Delete every document of the tenant this storage sees, of every type; the other tenants stay.
    /// Only for a storage from <see cref="ForTenant"/>.
    /// </summary>
    public Task<Result<None>> ClearTenant(CancellationToken ct = default) =>
        Result.From((storage: this, ct), static async Task<None> (s) =>
        {
            if (s.storage.tenant is not { } tenant) throw new InvalidOperationException("Only a storage of one tenant can clear it.");

            await s.storage.store.Advanced.DeleteAllTenantDataAsync(tenant, s.ct);
            return None.Value;
        });

    public ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        return ownsStore ? store.DisposeAsync() : ValueTask.CompletedTask;
    }
}
