using UnityEngine;

namespace BiteBack.Prototype
{
    [CreateAssetMenu(menuName = "Bite Back/Ads Settings", fileName = "BiteBackAdsSettings")]
    public sealed class BiteBackAdsSettings : ScriptableObject
    {
        [Header("Unity Ads - Android")]
        [Tooltip("Android Game ID from Unity Ads Monetization. Not the Unity Project ID or a LevelPlay App Key.")]
        public string androidGameId = "";
        [Tooltip("Copy the exact Rewarded Ad Unit ID from your dashboard. A banner ID cannot be used here.")]
        public string rewardedAdUnitId = "";
        [Tooltip("Optional: exact Interstitial Ad Unit ID from the dashboard.")]
        public string interstitialAdUnitId = "";
        public bool testMode = true;
        [Header("Optional interstitials after results")]
        public bool enableInterstitials = false;
        [Range(2, 10)] public int completedRunsBetweenAds = 3;
        [Range(30, 600)] public float minimumSecondsBetweenAds = 90;
        [Header("Loading")]
        [Range(10, 120)] public float retryDelaySeconds = 20;
    }
}
