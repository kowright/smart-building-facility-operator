using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class BuildingSelectionController : MonoBehaviour
{
    public Action<string> OnSelectionChanged;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public List<SelectableBuildingAsset> buildingAssets;
    private string SelectedAssetId;


    [Header("Raycast & Drag Guard")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private LayerMask selectableLayerMask = ~0;
    [SerializeField] private float maxClickDragPixels = 6f;
    [SerializeField] private bool clearSelectionOnEscape = true;

    private Vector2 _pointerDownPos;
    private bool _trackingClick;
    private bool _pointerStartedOverUI;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        RefreshSelectionVisuals();
    }

    void Start()
    {
        
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (clearSelectionOnEscape && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            ClearSelection();
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            Debug.Log("no mouse");
            return;
        }

        Vector2 currentPointerPos = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame)
        {
            Debug.Log("mouse was clicked");
            _pointerDownPos = currentPointerPos;
            _pointerStartedOverUI = IsPointerOverUI();
            _trackingClick = !_pointerStartedOverUI;
        }
        else if (mouse.leftButton.wasReleasedThisFrame)
        {
            Debug.Log("mouse was released");
            bool wasTracking = _trackingClick;
            _trackingClick = false;

            if (!wasTracking || _pointerStartedOverUI || IsPointerOverUI())
            {
                return;
            }

            float dragDistance = Vector2.Distance(_pointerDownPos, currentPointerPos);
            if (dragDistance > maxClickDragPixels)
            {
                return;
            }

            PerformSelectionRaycast(currentPointerPos);
        }
    }
    private void PerformSelectionRaycast(Vector2 screenPosition)
    {
        Debug.Log("PerformSelectionRaycast");
        if (targetCamera == null)
        {
            Debug.Log("no target camera");
            return;
        }

        Ray ray = targetCamera.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, selectableLayerMask))
        {
            Debug.Log("Raycast got something");
            SelectableBuildingAsset asset = hit.collider.GetComponentInParent<SelectableBuildingAsset>();
            if (asset != null)
            {
                Debug.Log("Clicked " + asset.AssetId);
                SelectAsset(asset.AssetId);
                return;
            }
            Debug.Log("wasn't a SelectableBuildingAsset");
        }
        Debug.Log("no raycast hit");

        // Clicked empty space or a non-selectable mesh
        ClearSelection();
    }

    public void SelectAsset(string assetId)
    {
        if (string.IsNullOrEmpty(assetId))
        {
            ClearSelection();
            return;
        }

        SelectedAssetId = assetId;
        RefreshSelectionVisuals();
        OnSelectionChanged?.Invoke(SelectedAssetId);
    }

    public void ClearSelection()
    {
        if (SelectedAssetId == null) return;

        SelectedAssetId = null;
        RefreshSelectionVisuals();
        OnSelectionChanged?.Invoke(null);
    }

    private void RefreshSelectionVisuals()
    {
        foreach (var asset in buildingAssets)
        {
            if (asset != null)
            {
                Debug.Log("RefreshSelectionVisuals id " + SelectedAssetId);
                asset.SetSelected(asset.AssetId == SelectedAssetId);
            }
        }
    }
}
