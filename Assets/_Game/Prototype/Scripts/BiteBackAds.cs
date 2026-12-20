using System;
using UnityEngine;
using UnityEngine.Advertisements;

namespace BiteBack.Prototype
{
    // Owns initialization and ad callbacks. No rewards are granted merely for closing an ad.
    // This component has its own Update, so pausing the game or clearing gameplay effects
    // does not stop loading, retries, or completion callbacks.
    public sealed class BiteBackAds : MonoBehaviour, IUnityAdsInitializationListener
    {
        sealed class Slot
        {
            public string id;
            public bool ready, loading;
            public int generation;
            public float nextLoad, loadStarted;
        }

        sealed class LoadListener : IUnityAdsLoadListener
        {
            readonly BiteBackAds owner;
            readonly Slot slot;
            readonly int generation;
            bool finished;
            public LoadListener(BiteBackAds owner, Slot slot, int generation)
            { this.owner = owner; this.slot = slot; this.generation = generation; }
            public void OnUnityAdsAdLoaded(string id)
            {
                if (finished || owner == null || id != slot.id) return;
                finished = true; owner.LoadFinished(slot, generation, id, true, "");
            }
            public void OnUnityAdsFailedToLoad(string id, UnityAdsLoadError error, string message)
            {
                if (finished || owner == null || id != slot.id) return;
                finished = true; owner.LoadFinished(slot, generation, id, false, error + ": " + message);
            }
        }

        sealed class ShowListener : IUnityAdsShowListener
        {
            readonly BiteBackAds owner;
            readonly Slot slot;
            readonly Action<BiteBackAdResult> completed;
            bool finished, started;
            public ShowListener(BiteBackAds owner, Slot slot, Action<BiteBackAdResult> completed)
            { this.owner = owner; this.slot = slot; this.completed = completed; }
            public void OnUnityAdsShowStart(string id)
            {
                if (finished || started || owner == null || id != slot.id) return;
                started = true;
                owner.pacing.RecordFullscreen(Time.realtimeSinceStartup);
            }
            public void OnUnityAdsShowClick(string id) { }
            public void OnUnityAdsShowComplete(string id, UnityAdsShowCompletionState state)
            {
                if (id != slot.id) return;
                Finish(state == UnityAdsShowCompletionState.COMPLETED ? BiteBackAdResult.Completed : BiteBackAdResult.Skipped);
            }
            public void OnUnityAdsShowFailure(string id, UnityAdsShowError error, string message)
            {
                if (id != slot.id) return;
                if (owner != null) Debug.LogWarning("Bite Back Ads: " + error + " - " + message);
                Finish(BiteBackAdResult.Failed);
            }
            public void Finish(BiteBackAdResult result)
            {
                if (finished || owner == null || owner.disposed) return;
                finished = true;
                // Pace from the end, so a long video cannot immediately trigger another ad.
                if (started || result == BiteBackAdResult.Completed)
                    owner.pacing.RecordFullscreen(Time.realtimeSinceStartup);
                owner.IsShowing = false;
                AudioListener.pause = owner.previousAudioPause;
                slot.nextLoad = Time.realtimeSinceStartup + 1;
                owner.Status = result == BiteBackAdResult.Failed ? "Reklama niedostępna. Spróbuj później." : "";
                owner.activeShow = null;
                completed?.Invoke(result);
            }
        }

        BiteBackAdsSettings config;
        readonly Slot rewarded = new Slot();
        readonly Slot interstitial = new Slot();
        BiteBackAdPacing pacing;
        ShowListener activeShow;
        bool configured, initialized, initializing, disposed, previousAudioPause;
        float nextInitialize, initializeStarted;
        public bool IsShowing { get; private set; }
        public bool SuppressInterstitials { get; set; }
        public bool RewardedReady { get { return initialized && rewarded.ready && !IsShowing; } }
        string status = "Reklamy są niedostępne. Możesz grać dalej.";
        public string Status { get { return BiteBackText.Get(status); } private set { status = value; } }

        public void Initialize()
        {
            pacing = new BiteBackAdPacing(Time.realtimeSinceStartup);
            config = Resources.Load<BiteBackAdsSettings>("BiteBackAdsSettings");
            if (config == null || string.IsNullOrWhiteSpace(config.androidGameId)) return;
#if !UNITY_ANDROID && !UNITY_EDITOR
            Status = "Reklamy są dostępne w wersji na Androida.";
            return;
#else
            if (!Advertisement.isSupported)
            { Status = "Reklamy nie są obsługiwane na tym urządzeniu."; return; }
            rewarded.id = (config.rewardedAdUnitId ?? "").Trim();
            interstitial.id = (config.interstitialAdUnitId ?? "").Trim();
            if (rewarded.id.Length == 0 && (!config.enableInterstitials || interstitial.id.Length == 0)) return;
            if (rewarded.id.Length > 0 && rewarded.id == interstitial.id)
            {
                Debug.LogWarning("Bite Back Ads: Rewarded i Interstitial muszą mieć różne Ad Unit ID. Interstitial pominięty.");
                interstitial.id = "";
            }
            configured = true;
            TryInitialize();
#endif
        }

        void TryInitialize()
        {
            if (!configured || initialized || initializing || disposed) return;
            if (Advertisement.isInitialized) { OnInitializationComplete(); return; }
            if (Application.internetReachability == NetworkReachability.NotReachable)
            { Status = "Brak połączenia. Możesz grać bez reklam."; nextInitialize = Time.realtimeSinceStartup + 10; return; }
            initializing = true;
            initializeStarted = Time.realtimeSinceStartup;
            Status = "Łączenie z reklamami…";
            try
            {
                // No consent flags are fabricated here. Use the privacy flow configured
                // for your Unity Ads project before distributing a production build.
                Advertisement.Initialize(config.androidGameId.Trim(),
                    config.testMode || Application.isEditor || Debug.isDebugBuild, this);
            }
            catch (Exception error)
            { OnInitializationFailed(UnityAdsInitializationError.INTERNAL_ERROR, error.Message); }
        }

        public void OnInitializationComplete()
        {
            if (disposed) return;
            initialized = true; initializing = false;
            Status = "Ładowanie reklamy…";
        }

        public void OnInitializationFailed(UnityAdsInitializationError error, string message)
        {
            if (disposed) return;
            initializing = false;
            nextInitialize = Time.realtimeSinceStartup + Mathf.Max(10, config.retryDelaySeconds);
            Status = "Reklamy chwilowo niedostępne. Możesz grać dalej.";
            Debug.LogWarning("Bite Back Ads initialization: " + error + " - " + message);
        }

        void Update()
        {
            if (!configured || disposed || IsShowing) return;
            float now = Time.realtimeSinceStartup;
            if (!initialized)
            {
                if (initializing && now - initializeStarted > 45)
                { initializing = false; nextInitialize = now + Mathf.Max(10, config.retryDelaySeconds); Status = "Reklamy chwilowo niedostępne."; }
                if (!initializing && now >= nextInitialize) TryInitialize();
                return;
            }
            TickLoad(rewarded, now);
            if (config.enableInterstitials && !SuppressInterstitials) TickLoad(interstitial, now);
        }

        void TickLoad(Slot slot, float now)
        {
            if (string.IsNullOrEmpty(slot.id) || slot.ready) return;
            if (slot.loading && now - slot.loadStarted > 40)
            {
                slot.loading = false; slot.generation++;
                slot.nextLoad = now + Mathf.Max(10, config.retryDelaySeconds);
                if (slot == rewarded) Status = "Reklama chwilowo niedostępna. Spróbuj później.";
            }
            if (slot.loading || now < slot.nextLoad) return;
            if (Application.internetReachability == NetworkReachability.NotReachable)
            { slot.nextLoad = now + 10; if (slot == rewarded) Status = "Brak połączenia. Możesz grać bez reklam."; return; }
            slot.loading = true; slot.loadStarted = now;
            int generation = ++slot.generation;
            if (slot == rewarded) Status = "Ładowanie reklamy…";
            try { Advertisement.Load(slot.id, new LoadListener(this, slot, generation)); }
            catch (Exception error) { LoadFinished(slot, generation, slot.id, false, error.Message); }
        }

        void LoadFinished(Slot slot, int generation, string id, bool success, string message)
        {
            if (disposed || generation != slot.generation || id != slot.id) return;
            slot.loading = false; slot.ready = success;
            slot.nextLoad = Time.realtimeSinceStartup + Mathf.Max(10, config.retryDelaySeconds);
            if (slot == rewarded) Status = success ? "Reklama gotowa." : "Reklama chwilowo niedostępna. Spróbuj później.";
            if (!success) Debug.LogWarning("Bite Back Ads load (" + id + "): " + message);
        }

        public void RecordCompletedRun() { pacing?.RecordCompletedRun(); }

        public bool TryShowRewarded(Action<BiteBackAdResult> completed)
        { return TryShow(rewarded, completed); }

        public bool TryShowInterstitial(Action<BiteBackAdResult> completed)
        {
            if (SuppressInterstitials || config == null || !config.enableInterstitials || pacing == null ||
                !pacing.CanShowInterstitial(Time.realtimeSinceStartup, config.completedRunsBetweenAds,
                    config.minimumSecondsBetweenAds)) return false;
            return TryShow(interstitial, completed);
        }

        bool TryShow(Slot slot, Action<BiteBackAdResult> completed)
        {
            if (disposed || !initialized || !slot.ready || IsShowing || string.IsNullOrEmpty(slot.id)) return false;
            slot.ready = false; IsShowing = true;
            previousAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            activeShow = new ShowListener(this, slot, completed);
            try { Advertisement.Show(slot.id, activeShow); }
            catch (Exception error)
            { Debug.LogWarning("Bite Back Ads show: " + error.Message); activeShow?.Finish(BiteBackAdResult.Failed); }
            return true;
        }

        void OnDestroy()
        {
            disposed = true;
            if (IsShowing) AudioListener.pause = previousAudioPause;
            IsShowing = false; activeShow = null;
        }
    }
}
