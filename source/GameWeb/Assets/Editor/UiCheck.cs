using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Tsukikage.EditorTools
{
    /// <summary>
    /// V4.2.6：设置界面滑条“点得动”验证。
    /// 之前的 bug 是 UIUtil.Img 默认 raycastTarget=false，Slider 本身不是 Graphic，
    /// 整条滑条既收不到 pointerDown 也收不到 drag。这里用真实的 EventSystem 射线
    /// 和 pointerDown/drag 事件跑一遍，确认命中区域和值变化都正常。
    /// </summary>
    public static class UiCheck
    {
        public static void Run()
        {
            var esGo = new GameObject("UiCheckEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var canvasGo = UIUtil.CreateCanvas();
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            float last = -1f;
            var slider = UIUtil.Slider(canvasGo.transform, 0.5f, new Vector2(600, 24), v => last = v);
            var srt = (RectTransform)slider.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.anchoredPosition = Vector2.zero;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(canvasGo.GetComponent<RectTransform>());

            // 1) 命中区域：Slider 本身不是 Graphic，必须由 bg 接住射线。
            //    batchmode 没有真实屏幕（Screen.width=0），EventSystem.RaycastAll 算不出坐标，
            //    所以这里直接校验根因字段：bg.raycastTarget 必须为 true，且 bg 覆盖整条滑条。
            var bg = slider.transform.Find("bg").GetComponent<Image>();
            bool hitSlider = bg != null && bg.raycastTarget
                && bg.rectTransform.rect.width >= srt.rect.width - 1f
                && bg.rectTransform.rect.height >= srt.rect.height - 1f;

            var es = esGo.GetComponent<EventSystem>();
            es.pixelDragThreshold = 0;

            // 2) 拖动：在左端按下，拖到右端，value 必须变大
            var bgRt = (RectTransform)slider.transform.Find("bg");
            var corners = new Vector3[4];
            bgRt.GetWorldCorners(corners);
            Vector2 left = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 right = RectTransformUtility.WorldToScreenPoint(null, corners[2]);

            float before = slider.value;
            var ped = new PointerEventData(es);
            ped.button = PointerEventData.InputButton.Left;
            ped.position = left + new Vector2(4, 0);
            ped.pressPosition = ped.position;
            ExecuteEvents.Execute(slider.gameObject, ped, ExecuteEvents.pointerDownHandler);
            float afterDown = slider.value;

            ped.position = right - new Vector2(4, 0);
            ped.delta = ped.position - left;
            ExecuteEvents.Execute(slider.gameObject, ped, ExecuteEvents.dragHandler);
            float afterDrag = slider.value;

            bool dragWorks = Mathf.Abs(afterDrag - afterDown) > 0.2f;
            bool callbackFired = Mathf.Abs(last - afterDrag) < 0.001f;

            Debug.Log(string.Format(
                "[UiCheck] bgRaycast={0} bgCovers={1} before={2:F3} down={3:F3} drag={4:F3} cb={5:F3} dragWorks={6} cbFired={7} => {8}",
                bg.raycastTarget, hitSlider, before, afterDown, afterDrag, last, dragWorks, callbackFired,
                (hitSlider && dragWorks && callbackFired) ? "PASS" : "FAIL"));

            Object.DestroyImmediate(canvasGo);
            Object.DestroyImmediate(esGo);
        }
    }
}
