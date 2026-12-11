
using UnityEngine;
using UnityEngine.EventSystems;

public class WindowDrag : MonoBehaviour,
    IDragHandler,
    IPointerDownHandler
{
    [Header("ウィンドウ")]
    [SerializeField] private RectTransform window;

    [Header("保存設定")]
    [SerializeField] private string saveId = "MainWindow";

    private void Start()
    {
        if (GameStateData.HasSavedData)
        {
            RestoreState();
        }
        else
        {
            SaveState();
        }
    }

    // Scene移動前に保存
    public void SaveState()
    {
        if (window == null) return;

        GameStateData.SaveDrag(
            saveId,
            window.position,
            window.GetSiblingIndex()
        );
    }

    // Scene復帰時に復元
    public void RestoreState()
    {
        if (window == null) return;

        if (GameStateData.TryLoadDrag(
            saveId, out GameStateData.DragData data))
        {
            window.position = data.position;
            window.SetSiblingIndex(data.siblingIndex);

            ClampWindowPosition();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        window.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        window.position += (Vector3)eventData.delta;
        ClampWindowPosition();
    }

    private void ClampWindowPosition()
    {
        Vector3[] corners = new Vector3[4];
        window.GetWorldCorners(corners);

        float minX = corners[0].x;
        float maxX = corners[2].x;
        float minY = corners[0].y;
        float maxY = corners[2].y;

        float offsetX = 0f;
        float offsetY = 0f;

        if (minX < 0) offsetX = -minX;
        if (maxX > Screen.width)
            offsetX = Screen.width - maxX;

        if (minY < 0) offsetY = -minY;
        if (maxY > Screen.height)
            offsetY = Screen.height - maxY;

        window.position += new Vector3(offsetX, offsetY, 0);
    }
}
