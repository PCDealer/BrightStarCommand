using UnityEngine;

public class BombPartCarry : MonoBehaviour
{
    public bool HasPart { get; private set; }
    public string PartId { get; private set; } = "";

    public bool TryPickUp(string id)
    {
        if (HasPart) return false;

        HasPart = true;
        PartId = string.IsNullOrWhiteSpace(id) ? "bomb_part" : id.Trim();
        return true;
    }

    public bool Matches(string requiredId)
    {
        if (!HasPart) return false;
        if (string.IsNullOrWhiteSpace(requiredId)) return true;

        return string.Equals(PartId, requiredId.Trim(), System.StringComparison.OrdinalIgnoreCase);
    }

    public void Consume()
    {
        HasPart = false;
        PartId = "";
    }
}