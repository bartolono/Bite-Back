using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI
    {
        void BuildMenuLogo(Transform card)
        {
            var texture = Resources.Load<Texture2D>("BiteBackMenu/BiteBackLogo");
            if (texture == null)
            {
                TextAt(card, "BITE\nBACK", 55, 100, 680, 250, 104, Color.white, FontStyle.Bold);
                return;
            }
            var picture = new GameObject("Bite Back logo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            picture.transform.SetParent(card, false);
            picture.texture = texture; picture.raycastTarget = false;
            var rect = picture.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = Vector2.one * .5f;
            rect.anchoredPosition = new Vector2(380, -233);
            float scale = Mathf.Min(680f / texture.width, 310f / texture.height);
            rect.sizeDelta = new Vector2(texture.width, texture.height) * scale;
        }
    }
}
