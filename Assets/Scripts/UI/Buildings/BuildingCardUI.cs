using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BuildingCardUI : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] Image portraitImage;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text costText;
    [SerializeField] Button buildButton;

    BuildingData data;
    System.Action<BuildingData> onBuild;

    public void Bind(BuildingData d, bool canBuild, System.Action<BuildingData> onBuildClicked)
    {
        data = d;
        onBuild = onBuildClicked;

        if (portraitImage)
        {
            portraitImage.sprite = d.portrait;
            portraitImage.preserveAspect = true;
            portraitImage.enabled = d.portrait != null;
        }
        if (titleText) titleText.text = d.displayName;
        if (costText)  costText.text  = $"{d.goldCost} 🪙";

        if (buildButton)
        {
            buildButton.interactable = canBuild;
            buildButton.onClick.RemoveAllListeners();
            buildButton.onClick.AddListener(() => onBuild?.Invoke(data));
        }
    }
}
