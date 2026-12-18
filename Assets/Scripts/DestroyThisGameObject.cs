using System.Collections;
using UnityEngine;

/*
 *  DestroyThisGameObject.cs (AfroPenguin, 2026-12-17 #AFRO-TOOLS1, Docs/Revision-AfroPenguin-2026-12-17.md)
 *
 *  Removes a one-shot effect object when it is done. Tools > Create Animated Effect Object (a shared tool, the same
 *  file in every repo that has it) adds it to every effect it creates. Each game has its own version of this
 *  component; this game only needs the two basic ones (plain checkboxes).
 *    - destroyByTime off (default): destroyed when the clip the Animator is playing ends, plus 'delay'.
 *    - destroyByTime on: destroyed after 'delay' seconds.
 */
public class DestroyThisGameObject : MonoBehaviour
{
    [Tooltip("Seconds before destroying. Added to the clip length when 'Destroy By Time' is off.")]
    public float delay = 0f;

    [Tooltip("On: destroyed after 'Delay' seconds. Off: destroyed when the current animation clip ends (+ Delay).")]
    public bool destroyByTime = false;

    [Tooltip("Destroys the parent instead of this object.")]
    public bool destroyTheParent = false;

    private void Start()
    {
        if (destroyByTime)
        {
            DestroyAfter(delay);
            return;
        }
        Animator anim = GetComponent<Animator>();
        if (anim != null)
            StartCoroutine(DestroyAfterCurrentClip(anim));
    }

    // The Animator often reports length 0 in Start (its default state has not been sampled yet), so this waits up to
    // 3 frames for a real length. No length at all = the object is left alone.
    private IEnumerator DestroyAfterCurrentClip(Animator anim)
    {
        float len = 0f;
        for (int i = 0; i < 4 && len <= 0.001f; i++)
        {
            if (i > 0)
                yield return null;
            if (anim == null)
                yield break;
            len = anim.GetCurrentAnimatorStateInfo(0).length;
            if (len > 0.001f)
                break;
            AnimatorClipInfo[] clips = anim.GetCurrentAnimatorClipInfo(0);
            if (clips != null && clips.Length > 0 && clips[0].clip != null)
                len = clips[0].clip.length;
        }
        if (len > 0.001f)
            DestroyAfter(len + delay);
    }

    private void DestroyAfter(float seconds)
    {
        GameObject target = destroyTheParent && transform.parent != null ? transform.parent.gameObject : gameObject;
        Destroy(target, Mathf.Max(0f, seconds));
    }
}
