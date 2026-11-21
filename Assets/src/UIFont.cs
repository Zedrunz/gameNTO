using UnityEngine;

public static class UIFont
{
    private static Font cached;

    public static Font Default
    {
        get
        {
            if (cached) return cached;
            cached = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!cached) cached = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return cached;
        }
    }
}
