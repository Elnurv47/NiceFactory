using System;
using UnityEngine;

public class Node : MonoBehaviour
{
    private static Sprite accessMarkerSprite;

    private IGrid grid;

    private GridIndex gridIndex;
    public GridIndex GridIndex { get => gridIndex; }

    private GameObject occupyingObject;
    private RoadDestination accessDestination;
    private GameObject accessMarker;
    private bool roadPlaced;
    private int roadMask;
    private GameObject roadVisual;
    private SpriteRenderer roadRenderer;
    private GameObject roadPreview;
    private SpriteRenderer roadPreviewRenderer;

    public void Initialize(IGrid grid, GridIndex gridIndex)
    {
        this.grid = grid;
        this.gridIndex = gridIndex;
    }

    public bool IsAvailable { get => occupyingObject == null && accessDestination == null; }
    public bool CanBeAccessPoint { get => accessDestination == null && (occupyingObject == null || roadPlaced); }

    public override string ToString()
    {
        return "X: " + gridIndex.X + ", " + "Z: " + gridIndex.Z;
    }

    public void SetObject(GameObject obj)
    {
        occupyingObject = obj;
    }

    public GameObject GetObject()
    {
        return occupyingObject;
    }

    public RoadDestination AccessDestination { get => accessDestination; }

    public void SetAccessDestination(RoadDestination destination, float cellSize = 1f)
    {
        accessDestination = destination;

        if (destination == null)
        {
            if (accessMarker != null)
                Destroy(accessMarker);
            accessMarker = null;
            return;
        }

        if (accessMarker == null)
        {
            accessMarker = new GameObject("AccessPointMarker");
            accessMarker.transform.SetParent(transform, false);
            SpriteRenderer markerRenderer = accessMarker.AddComponent<SpriteRenderer>();
            markerRenderer.sprite = GetAccessMarkerSprite();
            markerRenderer.color = new Color(1f, 1f, 1f, 0.55f);
            markerRenderer.sortingOrder = 10;
        }

        accessMarker.transform.localPosition = Vector3.zero;
        accessMarker.transform.localScale = new Vector3(cellSize, cellSize, 1f);
    }

    private static Sprite GetAccessMarkerSprite()
    {
        if (accessMarkerSprite != null)
            return accessMarkerSprite;

        Texture2D texture = Texture2D.whiteTexture;
        accessMarkerSprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f),
            texture.width);
        return accessMarkerSprite;
    }

    public bool IsRoad { get => roadPlaced; }
    public int RoadMask { get => roadMask; }
    public GameObject RoadVisual { get => roadVisual; }
    public SpriteRenderer RoadRenderer { get => roadRenderer; }
    public GameObject RoadPreview { get => roadPreview; }
    public SpriteRenderer RoadPreviewRenderer { get => roadPreviewRenderer; }

    public void SetRoadState(bool isRoad, int mask)
    {
        roadPlaced = isRoad;
        roadMask = mask & 15;
    }

    public void SetRoadVisual(GameObject visual)
    {
        roadVisual = visual;
        roadRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
    }

    public void SetRoadPreview(GameObject preview)
    {
        roadPreview = preview;
        roadPreviewRenderer = preview != null ? preview.GetComponent<SpriteRenderer>() : null;
    }
}