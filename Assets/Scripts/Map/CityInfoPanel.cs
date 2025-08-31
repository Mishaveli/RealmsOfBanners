using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CityInfoPanel : MonoBehaviour
{
    [Header("Wiring")]
    public GameObject root;           // das Panel-Objekt (kann dieses GameObject sein)
    public TMP_Text nameText;
    public TMP_Text typeText;
    public TMP_Text populationText;

    [Header("Rename")]
    public TMP_InputField renameInput;
    public Button renameButton;

    City _current;

    void Awake()
    {
        if (!root) root = gameObject;
        Hide();

        if (renameButton)
            renameButton.onClick.AddListener(ApplyRename);

        // Enter-Return im Input akzeptieren
        if (renameInput)
            renameInput.onSubmit.AddListener(_ => ApplyRename());
    }

    public void Show(City city)
    {
        _current = city;
        if (!_current)
        {
            Hide();
            return;
        }

        // Texte setzen
        if (nameText)        nameText.text = _current.cityName;
        if (typeText)        typeText.text = _current.cityType.ToString();
        if (populationText)  populationText.text = _current.population.ToString("N0");

        // Rename-Feld vorfüllen
        if (renameInput) renameInput.text = _current.cityName;

        // Panel sichtbar
        if (root) root.SetActive(true);
    }

    public void Hide()
    {
        if (root) root.SetActive(false);
        _current = null;
    }

    void ApplyRename()
    {
        if (!_current || !renameInput) return;
        var newName = renameInput.text;
        _current.Rename(newName);

        // Anzeige updaten
        if (nameText) nameText.text = _current.cityName;
    }
}
