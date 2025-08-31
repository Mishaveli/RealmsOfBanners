using UnityEngine;
using TMPro;

public class SelectedCityNameBinder : MonoBehaviour
{
    public TMP_Text selectedCityName;

    void OnEnable()
    {
        CityRegistry.SelectedChanged += UpdateLabel;
        UpdateLabel(CityRegistry.Selected);
    }

    void OnDisable()
    {
        CityRegistry.SelectedChanged -= UpdateLabel;
    }

    void UpdateLabel(City c)
    {
        if (!selectedCityName) return;
        selectedCityName.text = c ? c.cityName : "";
    }
}
