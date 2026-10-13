using Android.Views;
using GPT.Abstractions;
using ReactiveUI;

namespace GPT.Components;

public sealed class MenuGroup : Java.Lang.Object, IMenuItemOnMenuItemClickListener
{
    private readonly int groupId;
    private readonly Dictionary<int, ViewAction> actions = new();
    private readonly IMenu menu;
    private readonly uint order;

    public MenuGroup(IMenu menu, uint order = 0)
    {
        groupId = GetHashCode();
        this.menu = menu;
        this.order = order;
    }

    public void Execute(int actionId)
    {
        if (actions.TryGetValue(actionId, out var action))
        {
            action.Command?.Invoke().Dispose();
        }
    }

    public void Execute(IMenuItem menuItem)
    {
        Execute(menuItem.ItemId);
    }

    public void Execute(AndroidX.AppCompat.Widget.Toolbar.MenuItemClickEventArgs args)
    {
        Execute(args.Item!.ItemId);
    }

    public bool Contains(int id)
    {
        return actions.ContainsKey(id);
    }

    public bool Contains(Func<ViewAction, bool> predicate)
    {
        return actions.Values.Any(predicate);
    }

    public int Add(ViewAction action, uint order = 0, ShowAsAction show = ShowAsAction.Always)
    {
        var hash = action.GetHashCode();
        actions.Add(hash, action);
        menu.Add(groupId, hash, (int)(order + this.order + actions.Count), action.Name)!
            .SetIcon(action.Icon)
            .SetOnMenuItemClickListener(this)
            .SetShowAsAction(show);

        return hash;
    }

    public void Remove(int id)
    {
        menu.RemoveItem(id);
        actions.Remove(id);
    }

    public void Remove(Func<ViewAction, bool> predicate)
    {
        if (actions.Values.Where(predicate).FirstOrDefault() is { } action)
        {
            Remove(action.GetHashCode());
        }
    }

    public void Clear()
    {
        menu.RemoveGroup(groupId);
        actions.Clear();
    }

    public bool OnMenuItemClick(IMenuItem item)
    {
        Execute(item);
        return true;
    }
}
