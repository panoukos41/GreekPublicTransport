using Android.Views;
using AndroidX.RecyclerView.Widget;
using Google.Android.Material.Divider;
using GPT.Abstractions;
using GPT.UI.Android.Common;

namespace GPT.Bus;

public sealed class LineCollectionView : FragmentBase<LineCollectionViewModel>, IViewSearch, IViewIsLoading
{
    public ViewSearch Search { get; }

    public IObservable<bool> IsLoading { get; }

    public LineCollectionView() : base(R.Layout.Bus_LineCollectionView)
    {
        IsLoading = ViewModel!.GetLines.IsExecuting;
        Search = new()
        {
            Search = (search) => ViewModel.Search = search,
            Adapter = ViewModel!.Lines.ToRecyclerAdapter(
                resource: R.Layout.Bus_LineCollectionView_Item,
                onBind: (v, line, d) =>
                {
                    v.FindViewById<TextView>(R.Id.title)!.Text = line.Name;
                    v.FindViewById<TextView>(R.Id.description)!.Text = line.Description;
                },
                clickedItem: line => Services.Resolve<INavigationHost>().NavigateToLine(line.Id))
        };
    }

    private RecyclerAdapter<Line>? _lineAdapter;

    public override void OnCreateView(View view, Bundle? savedInstanceState, CompositeDisposable disposables)
    {
        var recycler = (RecyclerView)view;

        _lineAdapter ??= ViewModel!.Lines.FirstAsync().ToRecyclerAdapter(
            resource: R.Layout.Bus_LineCollectionView_Item,
            onBind: (v, line, d) =>
            {
                v.FindViewById<TextView>(R.Id.title)!.Text = line.Name;
                v.FindViewById<TextView>(R.Id.description)!.Text = line.Description;
            },
            clickedItem: line => Services.Resolve<INavigationHost>().NavigateToLine(line.Id));

        recycler.Setup(view);
        recycler.AddItemDecoration(new MaterialDividerItemDecoration(Context!, LinearLayoutManager.Vertical)
        {
            LastItemDecorated = false,
            DividerInsetStart = 16.ToDp(Resources.DisplayMetrics!),
            DividerInsetEnd = 16.ToDp(Resources.DisplayMetrics!)
        });
        recycler.SetAdapter(_lineAdapter);
    }
}
