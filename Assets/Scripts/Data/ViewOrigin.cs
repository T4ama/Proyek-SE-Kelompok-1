using UnityEngine;

// Adaptor perangkat visual. Pemanggil hanya menerima transformasi ruang.
public static class ViewOrigin
{
    public static Transform Resolve(Transform root, bool create = false)
    {
        var view = root.GetComponentInChildren<Camera>();
        if (view != null) return view.transform;
        if (!create) return null;
        var node = new GameObject();
        node.transform.SetParent(root, false);
        node.AddComponent<Camera>();
        node.AddComponent<AudioListener>();
        node.tag = "MainCamera";
        return node.transform;
    }
}
