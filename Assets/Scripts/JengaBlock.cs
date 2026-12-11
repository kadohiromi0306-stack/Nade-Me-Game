
using UnityEngine;

public class JengaBlock : MonoBehaviour
{
    private Renderer blockRenderer;
    private Color originalColor;

    [SerializeField]
    private Color selectedColor =
        new Color(1f, 0.8f, 0.3f);

    private void Awake()
    {
        blockRenderer = GetComponent<Renderer>();
        originalColor = blockRenderer.material.color;
    }

    public void Select()
    {
        blockRenderer.material.color = selectedColor;
    }

    public void Deselect()
    {
        blockRenderer.material.color = originalColor;
    }
}
