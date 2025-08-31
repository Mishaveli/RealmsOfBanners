using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CityListItem : MonoBehaviour
{
    [Header("UI Refs")]
    public TMP_InputField nameInput;
    public Button selectButton;
    public Button deleteButton;

    [HideInInspector] public City city;

    void Awake()
    {
        nameInput.onEndEdit.AddListener(OnNameEdited);
        selectButton.onClick.AddListener(OnSelect);
        if (deleteButton) deleteButton.onClick.AddListener(OnDelete);
    }

    public void Bind(City c)
    {
        city = c;
        nameInput.text = c.cityName;
    }

    void OnNameEdited(string newValue)
    {
        if (city) city.Rename(newValue);
    }

    void OnSelect()
    {
        if (city) CityRegistry.SetSelected(city);
    }

    void OnDelete()
    {
        if (!city) return;
        var go = city.gameObject;
        CityRegistry.Unregister(city);
        Destroy(go);
    }
}
