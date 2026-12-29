using UnityEngine;

public static class SiegeShot
{
    public static LineRenderer Draw(Material material, Vector3 a, Vector3 b, Color color, float width)
    {
        var line = new GameObject("Impact").AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.startColor = line.endColor = color;
        line.startWidth = line.endWidth = width;
        line.SetPosition(0, a);
        line.SetPosition(1, b + Vector3.up * .35f);
        Object.Destroy(line.gameObject, .15f);
        return line;
    }

    public static void Ring(Material material, Vector3 point, float radius)
    {
        var ring = Draw(material, point, point, new Color(1,.35f,0), .2f);
        ring.positionCount = 32;
        ring.loop = true;
        for (int i = 0; i < 32; i++)
            ring.SetPosition(i, point + Vector3.up*.2f + Quaternion.Euler(0,i*360f/32,0)*Vector3.forward*radius);
    }
}
