using UnityEngine;
using UnityEngine.UI;

/// <summary>把玩家与目标投影到同一 UI 坐标系，显示方向、任务序号和距离。</summary>
public class UI_TaskGuiderWindowItem : MonoBehaviour
{
    [SerializeField]
    private Text infoText;
    [SerializeField] private RectTransform arrow;
    private Vector3 targetPosition;
    private RectTransform rectTransform => (RectTransform)transform;
    private int index;
    public void Init(Vector3 target, int index)
    {
        this.targetPosition = target;
        // 兼容尚未重新加载的旧条目；正式预制体直接绑定 Arrow。
        if (arrow == null) arrow = transform.Find("Arrow") as RectTransform;
        rectTransform.localRotation = Quaternion.identity;
        UpdateIndex(index);
    }

    public void UpdateIndex(int index)
    {
        this.index = index;
        if (infoText != null)
            infoText.text = (index + 1).ToString();
    }

    public void SetTargetPosition(Vector3 target)
    {
        targetPosition = target;
    }

    public void UpdatePosition(Vector3 playerPosition)
    {
        UpdatePosition(playerPosition, Camera.main);
    }

    public void UpdatePosition(Vector3 playerPosition, Camera mainCamera)
    {
        RectTransform parent = transform.parent as RectTransform;
        if (mainCamera == null || parent == null || parent.rect.width <= 0 || parent.rect.height <= 0) return;
        Canvas canvas = parent.GetComponentInParent<Canvas>();
        Camera uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector3 targetScreen = mainCamera.WorldToScreenPoint(targetPosition);
        if (!IsFinite(targetScreen.x) || !IsFinite(targetScreen.y) || !IsFinite(targetScreen.z)) return;
        if (!ToLocal(parent, targetScreen, uiCamera, out Vector2 targetLocal) ||
            !ToLocal(parent, mainCamera.pixelRect.center, uiCamera, out Vector2 viewCenter)) return;

        Vector3 playerScreen = mainCamera.WorldToScreenPoint(playerPosition);
        Vector2 playerLocal = viewCenter;
        if (playerScreen.z > 0 && ToLocal(parent, playerScreen, uiCamera, out Vector2 projectedPlayer))
            playerLocal = projectedPlayer;

        rectTransform.localRotation = Quaternion.identity;
        Rect safeBounds = GetSafeBounds(parent.rect);
        Vector2 position = CalculatePosition(safeBounds, playerLocal, targetLocal, viewCenter, targetScreen.z <= 0, out Vector2 direction);
        // ScreenPointToLocalPoint 的结果以父节点 pivot 为原点，不依赖条目自身 anchors。
        rectTransform.localPosition = new Vector3(position.x, position.y, 0);
        if (arrow != null && direction.sqrMagnitude > 0.0001f)
            arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        if (infoText != null) infoText.text = $"{index + 1},{Vector3.Distance(playerPosition, targetPosition):F2}m";
    }

    private Rect GetSafeBounds(Rect parent)
    {
        Rect item = rectTransform.rect;
        Vector3 scale = rectTransform.localScale;
        float minX = parent.xMin - item.xMin * Mathf.Abs(scale.x);
        float maxX = parent.xMax - item.xMax * Mathf.Abs(scale.x);
        float minY = parent.yMin - item.yMin * Mathf.Abs(scale.y);
        float maxY = parent.yMax - item.yMax * Mathf.Abs(scale.y);
        if (minX > maxX) minX = maxX = parent.center.x;
        if (minY > maxY) minY = maxY = parent.center.y;
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    // 位置与旋转共用同一方向。背后目标的负深度投影先纠正镜像，不再减一次玩家位置。
    internal static Vector2 CalculatePosition(Rect bounds, Vector2 player, Vector2 target, Vector2 viewCenter, bool behind, out Vector2 direction)
    {
        direction = behind ? viewCenter - target : target - player;
        if (direction.sqrMagnitude < 0.0001f) direction = behind ? Vector2.down : Vector2.up;
        bool inside = target.x >= bounds.xMin && target.x <= bounds.xMax && target.y >= bounds.yMin && target.y <= bounds.yMax;
        if (!behind && inside) return target;

        Vector2 origin = new Vector2(Mathf.Clamp(player.x, bounds.xMin, bounds.xMax), Mathf.Clamp(player.y, bounds.yMin, bounds.yMax));
        float distance = float.PositiveInfinity;
        if (direction.x > 0.0001f) distance = Mathf.Min(distance, (bounds.xMax - origin.x) / direction.x);
        else if (direction.x < -0.0001f) distance = Mathf.Min(distance, (bounds.xMin - origin.x) / direction.x);
        if (direction.y > 0.0001f) distance = Mathf.Min(distance, (bounds.yMax - origin.y) / direction.y);
        else if (direction.y < -0.0001f) distance = Mathf.Min(distance, (bounds.yMin - origin.y) / direction.y);
        if (!IsFinite(distance)) return bounds.center;
        Vector2 point = origin + direction * Mathf.Max(0, distance);
        return new Vector2(Mathf.Clamp(point.x, bounds.xMin, bounds.xMax), Mathf.Clamp(point.y, bounds.yMin, bounds.yMax));
    }

    private static bool ToLocal(RectTransform parent, Vector2 screenPoint, Camera uiCamera, out Vector2 localPoint)
    {
        return RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, uiCamera, out localPoint);
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
