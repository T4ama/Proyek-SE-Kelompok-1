
using System.Collections.Generic;
using UnityEngine;

public class SceneDoor : MonoBehaviour
{
    [Tooltip("Nama scene tujuan. Harus terdaftar di Build Profiles.")]
    public string targetScene = "Simulation Room";

    [Tooltip("Jeda antara pintu mulai terbuka dan layar mulai memudar.")]
    public float loadDelay = 0.7f;

    public float fadeOut = 0.6f;
    public float fadeIn = 0.8f;

    [Header("Pintu Animator")]
    [Tooltip("Parameter Bool pada Animator pintu.")]
    public string animatorBoolName = "Open";

    private readonly List<Animator> animators = new List<Animator>();
    private float openedAt = -1f;
    private bool triedThisOpen;
    private bool going;
    private bool warned;

    private void Start()
    {
        FindAnimators();
    }

    private void Update()
    {
        if (going) return;

        if (!IsDoorOpen())
        {
            openedAt = -1f;
            triedThisOpen = false;
            return;
        }

        if (openedAt < 0f)
        {
            openedAt = Time.time;
            return;
        }

        if (!triedThisOpen && Time.time - openedAt >= loadDelay)
        {
            triedThisOpen = true;
            Go();
        }
    }

    public void Go()
    {
        if (going) return;

        going = SceneTransition.Go(
            targetScene,
            fadeOut,
            fadeIn
        );
    }

    private bool IsDoorOpen()
    {
        for (int i = 0; i < animators.Count; i++)
        {
            if (animators[i] != null &&
                animators[i].GetBool(animatorBoolName))
            {
                return true;
            }
        }

        if (animators.Count == 0 && !warned)
        {
            warned = true;

            Debug.LogWarning(
                "[SceneDoor] '" + name +
                "': tidak ada Animator dengan Bool '" +
                animatorBoolName + "'.",
                this
            );
        }

        return false;
    }

    private void FindAnimators()
    {
        animators.Clear();

        Animator[] all =
            GetComponentsInChildren<Animator>(true);

        for (int i = 0; i < all.Length; i++)
        {
            if (HasBool(all[i], animatorBoolName))
            {
                animators.Add(all[i]);
            }
        }
    }

    private static bool HasBool(
        Animator a,
        string paramName)
    {
        if (a.runtimeAnimatorController == null)
            return false;

        foreach (AnimatorControllerParameter p in a.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Bool &&
                p.name == paramName)
            {
                return true;
            }
        }

        return false;
    }
}
