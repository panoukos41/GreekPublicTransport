using AndroidX.RecyclerView.Widget;

namespace GPT.Abstractions;

public interface IViewSearch
{
    ViewSearch Search { get; }

    public void Deconstruct(out ViewSearch search)
    {
        search = Search;
    }
}

public class ViewSearch
{
    public required RecyclerView.Adapter Adapter { get; init; }

    public required Action<string?> Search { get; init; }

    public void Deconstruct(out  RecyclerView.Adapter adapter, out Action<string?> search)
    {
        adapter = Adapter;
        search = Search;
    }
}
