using System.Collections.Generic;
using UnityEngine;

public static class CityRegistry
{
    public static readonly List<City> Cities = new();
    public static City Selected;

    public static event System.Action ListChanged;   // UI neu bauen
    public static event System.Action<City> SelectedChanged;

    public static void Register(City c)
    {
        if (!Cities.Contains(c))
        {
            Cities.Add(c);
            ListChanged?.Invoke();
        }
    }

    public static void Unregister(City c)
    {
        if (Cities.Remove(c))
        {
            if (Selected == c) Selected = null;
            ListChanged?.Invoke();
            SelectedChanged?.Invoke(Selected);
        }
    }

    public static void SetSelected(City c)
    {
        if (Selected == c) return;
        if (Selected) Selected.SetSelected(false);
        Selected = c;
        if (Selected) Selected.SetSelected(true);
        SelectedChanged?.Invoke(Selected);
    }
}
