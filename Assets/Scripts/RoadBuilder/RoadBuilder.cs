using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class RoadBuilder : MonoBehaviour
{
    [SerializeField] private GridXY grid;
    [SerializeField] private Camera mainCamera;
    [SerializeField] private GameObject roadPrefab;
    [SerializeField] private GameObject previewPrefab;
    [SerializeField] private int mouseButton = 0;
    [SerializeField] private int eraseMouseButton = 1;
    [SerializeField] private Sprite[] roadSprites = new Sprite[16];
    [SerializeField] private RoadRouteNetwork routeNetwork;

    private Node startNode;
    private bool erasingStroke;
    private bool inputSuspended;
    private bool resumeInputAfterMouseRelease;
    private Sprite defaultRoadSprite;
    private readonly List<Node> previewNodes = new List<Node>();
    private readonly HashSet<Node> previewNodeSet = new HashSet<Node>();

    private const int Up = 1;
    private const int Right = 2;
    private const int Down = 4;
    private const int Left = 8;

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (routeNetwork == null)
            routeNetwork = GetComponent<RoadRouteNetwork>();
        if (routeNetwork == null)
            routeNetwork = gameObject.AddComponent<RoadRouteNetwork>();
        routeNetwork.Initialize(grid);

        SpriteRenderer prefabRenderer = roadPrefab.GetComponent<SpriteRenderer>();
        defaultRoadSprite = prefabRenderer != null ? prefabRenderer.sprite : null;

        for (int x = 0; x < grid.Width; x++)
        {
            for (int y = 0; y < grid.Height; y++)
            {
                Node node = grid.GetNode(x, y);
                GameObject visual = Instantiate(roadPrefab, grid.GetNodeCenter(node), Quaternion.identity, node.transform);
                visual.SetActive(false);
                node.SetRoadVisual(visual);

                GameObject preview = Instantiate(previewPrefab != null ? previewPrefab : roadPrefab, grid.GetNodeCenter(node), Quaternion.identity, node.transform);
                preview.transform.localScale = visual.transform.localScale;
                preview.SetActive(false);
                node.SetRoadPreview(preview);
            }
        }
    }

    private void Update()
    {
        if (inputSuspended)
        {
            if (resumeInputAfterMouseRelease && !Input.GetMouseButton(mouseButton) && !Input.GetMouseButton(eraseMouseButton))
            {
                inputSuspended = false;
                resumeInputAfterMouseRelease = false;
            }

            return;
        }
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;
        Node currentHoverNode = grid.GetNode(mouseWorldPos);

        bool paintPressed = Input.GetMouseButtonDown(mouseButton);
        bool erasePressed = Input.GetMouseButtonDown(eraseMouseButton);

        if (paintPressed || erasePressed)
        {
            startNode = null;
            ClearPreview();
            if (currentHoverNode != null && (erasePressed || currentHoverNode.IsRoad || currentHoverNode.AccessDestination != null))
            {
                startNode = currentHoverNode;
                erasingStroke = erasePressed;
            }
        }

        bool strokeHeld = erasingStroke ? Input.GetMouseButton(eraseMouseButton) : Input.GetMouseButton(mouseButton);
        if (strokeHeld && startNode != null)
        {
            if (currentHoverNode != null)
            {
                List<Node> roadPath = CalculateOrthogonalPath(startNode, currentHoverNode);
                UpdatePreview(roadPath);
            }
        }

        bool strokeReleased = erasingStroke ? Input.GetMouseButtonUp(eraseMouseButton) : Input.GetMouseButtonUp(mouseButton);
        if (strokeReleased && startNode != null)
        {
            if (currentHoverNode != null)
            {
                List<Node> roadPath = CalculateOrthogonalPath(startNode, currentHoverNode);
                if (erasingStroke)
                {
                    EraseRoad(roadPath);
                }
                else if (CanBuildRoadPath(roadPath))
                {
                    BuildRoad(roadPath);
                }
            }

            ClearPreview();
            startNode = null;
        }
    }

    public void SetInputSuspended(bool suspended)
    {
        if (suspended)
        {
            inputSuspended = true;
            resumeInputAfterMouseRelease = false;
            startNode = null;
            ClearPreview();
            return;
        }

        resumeInputAfterMouseRelease = true;
    }

    private List<Node> CalculateOrthogonalPath(Node start, Node end)
    {
        List<Node> path = new List<Node>();

        int startX = start.GridIndex.X;
        int startY = start.GridIndex.Y;
        int endX = end.GridIndex.X;
        int endY = end.GridIndex.Y;

        int stepY = startY <= endY ? 1 : -1;
        for (int y = startY; y != endY + stepY; y += stepY)
        {
            Vector3 worldPos = grid.GetNodeCenter(new GridIndex(startX, y, 0));
            Node node = grid.GetNode(worldPos);
            if (node != null && !path.Contains(node))
            {
                path.Add(node);
            }
        }

        int stepX = startX <= endX ? 1 : -1;
        for (int x = startX; x != endX + stepX; x += stepX)
        {
            Vector3 worldPos = grid.GetNodeCenter(new GridIndex(x, endY, 0));
            Node node = grid.GetNode(worldPos);
            if (node != null && !path.Contains(node))
            {
                path.Add(node);
            }
        }

        return path;
    }

    private void UpdatePreview(List<Node> path)
    {
        ClearPreview();
        previewNodeSet.Clear();
        foreach (Node node in path)
            previewNodeSet.Add(node);

        foreach (Node node in path)
        {
            if (node == null || (erasingStroke && !node.IsRoad)) continue;

            int mask = erasingStroke ? node.RoadMask : GetPreviewMask(node, path);
            GameObject preview = node.RoadPreview;
            if (preview == null) continue;

            preview.transform.rotation = Quaternion.Euler(0f, 0f, GetPreviewRotation(mask));
            preview.SetActive(true);
            if (node.RoadPreviewRenderer != null)
            {
                node.RoadPreviewRenderer.sprite = GetRoadSprite(mask);
                node.RoadPreviewRenderer.color = erasingStroke
                    ? new Color(1f, 0.25f, 0.2f, 0.7f)
                    : new Color(0.35f, 1f, 0.55f, 0.7f);
                if (node.RoadRenderer != null)
                    node.RoadPreviewRenderer.sortingOrder = node.RoadRenderer.sortingOrder + 1;
            }

            previewNodes.Add(node);
        }
    }

    private void ClearPreview()
    {
        foreach (Node node in previewNodes)
        {
            if (node != null && node.RoadPreview != null)
                node.RoadPreview.SetActive(false);
        }

        previewNodes.Clear();
        previewNodeSet.Clear();
    }

    private int GetPreviewMask(Node node, List<Node> path)
    {
        int x = node.GridIndex.X;
        int y = node.GridIndex.Y;
        int mask = 0;
        if (IsRoadInPreview(x, y + 1, path)) mask |= Up;
        if (IsRoadInPreview(x + 1, y, path)) mask |= Right;
        if (IsRoadInPreview(x, y - 1, path)) mask |= Down;
        if (IsRoadInPreview(x - 1, y, path)) mask |= Left;
        return mask;
    }

    private bool IsRoadInPreview(int x, int y, List<Node> path)
    {
        Node node = grid.GetNode(x, y);
        return node != null && (node.IsRoad || previewNodeSet.Contains(node));
    }

    private float GetPreviewRotation(int mask)
    {
        bool hasMaskSprite = roadSprites != null && mask >= 0 && mask < roadSprites.Length && roadSprites[mask] != null;
        return hasMaskSprite ? 0f : GetRoadRotation(mask);
    }

    private void BuildRoad(List<Node> path)
    {
        foreach (Node node in path)
        {
            SetRoad(node, true);
        }
    }

    private bool CanBuildRoadPath(List<Node> path)
    {
        foreach (Node node in path)
        {
            if (node == null)
                return false;

            if (!node.IsRoad && !node.IsAvailable && node.AccessDestination == null)
                return false;
        }

        return path.Count > 0;
    }

    private void EraseRoad(List<Node> path)
    {
        foreach (Node node in path)
        {
            SetRoad(node, false);
        }
    }

    private void SetRoad(Node node, bool isRoad)
    {
        if (node == null || node.IsRoad == isRoad) return;
        if (isRoad && !node.IsAvailable && node.AccessDestination == null) return;

        node.SetRoadState(isRoad, node.RoadMask);
        node.SetObject(isRoad ? node.RoadVisual : null);
        RefreshNodeAndNeighbors(node);
    }

    private void RefreshNodeAndNeighbors(Node node)
    {
        int x = node.GridIndex.X;
        int y = node.GridIndex.Y;
        RefreshNodeVisual(node);
        RefreshNodeVisual(grid.GetNode(x, y + 1));
        RefreshNodeVisual(grid.GetNode(x + 1, y));
        RefreshNodeVisual(grid.GetNode(x, y - 1));
        RefreshNodeVisual(grid.GetNode(x - 1, y));
    }

    private void RefreshNodeVisual(Node node)
    {
        if (node == null) return;

        int mask = 0;
        int x = node.GridIndex.X;
        int y = node.GridIndex.Y;
        if (isRoad(x, y + 1)) mask |= Up;
        if (isRoad(x + 1, y)) mask |= Right;
        if (isRoad(x, y - 1)) mask |= Down;
        if (isRoad(x - 1, y)) mask |= Left;
        node.SetRoadState(node.IsRoad, mask);

        GameObject visual = node.RoadVisual;
        if (visual == null) return;

        visual.SetActive(node.IsRoad);
        if (!node.IsRoad) return;

        bool hasMaskSprite = roadSprites != null && mask >= 0 && mask < roadSprites.Length && roadSprites[mask] != null;
        float rotation = hasMaskSprite ? 0f : GetRoadRotation(mask);
        visual.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
        if (node.RoadRenderer != null)
            node.RoadRenderer.sprite = GetRoadSprite(mask);
    }

    private float GetRoadRotation(int mask)
    {
        switch (mask)
        {
            case Right: return -90f;
            case Down: return 180f;
            case Left: return 90f;
            case Right | Down: return -90f;
            case Down | Left: return 180f;
            case Up | Left: return 90f;
            case Up | Right | Down: return -90f;
            case Right | Down | Left: return 180f;
            case Up | Down | Left: return 90f;
            case Right | Left: return 90f;
            default: return 0f;
        }
    }

    private Sprite GetRoadSprite(int mask)
    {
        if (roadSprites != null && mask >= 0 && mask < roadSprites.Length && roadSprites[mask] != null)
            return roadSprites[mask];

        return defaultRoadSprite;
    }

    private int CountConnections(int mask)
    {
        int count = 0;
        for (int bit = 0; bit < 4; bit++)
        {
            if ((mask & (1 << bit)) != 0)
                count++;
        }
        return count;
    }

    public bool isRoad(int x, int y)
    {
        Node node = grid.GetNode(x, y);
        return node != null && node.IsRoad;
    }

    public List<GridIndex> getNeighbors(int x, int y)
    {
        List<GridIndex> neighbors = new List<GridIndex>();
        Node node = grid.GetNode(x, y);
        if (node == null || !node.IsRoad) return neighbors;

        int mask = node.RoadMask;
        if ((mask & Up) != 0) neighbors.Add(new GridIndex(x, y + 1, 0));
        if ((mask & Right) != 0) neighbors.Add(new GridIndex(x + 1, y, 0));
        if ((mask & Down) != 0) neighbors.Add(new GridIndex(x, y - 1, 0));
        if ((mask & Left) != 0) neighbors.Add(new GridIndex(x - 1, y, 0));
        return neighbors;
    }
}