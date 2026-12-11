
using UnityEngine;
using System.Collections.Generic;

public static class GameStateData
{
    public static bool HasSavedData = false;

    // 好感度
    public static float Affection = 0f;
    public static bool MiniGameUnlocked = false;

    // 音量
    public static float BGMVolume = 100f;
    public static float SEVolume = 100f;

    // ウィンドウの保存データ
    public struct DragData
    {
        public Vector3 position;
        public int siblingIndex;
    }

    public struct OpenData
    {
        public Vector3 position;
        public Vector3 scale;
        public bool active;
        public float alpha;
        public bool interactable;
        public bool blocksRaycasts;
    }

    private static Dictionary<string, DragData> dragData =
        new Dictionary<string, DragData>();

    private static Dictionary<string, OpenData> openData =
        new Dictionary<string, OpenData>();

    // WindowDrag用の保存
    public static void SaveDrag(
        string id, Vector3 position, int siblingIndex)
    {
        if (string.IsNullOrEmpty(id)) return;

        dragData[id] = new DragData
        {
            position = position,
            siblingIndex = siblingIndex
        };
    }

    public static bool TryLoadDrag(string id, out DragData data)
    {
        return dragData.TryGetValue(id, out data);
    }

    // WindowOpen用の保存
    public static void SaveOpen(string id, OpenData data)
    {
        if (string.IsNullOrEmpty(id)) return;

        openData[id] = data;
    }

    public static bool TryLoadOpen(string id, out OpenData data)
    {
        return openData.TryGetValue(id, out data);
    }

    // すべて保存
    public static void Save()
    {
        // 好感度
        AffectionSystem[] affectionSystems =
            Object.FindObjectsByType<AffectionSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        foreach (AffectionSystem system in affectionSystems)
        {
            system.SaveState();
        }

        // ドラッグできるウィンドウ
        WindowDrag[] dragWindows =
            Object.FindObjectsByType<WindowDrag>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        foreach (WindowDrag window in dragWindows)
        {
            window.SaveState();
        }

        // 開閉できるウィンドウ
        WindowOpen[] openWindows =
            Object.FindObjectsByType<WindowOpen>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        foreach (WindowOpen window in openWindows)
        {
            window.SaveState();
        }

        HasSavedData = true;
    }

    // 読み込み
    public static void Load()
    {
        // 各コンポーネントのStart()で復元する
    }

    // Unityの再生開始時に初期化
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetData()
    {
        HasSavedData = false;

        Affection = 0f;
        MiniGameUnlocked = false;

        BGMVolume = 100f;
        SEVolume = 100f;

        dragData.Clear();
        openData.Clear();
    }
}
