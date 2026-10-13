using Android.Views;
using Google.Android.Material.BottomSheet;


namespace GPT.Components;

public delegate View OnCreateView(LayoutInflater inflater, ViewGroup? container, Bundle? savedInstanceState);

public abstract class BottomSheet : BottomSheetDialogFragment
{
}
