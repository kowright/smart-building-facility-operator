using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// handles user input, drag-safe pointer raycasting, SelectedAssetId, and selection highlight indicators
public class BuildingSelectionController : MonoBehaviour
{
    public Action<string> OnSelectionChanged;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public List<SelectableBuildingAsset> buildingAssets;
    [HideInInspector] public string SelectedAssetId;


    [Header("Raycast & Drag Guard")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private LayerMask selectableLayerMask = ~0;
    [SerializeField] private float maxClickDragPixels = 6f;
    [SerializeField] private bool clearSelectionOnEscape = true;

    private Vector2 _pointerDownPos;
    private bool _trackingClick;
    private bool _pointerStartedOverUI;

    [SerializeField] private float moveSmoothTime = 0.25f;
    [SerializeField] private float minDistance = 2.0f;
    [SerializeField] private float maxDistance = 25.0f;


    private Vector3 _moveVelocity;
    private bool _isFocusing;
    private Vector3 _desiredPosition;
    private Quaternion _desiredRotation;
    private Vector3 _initialPosition;
    private Quaternion _initialRotation;
    [SerializeField] private float rotateSpeed = 8.0f;

    [SerializeField] private Transform overviewAnchor;

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            _initialPosition = targetCamera.transform.position;
            _initialRotation = targetCamera.transform.rotation;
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
            Debug.Log("Update ClearSelection and ReturnToOverview");
            ClearSelection();
          
            ReturnToOverview();
            
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {

            return;
        }

        Vector2 currentPointerPos = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame)
        {

            _pointerDownPos = currentPointerPos;
            _pointerStartedOverUI = IsPointerOverUI();
            _trackingClick = !_pointerStartedOverUI;
        }
        else if (mouse.leftButton.wasReleasedThisFrame)
        {
    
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
       
        if (targetCamera == null)
        {
        
            return;
        }

        Ray ray = targetCamera.ScreenPointToRay(screenPosition);
        if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, selectableLayerMask))
        {
            
            SelectableBuildingAsset asset = hit.collider.GetComponentInParent<SelectableBuildingAsset>();
            if (asset != null)
            {
               
                SelectAsset(asset);
                return;
            }
          
        }
    
        // Clicked empty space or a non-selectable mesh
        ClearSelection();
    }

    public void SelectAsset(SelectableBuildingAsset asset)
    {
        if (string.IsNullOrEmpty(asset.AssetId))
        {
            ClearSelection();
            return;
        }

        SelectedAssetId = asset.AssetId;
        RefreshSelectionVisuals();
        FocusOnAsset(asset);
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

    public void FocusOnAsset(SelectableBuildingAsset asset)
    {
        if (asset == null || targetCamera == null) return;

        Vector3 focusCenter = asset.GetFocusWorldPosition();
        float distance = Mathf.Clamp(asset.GetRecommendedFocusDistance(), minDistance, maxDistance);

        // Keep the camera's current viewing direction and pull back from the target center
        // CHECK AGAIN ----------------------------------------------
        Vector3 viewDirection = targetCamera.transform.forward.normalized;
        if (viewDirection.sqrMagnitude < 0.001f)
        {
            viewDirection = (focusCenter - targetCamera.transform.position).normalized;
        }

        _desiredPosition = focusCenter - viewDirection * distance;
        _desiredRotation = targetCamera.transform.rotation;
        _isFocusing = true;
 
    }

    public void ReturnToOverview()
    {
        if (targetCamera == null) return;

        if (overviewAnchor != null)
        {
            Debug.Log("ReturnToOverview set desiredPosition");
            _desiredPosition = overviewAnchor.position;
            _desiredRotation = overviewAnchor.rotation;
        }
        else
        {
            _desiredPosition = _initialPosition;
            _desiredRotation = _initialRotation;
        }

        _isFocusing = true;
    }

    public void CancelFocus()
    {
        _isFocusing = false;
        _moveVelocity = Vector3.zero;
    }

    private void LateUpdate()
    {
        if (!_isFocusing || targetCamera == null) return;

        // Moves the camera toward _desiredPosition over roughly moveSmoothTime seconds, using _moveVelocity to ease in and slow down smoothly without overshooting
        targetCamera.transform.position = Vector3.SmoothDamp(
            targetCamera.transform.position,
            _desiredPosition,
            ref _moveVelocity,
            moveSmoothTime
        );

        // Spherical-interpolates the camera's rotation toward _desiredRotation. Using 1f - Mathf.Exp(-rotateSpeed * Time.deltaTime) keeps the turning feel consistent across different frame rates instead of turning faster on high-FPS monitors
        targetCamera.transform.rotation = Quaternion.Slerp(
            targetCamera.transform.rotation,
            _desiredRotation,
            1f - Mathf.Exp(-rotateSpeed * Time.deltaTime) // formula that gives a smooth turn speed that feels the same at any frame rate and never accidentally overshoots if a frame lags
        );

        bool positionSettled = Vector3.Distance(targetCamera.transform.position, _desiredPosition) < 0.02f;
        bool rotationSettled = Quaternion.Angle(targetCamera.transform.rotation, _desiredRotation) < 0.25f;

        // once close enough to the desiredPosition, just snap to it 
        if (positionSettled && rotationSettled)
        {
            targetCamera.transform.position = _desiredPosition;
            targetCamera.transform.rotation = _desiredRotation;
            _isFocusing = false;
            _moveVelocity = Vector3.zero;
        }
    }
}
