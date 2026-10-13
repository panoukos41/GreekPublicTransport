using Android.Views;
using Android.Views.Animations;
using AndroidX.RecyclerView.Widget;
using Google.Android.Material.BottomAppBar;
using Google.Android.Material.FloatingActionButton;
using GPT.Abstractions;
using GPT.App;
using GPT.Common;
using GPT.Components;
using ReactiveUI;
using System.Diagnostics;
using SearchView = Google.Android.Material.Search.SearchView;
using Toolbar = AndroidX.AppCompat.Widget.Toolbar;

namespace GPT.UI.Android;

[Activity(MainLauncher = true, Theme = "@style/AppTheme")]
public sealed class Shell : ActivityBase
{
    private readonly NavigationHost host = (NavigationHost)Services.Resolve<INavigationHost>();
    private readonly IPreferencesProvider preferences = Services.Resolve<IPreferencesProvider>();
    private readonly IBookmarkStorage bookmarks = Services.Resolve<IBookmarkStorage>();

    private readonly CompositeDisposable disposables = new();
    private MenuGroup defaultActions = null!;
    private MenuGroup viewActions = null!;

    private Toolbar Toolbar => FindCachedView<Toolbar>(R.Id.toolbar);
    private SearchView SearchView => FindCachedView<SearchView>(R.Id.searchView);
    private RecyclerView SearchViewRecycler => FindCachedView<RecyclerView>(R.Id.searchViewRecycler);
    private BottomAppBar BottomBar => FindCachedView<BottomAppBar>(R.Id.bottomBar);
    private FloatingActionButton BottomFab => FindCachedView<FloatingActionButton>(R.Id.bottomFab);
    private View Spinner => FindCachedView<View>(R.Id.spinner);

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(R.Layout.Shell);

        defaultActions = new(BottomBar.Menu!, 0);
        SetupDefaultActions();
        viewActions = new(BottomBar.Menu!, 5);
        SearchViewRecycler.Setup(this);


        var navDisposables = new CompositeDisposable().DisposeWith(disposables);
        var whenNavigated = host.WhenNavigated(h =>
        {
            navDisposables.Clear();
            viewActions.Clear();
            HideLoading();

            bookmarks
                .Contains(host.CurrentRequest?.Path ?? string.Empty)
                .Select(r => r ? ShowRemoveBookmark() : ShowSetBookmark())
                .Subscribe();

            BottomBar.Visibility = h.CurrentView is IViewNoBottomBar ? ViewStates.Gone : ViewStates.Visible;
            BottomFab.Visibility = h.CurrentView is IViewNoBottomBar ? ViewStates.Gone : ViewStates.Visible;
            if (h.CurrentView is not IViewFor view)
            {
                return;
            }
            if (view.ViewModel is IViewModelTitle viewModel)
            {
                viewModel.Title
                    .SubscribeOnMain(t => Toolbar.Title = t)
                    .DisposeWith(navDisposables);
            }
            if (view is IViewIsLoading(var isLoading))
            {
                isLoading
                    .DistinctUntilChanged()
                    .ObserveOnMain()
                    .Select(x => x ? ShowLoading() : HideLoading())
                    .Subscribe()
                    .DisposeWith(navDisposables);
            }
            if (view is IViewSearch(var search))
            {
                SetupSearch(search, navDisposables);
            }
            if (view is IViewActions(var actions))
            {
                foreach (var action in actions)
                {
                    viewActions.Add(action);
                }
            }
            if (view is IViewAction(var viewAction))
            {
                viewActions.Add(viewAction);
            }
        })
        .DisposeWith(disposables);

        BottomBar.Events().NavigationClick.Subscribe(e =>
        {
        }).DisposeWith(disposables);

        BottomFab.Events().Click.Subscribe(e =>
        {
        })
        .DisposeWith(disposables);

        host.SetFragmentManager(SupportFragmentManager)
            .SetFragmentContainerId(R.Id.fragmentContainer);

        if (savedInstanceState is null)
        {
            host.Navigate(preferences.LandingPage ?? "oasa");
            //.NavigateToLine(new("1363"));  // 214
            //.NavigateToStop(new("60589")); // Byzantino Mouseio
            //.NavigateToSettings();
        }
    }

    private void SetupSearch(ViewSearch search, CompositeDisposable disposables)
    {
        SearchViewRecycler.SetAdapter(search.Adapter);

        SearchView.EditText
            .Events()
            .TextChanged
            .Subscribe(e => search.Search(e.Text?.String()))
            .DisposeWith(disposables);

        viewActions.Add(action: new()
        {
            Icon = R.Drawable.ic_search,
            Name = "Search",
            Command = ReactiveCommand.Create(SearchView.Show)
        });

        disposables.Add(Disposable.Create(() =>
        {
            SearchView.Hide();
            SearchViewRecycler.SetAdapter(null);
        }));
    }

    private void SetupDefaultActions()
    {
        defaultActions.Add(new ViewAction
        {
            Name = "Home",
            Icon = R.Drawable.ic_home,
            Command = ReactiveCommand.Create(() =>
            {
                host.NavigateToHome();
            })
        });
        defaultActions.Add(show: ShowAsAction.Never, action: new ViewAction
        {
            Name = "Settings",
            Icon = R.Drawable.ic_settings,
            Command = ReactiveCommand.Create(() =>
            {
                host.NavigateToSettings();
            })
        });
        defaultActions.Add(show: ShowAsAction.Never, action: new ViewAction
        {
            Name = "Set Landing Page",
            Icon = R.Drawable.ic_home,
            Command = ReactiveCommand.Create(() =>
            {
                preferences.LandingPage = host.CurrentRequest;
            })
        });
    }

    private Void ShowSetBookmark()
    {
        if (defaultActions.Contains(x => x.Icon is R.Drawable.ic_bookmark_border))
            return Void.Value;

        defaultActions.Remove(x => x.Icon is R.Drawable.ic_bookmark);
        defaultActions.Add(new()
        {
            Name = "Add Bookmark",
            Icon = R.Drawable.ic_bookmark_border,
            Command = ReactiveCommand.Create(() =>
            {
                bookmarks.Add(new()
                {
                    Id = new(host.CurrentRequest!.Path),
                    Description = "aa",
                    Path = "oo",
                    Title = "yy",
                    Created = DateOnly.FromDateTime(DateTime.Now)
                }).Subscribe();
                ShowRemoveBookmark();
            })
        });
        return Void.Value;
    }

    private Void ShowRemoveBookmark()
    {
        if (defaultActions.Contains(x => x.Icon is R.Drawable.ic_bookmark))
            return Void.Value;

        defaultActions.Remove(x => x.Icon is R.Drawable.ic_bookmark_border);
        defaultActions.Add(new()
        {
            Name = "Remove Bookmark",
            Icon = R.Drawable.ic_bookmark,
            Command = ReactiveCommand.Create(() =>
            {
                bookmarks.Remove(host.CurrentRequest!.Path).Subscribe();
                ShowSetBookmark();
            })
        });
        return Void.Value;
    }

    private Void ShowLoading()
    {
        if (Spinner.Visibility is ViewStates.Visible)
            return Void.Value;
        Spinner.StartAnimation(new RotateAnimation(0, 360, Dimension.RelativeToSelf, 0.5f, Dimension.RelativeToSelf, 0.5f)
        {
            Interpolator = new LinearInterpolator(),
            Duration = 1250,
            RepeatCount = Animation.Infinite
        });
        Spinner.Visibility = ViewStates.Visible;
        return Void.Value;
    }

    private Void HideLoading()
    {
        if (Spinner.Visibility is ViewStates.Gone)
            return Void.Value;
        Spinner.ClearAnimation();
        Spinner.Visibility = ViewStates.Gone;
        return Void.Value;
    }

    public override void OnBackPressed()
    {
        if (SearchView.IsShowing)
        {
            SearchView.Hide();
        }
        else if (host.Count <= 1)
        {
            Finish();
        }
        else
        {
            host.GoBack();
        }
    }

    protected override void OnDestroy()
    {
        Services.Resolve<ICacheStorage>().Checkpoint().Subscribe();
        disposables.Dispose();
        base.OnDestroy();
    }
}
