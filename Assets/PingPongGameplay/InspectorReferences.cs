using UnityEngine;

internal static class InspectorReferences
{
    internal static bool Require(MonoBehaviour owner, Object reference, string field)
    {
        if (reference)
            return true;

        Debug.LogError($"{owner.name} ({owner.GetType().Name}): assign Inspector field '{field}'.", owner);
        return false;
    }
}
