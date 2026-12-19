using UnityEngine;

public class DestinationInventory : MonoBehaviour
{
    private RoadDestinationType destinationType;
    private int resourceAmount;
    public int ResourceAmount { get => resourceAmount; }

    public void Initialize(RoadDestinationType type, int startingAmount)
    {
        destinationType = type;
        resourceAmount = type == RoadDestinationType.Resource ? Mathf.Max(0, startingAmount) : 0;
    }

    public bool TryTakeResource(int amount)
    {
        if (destinationType != RoadDestinationType.Resource || amount <= 0 || resourceAmount < amount)
            return false;

        resourceAmount -= amount;
        return true;
    }

    public bool ReceiveResource(int amount)
    {
        if (destinationType != RoadDestinationType.Town || amount <= 0)
            return false;

        resourceAmount += amount;
        return true;
    }
}
