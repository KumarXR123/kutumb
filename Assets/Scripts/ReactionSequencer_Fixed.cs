using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

[RequireComponent(typeof(ExpressionControl))]
public class ReactionSequencer_Fixed : MonoBehaviour
{
    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;
    [Header("Refs")]
    [SerializeField] private ExpressionControl expressionControl; // keep your calls for logging
    [Tooltip("Assign the same Animator used by ExpressionControl here (or leave null and use ExpressionControl's Animator if you expose it).")]
    [SerializeField] private Animator animator;

    [Header("Animator state names (exact)")]
    [Tooltip("Exact state name in the base layer for the Joy expression (e.g. 'Joy' or 'Base Layer.Joy').")]
    [SerializeField] private string joyStateName = "Joy";
    [Tooltip("Exact state name in the base layer for the Sus expression.")]
    [SerializeField] private string susStateName = "Sus";

    [Header("Sequence settings")]
    [Tooltip("If true, one extra press while playing will be queued after current cycle")]
    public bool allowOneQueuedPress = false;

    [Tooltip("Fallback max wait time for a state to finish (s). If state detection fails, will proceed.")]
    public float stateFinishTimeout = 2.5f;

    [SerializeField] private Button playButton; // optional

    private bool isPlaying = false;
    private bool queued = false;

    private void Reset()
    {
        expressionControl = GetComponent<ExpressionControl>();
    }

    private void Awake()
    {
        if (expressionControl == null)
            expressionControl = GetComponent<ExpressionControl>();
    }

    private void Start()
    {
        if (playButton != null)
            playButton.onClick.AddListener(OnPlayButtonPressed);

        // If animator null, warn (you must assign it in inspector OR expose via ExpressionControl)
        if (animator == null)
            Debug.LogWarning("ReactionSequencer: animator not assigned. Assign the animator used by ExpressionControl in the Inspector.");
    }

    private void OnDestroy()
    {
        if (playButton != null)
            playButton.onClick.RemoveListener(OnPlayButtonPressed);
    }

    public void OnPlayButtonPressed()
    {
        if (!audioSource.isPlaying)
        {
            audioSource.Play();
        }

        if (!isPlaying)
        {
            StartCoroutine(PlayFullCycle());
        }
        else if (allowOneQueuedPress && !queued)
        {
            queued = true;
        }
        // else ignore clicks while playing
    }

    public void StartSequence() => OnPlayButtonPressed();

    private IEnumerator PlayFullCycle()
    {
        isPlaying = true;
        queued = false;

        // 1: Joy
        yield return TriggerAndWait("Joy", joyStateName);

        // 2: Sus
        yield return TriggerAndWait("Sus", susStateName);

        // 3: Joy
        yield return TriggerAndWait("Joy", joyStateName);

        // 4: Sus
        yield return TriggerAndWait("Sus", susStateName);

        isPlaying = false;

        if (queued)
        {
            queued = false;
            StartCoroutine(PlayFullCycle());
        }
    }

    /// <summary>
    /// Trigger expression via ExpressionControl for logging, then force play the state (if animator available)
    /// and wait until that state finishes (based on normalizedTime or timeout).
    /// </summary>
    private IEnumerator TriggerAndWait(string triggerMethodName, string stateName)
    {
        // 1) Call ExpressionControl method for the trigger (use reflection to keep using your existing methods).
        //    This preserves your Debug.Log calls.
        TryCallExpressionMethod(triggerMethodName);

        // 2) If animator is available, try to play the exact animator state for determinism.
        if (animator != null && !string.IsNullOrEmpty(stateName))
        {
            // Play the state immediately on layer 0 (no crossfade) to reduce transition ambiguity
            animator.Play(stateName, 0, 0f);

            // Wait until animator is in that state and then until it finishes (normalizedTime >= 1).
            float start = Time.time;
            bool entered = false;

            // Wait for it to be recognized as entered (with a timeout)
            while (Time.time - start < stateFinishTimeout)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(stateName))
                {
                    entered = true;
                    break;
                }
                yield return null;
            }

            if (!entered)
            {
                // Could not detect exact state name — fallback to a short delay
                Debug.LogWarning($"ReactionSequencer: animator state '{stateName}' not detected. Falling back to timeout wait.");
                yield return new WaitForSeconds(0.6f);
                yield break;
            }

            // Now wait until the state is finished (normalized time >= 1) or timeout
            float t0 = Time.time;
            while (Time.time - t0 < stateFinishTimeout)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);

                // normalizedTime can be >1 if looped, so check >= 1.0f.
                if (info.IsName(stateName) && info.normalizedTime >= 1f && !animator.IsInTransition(0))
                {
                    break;
                }
                yield return null;
            }

            yield return null; // small yield to allow next trigger
        }
        else
        {
            // No animator: fallback short wait so UI doesn't trigger too fast
            yield return new WaitForSeconds(0.7f);
        }
    }

    private void TryCallExpressionMethod(string methodShortName)
    {
        // Map short names to your existing method names:
        // "Joy" -> SetExpression_Joy()
        // "Sus" -> SetExpression_Sus()
        // you can extend mapping if needed
        if (expressionControl == null) return;

        switch (methodShortName)
        {
            case "Joy":
                expressionControl.SetExpression_Joy();
                break;
            case "Sus":
                expressionControl.SetExpression_Sus();
                break;
            case "Default":
                expressionControl.SetExpression_Default();
                break;
            /*case "Surprised":
                expressionControl.SetExpression_Surprised();
                break;*/
            default:
                Debug.LogWarning("Unknown expression method: " + methodShortName);
                break;
        }
    }
}
