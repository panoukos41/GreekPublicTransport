using Android.Views;
using AndroidX.RecyclerView.Widget;
using Google.Android.Material.Divider;
using GPT.Abstractions;
using GPT.UI.Android.Common;
using ReactiveUI;

namespace GPT.Bus;

using static GPT.Bus.StopDetailsViewModel;

public sealed class StopDetailsView : FragmentBase<StopDetailsViewModel>, IViewIsLoading
{
    private RecyclerAdapter<RouteViewModel>? routeAdapter;

    public IObservable<bool> IsLoading { get; }

    public StopDetailsView() : base(R.Layout.Bus_StopDetailsView)
    {
        IsLoading = Observable
            .CombineLatest(new[]{
                ViewModel!.GetStop.IsExecuting,
                ViewModel!.GetRoutes.IsExecuting,
                ViewModel!.GetArrivals.IsExecuting
            })
            .Select(executions => executions.Any(x => x));
    }

    public override void OnCreateView(View view, Bundle? savedInstanceState, CompositeDisposable disposables)
    {
        routeAdapter ??= ViewModel!.Routes.ToRecyclerAdapter(
            resource: R.Layout.Bus_StopDetailsView_Route,
            onBind: (v, item, d) =>
            {
                v.FindViewById<TextView>(R.Id.id)!.Text = item.Route.Name;
                v.FindViewById<TextView>(R.Id.title)!.Text = item.Route.Description;
                var subtitle = v.FindViewById<TextView>(R.Id.subtitle)!;

                item.WhenAnyValue(x => x.Arrival)
                    .Subscribe(arrival => subtitle.Text = arrival?.Display ?? RouteArrival.Empty)
                    .DisposeWith(d);
            },
            clickedItem: item => Services.Resolve<INavigationHost>().NavigateToLine(item!.Route.LineId));

        var recycler = view.FindViewById<RecyclerView>(R.Id.routesView)!;
        recycler.Setup(view);
        recycler.AddItemDecoration(new MaterialDividerItemDecoration(Context!, LinearLayoutManager.Vertical)
        {
            LastItemDecorated = false,
            DividerInsetStart = 16.ToDp(Resources.DisplayMetrics!),
            DividerInsetEnd = 16.ToDp(Resources.DisplayMetrics!)
        });
        recycler.SetAdapter(routeAdapter);
    }
}
