
using UnityEngine;
using System.Collections;

public class MemoryCard : MonoBehaviour
{
    [Header("ÉJÅ[Éhê›íË")]
    [SerializeField] private float flipDuration = 0.3f;

    private bool isFlipped = false;
    private bool isFlipping = false;

    public void Flip()
    {
        if (isFlipping)
            return;

        StartCoroutine(FlipAnimation());
    }

    private IEnumerator FlipAnimation()
    {
        isFlipping = true;

        float elapsed = 0f;
        Quaternion startRotation = transform.rotation;
        Quaternion endRotation =
            startRotation * Quaternion.Euler(0f, 0f, 180f);

        while (elapsed < flipDuration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / flipDuration;
            t = Mathf.SmoothStep(0f, 1f, t);

            transform.rotation =
                Quaternion.Slerp(startRotation, endRotation, t);

            yield return null;
        }

        transform.rotation = endRotation;

        isFlipped = !isFlipped;
        isFlipping = false;
    }
}
