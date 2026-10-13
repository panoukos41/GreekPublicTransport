using Android.Views;
using AndroidX.Preference;
using GPT.Components.Preferences;
using ReactiveUI;
using System.ComponentModel;
using System.Reactive;

namespace GPT.Abstractions;

public abstract class PreferenceFragmentBase : PreferenceFragmentBase<object>
{
    protected PreferenceFragmentBase() : base(false)
    {
    }
}

public abstract class PreferenceFragmentBase<TViewModel> : PreferenceFragmentCompat,
    IViewFor<TViewModel>,
    ICanActivate,
    IReactiveObject
    where TViewModel : class
{
    private readonly Subject<Unit> _activated = new();
    private readonly Subject<Unit> _deactivated = new();
    private readonly CompositeDisposable disposables = new();
    private TViewModel? _viewModel;

    /// <inheritdoc/>
    public TViewModel? ViewModel
    {
        get => _viewModel;
        set => this.RaiseAndSetIfChanged(ref _viewModel, value);
    }

    /// <inheritdoc/>
    object? IViewFor.ViewModel
    {
        get => _viewModel;
        set => _viewModel = (TViewModel?)value;
    }

    private PreferenceFragmentBase()
    {
    }

    protected PreferenceFragmentBase(bool initViewModel = true)
    {
        Activated.Subscribe(ActivatedAction);
        Deactivated.Subscribe(DeactivatedAction);

        if (initViewModel)
        {
            ViewModel = Services.Resolve<TViewModel>();
        }
    }

    public override void OnCreatePreferences(Bundle? savedInstanceState, string? rootKey)
    {
        SetPreferencesFromResource(R.Layout.Abstractions_PreferenceFragmentBase, rootKey);
        
        var screen = PreferenceScreen!.Wrap().DisposeWith(disposables);
        CreatePreferences(screen);
        screen.Build();
    }

    public abstract void CreatePreferences(IPreferenceScreenWrapper preferenceScreen);

    public override sealed View? OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState)
    {
        return base.OnCreateView(inflater, container, savedInstanceState);
    }

    public override sealed void OnViewCreated(View view, Bundle? savedInstanceState)
    {
        base.OnViewCreated(view, savedInstanceState);
    }

    public override void OnDestroyView()
    {
        disposables.Clear();
        base.OnDestroyView();
    }

    private void ActivatedAction(Unit obj)
    {
        if (ViewModel is IActivatableViewModel vm)
        {
            vm.Activator.Activate();
        }
    }

    private void DeactivatedAction(Unit obj)
    {
        if (ViewModel is IActivatableViewModel vm)
        {
            vm.Activator.Deactivate();
        }
    }

    public override void OnPause()
    {
        base.OnPause();
        _deactivated.OnNext(Unit.Default);
    }

    public override void OnResume()
    {
        base.OnResume();
        _activated.OnNext(Unit.Default);
    }

    /// <inheritdoc/>
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _activated.Dispose();
            _deactivated.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Reactive

    /// <inheritdoc/>
    public event PropertyChangingEventHandler? PropertyChanging;

    /// <inheritdoc/>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Gets a signal when the fragment is activated.
    /// </summary>
    public IObservable<Unit> Activated => _activated.AsObservable();

    /// <summary>
    /// Gets a signal when the fragment is deactivated.
    /// </summary>
    public IObservable<Unit> Deactivated => _deactivated.AsObservable();

    /// <inheritdoc/>
    void IReactiveObject.RaisePropertyChanging(PropertyChangingEventArgs args) => PropertyChanging?.Invoke(this, args);

    /// <inheritdoc/>
    void IReactiveObject.RaisePropertyChanged(PropertyChangedEventArgs args) => PropertyChanged?.Invoke(this, args);

    #endregion
}
