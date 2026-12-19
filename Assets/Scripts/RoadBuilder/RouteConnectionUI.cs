using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RouteConnectionUI : MonoBehaviour
{
    [SerializeField] private Button connectButton;
    [SerializeField] private TMP_Text buttonLabel;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GridXY grid;
    [SerializeField] private RoadBuilder roadBuilder;
    [SerializeField] private RoadRouteNetwork routeNetwork;

    private bool isSelecting;
    private RoadDestination selectedResource;
    private string defaultButtonLabel;

    private void Awake()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (routeNetwork == null)
            routeNetwork = FindFirstObjectByType<RoadRouteNetwork>();

        if (buttonLabel != null)
            defaultButtonLabel = buttonLabel.text;
    }

    private void OnEnable()
    {
        if (connectButton != null)
            connectButton.onClick.AddListener(ToggleSelectionMode);
    }

    private void OnDisable()
    {
        if (connectButton != null)
            connectButton.onClick.RemoveListener(ToggleSelectionMode);

        if (roadBuilder != null)
            roadBuilder.SetInputSuspended(false);
    }

    private void Update()
    {
        if (!isSelecting || !Input.GetMouseButtonDown(0))
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        RoadDestination clickedDestination = GetDestinationUnderPointer();
        if (clickedDestination == null)
        {
            SetButtonLabel(selectedResource == null ? "Pick resource" : "Pick town");
            return;
        }

        if (selectedResource == null)
        {
            if (clickedDestination.DestinationType != RoadDestinationType.Resource)
            {
                SetButtonLabel("Pick resource");
                return;
            }

            selectedResource = clickedDestination;
            SetButtonLabel("Pick town");
            return;
        }

        if (clickedDestination.DestinationType != RoadDestinationType.Town || clickedDestination == selectedResource)
        {
            SetButtonLabel("Pick town");
            return;
        }

        if (routeNetwork.TryCreateDelivery(selectedResource, clickedDestination, out RoadRoute route))
        {
            SetButtonLabel("Connected");
            Debug.Log($"Delivery route ready: {selectedResource.name} -> {clickedDestination.name}.", this);
            FinishSelection();
        }
        else
        {
            selectedResource = null;
            SetButtonLabel("No road path");
        }
    }

    private void ToggleSelectionMode()
    {
        if (isSelecting)
        {
            FinishSelection();
            SetButtonLabel(defaultButtonLabel);
            return;
        }

        if (mainCamera == null || grid == null || routeNetwork == null)
        {
            SetButtonLabel("Route unavailable");
            return;
        }

        selectedResource = null;
        isSelecting = true;
        if (roadBuilder != null)
            roadBuilder.SetInputSuspended(true);
        SetButtonLabel("Pick resource");
    }

    private RoadDestination GetDestinationUnderPointer()
    {
        Vector3 mousePosition = Input.mousePosition;
        mousePosition.z = -mainCamera.transform.position.z;
        Vector3 worldPosition = mainCamera.ScreenToWorldPoint(mousePosition);
        worldPosition.z = 0f;

        Node node = grid.GetNode(worldPosition);
        return node != null ? node.AccessDestination : null;
    }

    private void FinishSelection()
    {
        isSelecting = false;
        selectedResource = null;
        if (roadBuilder != null)
            roadBuilder.SetInputSuspended(false);
    }

    private void SetButtonLabel(string value)
    {
        if (buttonLabel != null)
            buttonLabel.text = value;
    }
}
