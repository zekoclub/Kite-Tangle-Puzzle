using System;
using System.Linq;
using UnityEngine;
#if !UNITY_EDITOR && UNITY_ANDROID
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

// Google AdMob (Google Mobile Ads Unity plugin 11.5.0, in Assets/GoogleMobileAds), kept fair:
// - Rewarded: only when the player asks for one ("+1 FREE" slot, continue after losing, Free Coins, boosters).
// - Interstitial: only after a win, from level FirstInterstitialLevel on, at most once every InterstitialEveryWins
//   wins and never within MinGapSeconds of another full-screen ad. Never after a loss.
// - App open: only when the player comes back after AwaySeconds+ away, from level FirstInterstitialLevel on,
//   never on a cold start and never within MinGapSeconds of another full-screen ad.
// - Banner: an adaptive banner at the bottom of the screen. BannerPx is its height; the board and the UI
//   (TangleBoard.ComputeLayout, SafeArea) leave that much room so it never covers a kite or a button.
// Test = true uses Google's public TEST units (always fill, never pay). For release put the Kite Tangle units
// from AdMob in the Live* constants and set Test = false; Builder writes the matching App ID into the plugin settings.
// Consent (GDPR/EEA) goes through Google's UMP form before any ad is requested.
// In the Editor and desktop builds there is no SDK: rewarded ads succeed at once and no interstitial shows
// (-bannerpx N on a desktop build fakes a banner of N pixels for the screenshot tour).
// Remove Ads (Progress.NoAds): no interstitials, app-open ads or banner; GameUI gives rewards without an ad (a few a day).
// Testing "no ad available": a file named ads_off_test in Application.persistentDataPath (on a phone:
//   adb shell touch /sdcard/Android/data/com.zekoclub.kitetangle/files/ads_off_test
// then restart the app), or -noads on a desktop build, makes every ad fail to load, so the coin options can be checked.
public static class Ads
{
    public const bool Test = true;

    // Kite Tangle's own AdMob app and units (AdMob > Apps > Kite Tangle). Empty until they are created.
    public const string LiveAppId = "";
    const string LiveRewarded = "";
    const string LiveInterstitial = "";
    const string LiveAppOpen = "";
    const string LiveBanner = "";

    public const string TestAppId = "ca-app-pub-3940256099942544~3347511713";
    public static string AppId => Test ? TestAppId : LiveAppId;
    public static bool LiveIdsMissing => new[] { LiveAppId, LiveRewarded, LiveInterstitial, LiveAppOpen, LiveBanner }
        .Any(string.IsNullOrEmpty);

    const string RewardedUnitId = Test ? "ca-app-pub-3940256099942544/5224354917" : LiveRewarded;
    const string InterstitialUnitId = Test ? "ca-app-pub-3940256099942544/1033173712" : LiveInterstitial;
    const string AppOpenUnitId = Test ? "ca-app-pub-3940256099942544/9257395921" : LiveAppOpen;
    const string BannerUnitId = Test ? "ca-app-pub-3940256099942544/9214589741" : LiveBanner;

    public static readonly bool TestNoFill = DetectTestNoFill();

    static bool DetectTestNoFill()
    {
        try
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-noads") >= 0) return true;
            return System.IO.File.Exists(System.IO.Path.Combine(Application.persistentDataPath, "ads_off_test"));
        }
        catch (Exception) { return false; }
    }


    public const int FirstInterstitialLevel = 10;
    public const int InterstitialEveryWins = 4;
    public const float MinGapSeconds = 180f;
    public const float AwaySeconds = 30f;

    // Height of the bottom banner in screen pixels (0 while there is none). Read by TangleBoard.ComputeLayout.
    public static float BannerPx { get; private set; }

    static int winsSinceInterstitial;
    static float lastFullScreenAt = -MinGapSeconds;

    // Called after every win. True when an interstitial may show now (the rules above).
    static bool InterstitialDue(int level)
    {
        if (Progress.NoAds) return false;
        winsSinceInterstitial++;
        return level >= FirstInterstitialLevel && winsSinceInterstitial >= InterstitialEveryWins
               && Time.realtimeSinceStartup - lastFullScreenAt >= MinGapSeconds;
    }

#if !UNITY_EDITOR && UNITY_ANDROID
    static bool started, initialised, loadingRewarded, loadingInterstitial;
    static RewardedAd rewarded;
    static InterstitialAd interstitial;
    static float retryRewardedAt;
    static AppOpenAd appOpen;
    static DateTime appOpenLoadedAt, wentAway = DateTime.MaxValue;
    static bool loadingAppOpen, showingAd;
    static BannerView banner;

    // Call once at startup: asks for consent where the law needs it, then starts the SDK.
    public static void Init()
    {
        if (started) return;
        started = true;
        if (TestNoFill) Debug.LogWarning("[Ads] ads_off_test: every ad will fail to load (testing).");
        ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
        {
            if (updateError != null) Debug.LogWarning("[Ads] Consent update failed: " + updateError.Message);
            ConsentForm.LoadAndShowConsentFormIfRequired(formError =>
            {
                if (formError != null) Debug.LogWarning("[Ads] Consent form: " + formError.Message);
                if (ConsentInformation.CanRequestAds()) StartSdk();
            });
        });
        if (ConsentInformation.CanRequestAds()) StartSdk(); // consent from an earlier session
    }

    static void StartSdk()
    {
        if (initialised) return;
        initialised = true;
        MobileAds.RaiseAdEventsOnUnityMainThread = true;
        MobileAds.Initialize(_ =>
        {
            LoadRewarded();
            LoadInterstitial();
            LoadAppOpen();
            RefreshBanner();
            AppStateEventNotifier.AppStateChanged += OnAppState;
        });
    }

    // Settings shows a "Privacy choices" button when this is true (EEA users must be able to change consent).
    public static bool PrivacyOptionsRequired =>
        ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public static void ShowPrivacyOptions() => ConsentForm.ShowPrivacyOptionsForm(error =>
    {
        if (error != null) Debug.LogWarning("[Ads] Privacy options: " + error.Message);
        if (ConsentInformation.CanRequestAds()) StartSdk();
    });

    static void LoadRewarded()
    {
        if (TestNoFill || !initialised || loadingRewarded || (rewarded != null && rewarded.CanShowAd())) return;
        loadingRewarded = true;
        RewardedAd.Load(RewardedUnitId, new AdRequest(), (ad, error) =>
        {
            loadingRewarded = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning("[Ads] Rewarded failed to load: " + (error?.GetMessage() ?? "no ad"));
                retryRewardedAt = Time.realtimeSinceStartup + 30f;
                return;
            }
            rewarded = ad;
        });
    }

    static void LoadInterstitial()
    {
        if (TestNoFill || Progress.NoAds || !initialised || loadingInterstitial || (interstitial != null && interstitial.CanShowAd())) return;
        loadingInterstitial = true;
        InterstitialAd.Load(InterstitialUnitId, new AdRequest(), (ad, error) =>
        {
            loadingInterstitial = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning("[Ads] Interstitial failed to load: " + (error?.GetMessage() ?? "no ad"));
                return;
            }
            interstitial = ad;
        });
    }

    public static bool RewardedReady
    {
        get
        {
            bool ready = rewarded != null && rewarded.CanShowAd();
            if (!ready && Time.realtimeSinceStartup >= retryRewardedAt) LoadRewarded();
            return ready;
        }
    }

    // onDone(true) only when Google confirms the reward was earned. Game sound is paused while the ad plays.
    public static void ShowRewarded(string placement, Action<bool> onDone)
    {
        var ad = rewarded;
        if (ad == null || !ad.CanShowAd()) { onDone?.Invoke(false); LoadRewarded(); return; }
        rewarded = null;
        bool earned = false, finished = false;
        void Finish()
        {
            if (finished) return;
            finished = true;
            AdClosed();
            ad.Destroy();
            LoadRewarded();
            onDone?.Invoke(earned);
        }
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += error => { Debug.LogWarning($"[Ads] Rewarded '{placement}' could not show: {error.GetMessage()}"); Finish(); };
        AdOpening();
        ad.Show(_ => earned = true);
    }

    // After a win: shows an interstitial if one is due and loaded. onDone always runs (after the ad closes).
    public static void AfterWin(int level, Action onDone)
    {
        var ad = interstitial;
        if (!InterstitialDue(level) || ad == null || !ad.CanShowAd())
        {
            LoadInterstitial();
            onDone?.Invoke();
            return;
        }
        interstitial = null;
        winsSinceInterstitial = 0;
        bool finished = false;
        void Finish()
        {
            if (finished) return;
            finished = true;
            AdClosed();
            ad.Destroy();
            LoadInterstitial();
            onDone?.Invoke();
        }
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += error => { Debug.LogWarning("[Ads] Interstitial could not show: " + error.GetMessage()); Finish(); };
        AdOpening();
        ad.Show();
    }

    // ---------- app open ----------

    static void LoadAppOpen()
    {
        if (TestNoFill || Progress.NoAds || !initialised || loadingAppOpen) return;
        loadingAppOpen = true;
        AppOpenAd.Load(AppOpenUnitId, new AdRequest(), (ad, error) =>
        {
            loadingAppOpen = false;
            if (error != null || ad == null)
            {
                Debug.LogWarning("[Ads] App open failed to load: " + (error?.GetMessage() ?? "no ad"));
                return;
            }
            appOpen?.Destroy();
            appOpen = ad;
            appOpenLoadedAt = DateTime.UtcNow;
        });
    }

    static void OnAppState(AppState state)
    {
        if (state == AppState.Background) { if (!showingAd) wentAway = DateTime.UtcNow; return; }
        double away = (DateTime.UtcNow - wentAway).TotalSeconds;
        wentAway = DateTime.MaxValue;
        if (away >= AwaySeconds) MaybeAppOpen();
    }

    static void MaybeAppOpen()
    {
        if (showingAd || Progress.NoAds || Progress.Level < FirstInterstitialLevel) return;
        if (Time.realtimeSinceStartup - lastFullScreenAt < MinGapSeconds) return;
        var ad = appOpen;
        if (ad == null || (DateTime.UtcNow - appOpenLoadedAt).TotalHours >= 4 || !ad.CanShowAd())
        {
            // App open ads expire after 4 hours.
            ad?.Destroy();
            appOpen = null;
            LoadAppOpen();
            return;
        }
        appOpen = null;
        bool finished = false;
        void Finish()
        {
            if (finished) return;
            finished = true;
            AdClosed();
            ad.Destroy();
            LoadAppOpen();
        }
        ad.OnAdFullScreenContentClosed += Finish;
        ad.OnAdFullScreenContentFailed += error => { Debug.LogWarning("[Ads] App open could not show: " + error.GetMessage()); Finish(); };
        AdOpening();
        ad.Show();
    }

    // ---------- banner ----------

    // Creates the bottom banner, or removes it once Remove Ads is owned. Call again after a purchase or refund.
    public static void RefreshBanner()
    {
        if (!initialised) return;
        if (Progress.NoAds || TestNoFill)
        {
            banner?.Destroy();
            banner = null;
            BannerPx = 0;
            return;
        }
        if (banner != null) return;
        var size = AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(AdSize.FullWidth);
        var b = banner = new BannerView(BannerUnitId, size, AdPosition.Bottom);
        b.OnBannerAdLoaded += () => { if (b == banner) BannerPx = b.GetHeightInPixels(); };
        b.OnBannerAdLoadFailed += error =>
        {
            Debug.LogWarning("[Ads] Banner failed to load: " + error?.GetMessage());
            // The space stays reserved once a banner has shown, so the board doesn't jump; the SDK retries by itself.
        };
        b.LoadAd(new AdRequest());
    }

    static void AdOpening()
    {
        showingAd = true;
        AudioListener.pause = true; // game sound is paused while a full-screen ad plays
    }

    static void AdClosed()
    {
        showingAd = false;
        AudioListener.pause = false;
        lastFullScreenAt = Time.realtimeSinceStartup;
        wentAway = DateTime.MaxValue; // a click-through to the browser doesn't count as being away
    }
#else
    public static void Init()
    {
        // Desktop screenshot tour: -bannerpx N fakes a banner N pixels high.
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-bannerpx");
        if (i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], out float px)) fakeBannerPx = px;
        RefreshBanner();
    }

    static float fakeBannerPx;
    public static void RefreshBanner() => BannerPx = Progress.NoAds ? 0 : fakeBannerPx;
    public static bool PrivacyOptionsRequired => false;
    public static void ShowPrivacyOptions() { }
    public static bool RewardedReady => !TestNoFill;

    public static void ShowRewarded(string placement, Action<bool> onDone)
    {
        Debug.Log($"[Ads] (no SDK here) rewarded '{placement}' " + (TestNoFill ? "has no ad (-noads)." : "granted."));
        onDone?.Invoke(!TestNoFill);
    }

    public static void AfterWin(int level, Action onDone)
    {
        if (InterstitialDue(level)) { winsSinceInterstitial = 0; Debug.Log($"[Ads] (no SDK here) interstitial would show after level {level}."); }
        onDone?.Invoke();
    }
#endif
}
