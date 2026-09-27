using UnityEngine;
using UnityEngine.Rendering;

// Shared by the local player and synchronized opponents. The capsule remains the hitbox.
public static class PlayerAvatar
{
    public static GameObject Attach(Transform player, bool firstPerson)
    {
        var existing = player.Find("AvatarVisual");
        if (existing != null) return existing.gameObject;
        var settings = Resources.Load<PlayerModelSettings>("PlayerModelSettings");
        if (settings == null || settings.model == null)
        {
            Debug.LogWarning("PlayerModelSettings or its model is missing; using the capsule fallback.");
            return null;
        }

        var root = new GameObject("AvatarVisual");
        root.transform.SetParent(player, false);
        var fit = new GameObject("Model fit").transform;
        fit.SetParent(root.transform, false);
        var model = Object.Instantiate(settings.model, fit, false);
        model.name = settings.model.name;

        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (var camera in model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
        foreach (var light in model.GetComponentsInChildren<Light>(true)) light.enabled = false;
        foreach (var listener in model.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
        foreach (var animator in model.GetComponentsInChildren<Animator>(true)) animator.applyRootMotion = false;

        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (!TryBounds(fit, renderers, out var bounds) || bounds.size.y < .001f)
        {
            Object.Destroy(root);
            Debug.LogError("The player model has no usable mesh bounds.");
            return null;
        }
        float height = Mathf.Max(.1f, settings.height);
        float scale = height / bounds.size.y;
        fit.localScale = Vector3.one * scale;
        fit.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z) * scale;
        root.transform.localPosition = Vector3.down * (height * .5f);
        root.transform.localRotation = Quaternion.Euler(0, settings.yawOffset, 0);

        foreach (var renderer in renderers)
        {
            // Keep the original FBX materials. Own head/body must not cover the FPS camera.
            renderer.shadowCastingMode = firstPerson ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = true;
        }
        foreach (var renderer in player.GetComponents<Renderer>()) renderer.enabled = false;
        root.AddComponent<PlayerAvatarMotion>().Initialize(player, model.transform);
        // Held weapon models are temporarily disabled; retain avatar locomotion.
        return root;
    }

    static bool TryBounds(Transform root, Renderer[] renderers, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        foreach (var renderer in renderers)
        {
            // Skinned meshes may express localBounds relative to a root bone, not this renderer's transform.
            // World bounds handle that imported FBX bone transform before fitting the visual to the capsule.
            var local = renderer.bounds;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = local.center + Vector3.Scale(local.extents, new Vector3(
                    (corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                point = root.InverseTransformPoint(point);
                if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                else bounds.Encapsulate(point);
            }
        }
        return found;
    }
}
