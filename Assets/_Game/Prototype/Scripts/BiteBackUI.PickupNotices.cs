using UnityEngine;
using UnityEngine.UI;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackUI
    {
        const float PickupNoticeTop = AnnouncementTop + AnnouncementHeight + 14;
        const float PickupNoticeHeight = 84;
        readonly BiteBackPickupNoticeQueue pickupNotices = new BiteBackPickupNoticeQueue();
        CanvasGroup pickupNoticeGroup;
        RectTransform pickupNoticeRect;
        Image pickupNoticeStripe;
        Text pickupNoticeTitle, pickupNoticeDetail;
        BiteBackPickupNotice shownPickupNotice;
        int shownPickupCount;
        BiteBackLanguage pickupNoticeLanguage;

        void BuildPickupNotices()
        {
            var background = Box("Pickup notice", hud.transform, new Vector2(.5f, 1),
                new Vector2(0, -(PickupNoticeTop + PickupNoticeHeight * .5f)),
                new Vector2(760, PickupNoticeHeight), new Color(.025f, .04f, .055f, .92f));
            background.raycastTarget = false;
            pickupNoticeRect = background.rectTransform;
            pickupNoticeGroup = background.gameObject.AddComponent<CanvasGroup>();
            pickupNoticeGroup.alpha = 0;
            pickupNoticeGroup.interactable = false; pickupNoticeGroup.blocksRaycasts = false;
            pickupNoticeStripe = BoxAt("Pickup notice stripe", background.transform, 0, 0, 6, PickupNoticeHeight, Accent);
            pickupNoticeStripe.raycastTarget = false;
            pickupNoticeTitle = TextAt(background.transform, "", 25, 4, 710, 42, 34, Accent, FontStyle.Bold);
            pickupNoticeTitle.alignment = TextAnchor.MiddleCenter;
            pickupNoticeTitle.resizeTextForBestFit = true;
            pickupNoticeTitle.resizeTextMinSize = 24; pickupNoticeTitle.resizeTextMaxSize = 34;
            pickupNoticeDetail = TextAt(background.transform, "", 25, 48, 710, 32, 23, Color.white);
            pickupNoticeDetail.alignment = TextAnchor.MiddleCenter;
            pickupNoticeDetail.resizeTextForBestFit = true;
            pickupNoticeDetail.resizeTextMinSize = 17; pickupNoticeDetail.resizeTextMaxSize = 23;
        }

        public void NotifyPickup(int kind) { pickupNotices.Add(kind); }
        void ResetPickupNotices()
        {
            pickupNotices.Clear(); shownPickupNotice = null; shownPickupCount = 0;
            if (pickupNoticeGroup != null) pickupNoticeGroup.alpha = 0;
        }
        void UpdatePickupNotices()
        {
            if (pickupNoticeGroup == null) return;
            if (game.State == PrototypeState.Menu || game.State == PrototypeState.Results)
            { ResetPickupNotices(); return; }
            if (game.IsPlaying && !game.Ads.IsShowing && !game.IsTransitioning) pickupNotices.Tick(Time.deltaTime);
            pickupNoticeGroup.alpha = pickupNotices.Alpha;
            var current = pickupNotices.Current;
            if (current == null) { shownPickupNotice = null; return; }
            float width = Mathf.Min(760, Mathf.Max(260, safe.rect.width - 40));
            pickupNoticeRect.sizeDelta = new Vector2(width, PickupNoticeHeight);
            pickupNoticeTitle.rectTransform.sizeDelta = new Vector2(width - 50, 42);
            pickupNoticeDetail.rectTransform.sizeDelta = new Vector2(width - 50, 32);
            if (current == shownPickupNotice && current.Count == shownPickupCount && pickupNoticeLanguage == BiteBackText.Language) return;
            shownPickupNotice = current; shownPickupCount = current.Count; pickupNoticeLanguage = BiteBackText.Language;
            Color color;
            string detail;
            if (current.Kind == 0)
            {
                pickupNoticeTitle.text = BiteBackText.Choose("APTECZKA", "MEDKIT");
                detail = "+30 HP"; color = new Color(.38f, .9f, .52f);
            }
            else if (current.Kind == 1)
            {
                pickupNoticeTitle.text = BiteBackText.Choose("OBRAŻENIA", "DAMAGE");
                detail = BiteBackText.Choose("×1,5 przez 10 s", "×1.5 for 10 s"); color = Gold;
            }
            else
            {
                pickupNoticeTitle.text = BiteBackText.Choose("GRANAT", "GRENADE");
                detail = "+1"; color = new Color(.35f, .8f, 1);
            }
            pickupNoticeDetail.text = (current.Count > 1 ? BiteBackText.Choose("Zebrano: ", "Collected: ") +
                current.Count.ToString("N0", BiteBackText.Culture) + "  •  " : "") + detail;
            pickupNoticeTitle.color = color; pickupNoticeStripe.color = color;
        }
    }
}
