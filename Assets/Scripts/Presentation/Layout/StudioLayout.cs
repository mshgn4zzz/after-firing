using UnityEngine;
using UnityEngine.UI;

namespace AfterFiring.Presentation
{
    public static class StudioLayout
    {
        public const float PageWidth = 720f;
        public const float PageHeight = 1280f;

        public static RectTransform CreateCanvas(string name, int order)
        {
            GameObject anchor = new GameObject(name, typeof(RectTransform), typeof(Canvas));

            Canvas canvas = anchor.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = anchor.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PageWidth, PageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            anchor.AddComponent<GraphicRaycaster>();
            return anchor.GetComponent<RectTransform>();
        }

        public static bool TryFit(RectTransform safeArea, RectTransform sheet, ref Rect lastArea, ref Vector2 lastSize)
        {
            Rect area = Screen.safeArea;

            if (Screen.width <= 0 || Screen.height <= 0 || area.width <= 0f || area.height <= 0f)
            {
                return false;
            }

            bool isNewArea = area != lastArea;

            if (isNewArea)
            {
                lastArea = area;
                safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
                safeArea.offsetMin = Vector2.zero;
                safeArea.offsetMax = Vector2.zero;
            }

            Vector2 size = safeArea.rect.size;

            if ((isNewArea == false && size == lastSize) || size.x <= 0f || size.y <= 0f)
            {
                return false;
            }

            lastSize = size;
            float scale = Mathf.Min(size.x / PageWidth, size.y / PageHeight);
            sheet.sizeDelta = size / scale;
            sheet.localScale = Vector3.one * scale;
            return true;
        }

        public static RectTransform CreateNode(string name, RectTransform parent)
        {
            GameObject node = new GameObject(name, typeof(RectTransform));
            RectTransform rect = node.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform node)
        {
            node.anchorMin = Vector2.zero;
            node.anchorMax = Vector2.one;
            node.offsetMin = Vector2.zero;
            node.offsetMax = Vector2.zero;
        }

        public static void Position(RectTransform node, float x, float y, float width, float height)
        {
            Vector2 start = new Vector2(0f, 1f);
            node.anchorMin = start;
            node.anchorMax = start;
            node.pivot = start;
            node.anchoredPosition = new Vector2(x, -y);
            node.sizeDelta = new Vector2(width, height);
        }

        public static void CenterGraphic(RectTransform node, float centerX, float centerY)
        {
            node.pivot = new Vector2(0.5f, 0.5f);
            node.anchoredPosition = new Vector2(centerX, -centerY);
        }

        public static Image Paint(RectTransform node, Color color, bool isTarget = false)
        {
            Image image = node.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = isTarget;
            image.canvasRenderer.cullTransparentMesh = isTarget == false;
            return image;
        }

        public static EnamelPlate GlazePlate(RectTransform node, Color color, float radius)
        {
            EnamelPlate plate = node.gameObject.AddComponent<EnamelPlate>();
            plate.color = color;
            plate.raycastTarget = false;
            plate.SetRadius(radius);
            return plate;
        }

        public static RectTransform PlaceBand(RectTransform parent, string name, float inset, float height,
            bool isBottom = false)
        {
            RectTransform group = CreateNode(name, parent);
            float edge = 1f;
            float offset = -inset;

            if (isBottom)
            {
                edge = 0f;
                offset = inset;
            }

            group.anchorMin = new Vector2(0.5f, edge);
            group.anchorMax = group.anchorMin;
            group.pivot = group.anchorMin;
            group.sizeDelta = new Vector2(PageWidth, height);
            group.anchoredPosition = new Vector2(0f, offset);
            return group;
        }

        public static RectTransform AddRule(
            string name, RectTransform parent, float x, float y, float width, float height, Color color)
        {
            RectTransform line = CreateNode(name, parent);
            Position(line, x, y, width, height);
            Paint(line, color);
            return line;
        }
    }
}
