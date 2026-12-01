using System.ComponentModel;

namespace FlowZapas.WinForms.UI;

/// <summary>
/// BindingList con soporte nativo de ordenamiento ascendente/descendente al hacer clic en los encabezados de DataGridView.
/// </summary>
public class SortableBindingList<T> : BindingList<T>
{
    private bool _isSorted;
    private PropertyDescriptor? _sortProperty;
    private ListSortDirection _sortDirection = ListSortDirection.Ascending;

    public SortableBindingList() : base() { }
    public SortableBindingList(IEnumerable<T> list) : base(list.ToList()) { }

    protected override bool SupportsSortingCore => true;
    protected override bool IsSortedCore => _isSorted;
    protected override PropertyDescriptor? SortPropertyCore => _sortProperty;
    protected override ListSortDirection SortDirectionCore => _sortDirection;

    protected override void ApplySortCore(PropertyDescriptor prop, ListSortDirection direction)
    {
        if (Items is not List<T> list) return;

        list.Sort((a, b) =>
        {
            var valA = prop.GetValue(a);
            var valB = prop.GetValue(b);

            int cmp;
            if (valA == null && valB == null) cmp = 0;
            else if (valA == null) cmp = -1;
            else if (valB == null) cmp = 1;
            else if (valA is string sa && valB is string sb)
                cmp = string.Compare(sa, sb, StringComparison.CurrentCultureIgnoreCase);
            else if (valA is IComparable compA)
                cmp = compA.CompareTo(valB);
            else
                cmp = string.Compare(valA.ToString(), valB.ToString(), StringComparison.CurrentCultureIgnoreCase);

            return direction == ListSortDirection.Ascending ? cmp : -cmp;
        });

        _sortProperty = prop;
        _sortDirection = direction;
        _isSorted = true;
        OnListChanged(new ListChangedEventArgs(ListChangedType.Reset, -1));
    }

    protected override void RemoveSortCore()
    {
        _isSorted = false;
        _sortProperty = null;
    }
}
