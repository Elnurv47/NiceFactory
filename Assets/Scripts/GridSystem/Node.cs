using System;
using UnityEngine;

public class Node : MonoBehaviour
{
    private IGrid grid;

    private GridIndex gridIndex;
    public GridIndex GridIndex { get => gridIndex; }

    private GameObject occupyingObject;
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

    public bool IsAvailable { get => occupyingObject == null; }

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