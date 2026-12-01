using UnityEngine;

public class SelectableBuildingAsset : MonoBehaviour
{
    public enum AssetCategory
    {
        Room,
        Equipment
    }

    [Header("Identity")]
    [SerializeField] private string assetId = "room_1";
    [SerializeField] private string displayName = "Room 1";
    [SerializeField] private AssetCategory category = AssetCategory.Room;

    [Header("Visual Highlight")]
    [SerializeField] private GameObject selectionIndicator;

    public string AssetId => assetId;
    public string DisplayName => displayName;
    public AssetCategory Category => category;

    public void SetSelected(bool isSelected)
    {
        if (selectionIndicator != null)
        {
            Debug.Log(displayName + " SetSelected " + isSelected);
            selectionIndicator.SetActive(isSelected);
        }
    }
}
