using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UIKit;

// Screenshot tour of every screen, for design review on a desktop build (Builder.BuildLinuxTour).
// Only runs when the player is started with -uitour <folder>; it never runs on a phone.
public partial class GameUI
{
    void StartTourIfAsked()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-uitour");
        if (i < 0 || i + 1 >= args.Length) return;
        Progress.Sound = false;
        if (Ads.BannerPx > 0) FakeBanner(); // -bannerpx N: show where the ad banner goes
        StartCoroutine(Tour(args[i + 1]));
    }

    // A gray "Ad" strip as tall as the fake banner, drawn over everything at the bottom of the screen.
    void FakeBanner()
    {
        var go = new GameObject("FakeBanner", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var strip = Img((RectTransform)go.transform, "Strip", null, new Color(0.35f, 0.35f, 0.38f, 1f));
        var rt = strip.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(0f, Ads.BannerPx); // a plain canvas (no scaler mode) works in screen pixels
        Label(strip.rectTransform, "Test Ad (banner)", 24, Color.white, Art.Body).rectTransform.Fill();
    }

    IEnumerator Shot(string folder, string name)
    {
        yield return new WaitForSecondsRealtime(0.9f); // let tweens settle
        yield return new WaitForEndOfFrame();
        // Read the finished frame (the ScreenCapture module isn't in this project).
        var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        yield return null;
        Debug.Log("[UiTour] " + name);
    }

    IEnumerator Play(int level)
    {
        yield return LoadLevel(level);
        CloseAllPopups();
    }

    IEnumerator Moves(int count)
    {
        for (int m = 0; m < count && board.State == TangleBoard.GameState.Playing; m++)
        {
            int k = board.NextGoodKite();
            if (k < 0) break;
            board.Tap(k);
            yield return new WaitForSecondsRealtime(0.15f);
        }
    }

    IEnumerator Tour(string folder)
    {
        Directory.CreateDirectory(folder);
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot(folder, "01-home");
        ShowMap();
        yield return Shot(folder, "02-map");
        ShowHome();

        yield return LoadLevel(1); // first time: the How to play card
        yield return Shot(folder, "03-tutorial-card");
        CloseAllPopups();
        yield return Shot(folder, "04-level1");
        int covered = board.SomeCoveredKite();
        if (covered >= 0) board.Tap(covered); // level 1 forgives the mistake and says why
        yield return Shot(folder, "04b-level1-wrong-tap");
        yield return Moves(1);
        yield return Shot(folder, "04c-level1-next-arrow");

        yield return Play(2);
        yield return Shot(folder, "04d-level2");
        yield return Play(3);
        yield return Shot(folder, "04e-level3");
        yield return Play(4);
        yield return Shot(folder, "04f-level4");

        yield return Play(5);
        yield return Shot(folder, "05-level5-day");
        yield return Moves(5);
        yield return Shot(folder, "06-level5-moves");
        board.ShowHint();
        yield return new WaitForSecondsRealtime(0.3f);
        yield return Shot(folder, "07-hint");

        yield return Play(8);
        yield return Shot(folder, "08-level8-dusk");
        yield return Play(13);
        yield return Shot(folder, "09-level13-night");

        OpenPopup(pause);
        yield return Shot(folder, "10-pause");
        CloseAllPopups();
        ShowHome();
        OpenPopup(quit);
        yield return Shot(folder, "10b-quit");
        CloseAllPopups();
        CloudSave.Preview = true; // desktop: show the backup rows as a signed-in player sees them
        RefreshSettings();
        OpenPopup(settings);
        yield return Shot(folder, "11-settings");
        CloseAllPopups();
        Progress.AutoBackup = false;
        RefreshSettings();
        OpenPopup(settings);
        yield return Shot(folder, "11b-settings-auto-backup-off");
        CloseAllPopups();
        Progress.AutoBackup = true;
        CloudSave.Preview = false;
        OpenPopup(shop);
        yield return Shot(folder, "12-shop");
        CloseAllPopups();
        yield return Play(13); // the quit step went Home, so load a level again for the Lose screen

        for (int t = 0; t < 3; t++)
        {
            int k = board.SomeCoveredKite();
            if (k >= 0) board.Tap(k);
        }
        yield return new WaitForSecondsRealtime(1f);
        yield return Shot(folder, "13-lose");

        yield return Play(2);
        yield return Moves(40);
        yield return new WaitForSecondsRealtime(2.5f);
        yield return Shot(folder, "14-win");

        ShowHome();
        ShowStats();
        yield return Shot(folder, "15-stats");
        CloseAllPopups();
        ShowSkins();
        yield return Shot(folder, "16-skins");
        CloseAllPopups();

        // Special kites, each on its first level, and the boosters.
        yield return LoadLevel(LevelGenerator.LockFrom); // first time: the Lock and key card
        yield return Shot(folder, "16b-lock-card");
        CloseAllPopups();
        yield return Shot(folder, "16c-lock-level");
        for (int k = 0; k < 20; k++)
            if (board.IsLockedKite(k)) { board.Tap(k); break; }
        yield return Shot(folder, "16d-locked-tap");
        for (int m = 0; m < 20 && board.HasLockedKites && board.State == TangleBoard.GameState.Playing; m++) yield return Moves(1);
        yield return Shot(folder, "16e-unlocked");
        yield return Play(LevelGenerator.IceFrom);
        yield return Shot(folder, "17-ice");
        yield return Play(LevelGenerator.HiddenFrom);
        yield return Shot(folder, "18-hidden");
        yield return Play(LevelGenerator.TwinFrom);
        yield return Shot(folder, "19-double-string");
        yield return Play(LevelGenerator.WindFrom);
        yield return Shot(folder, "20-wind");
        for (int m = 0; m < 20 && !board.Windy && board.State == TangleBoard.GameState.Playing; m++) yield return Moves(1);
        yield return Shot(folder, "21-wind-turned");
        OnBooster(Progress.Booster.Undo);
        yield return Shot(folder, "22-undo");
        OnBooster(Progress.Booster.Cut);
        yield return Shot(folder, "23-cut-mode");
        board.CutMode = false;
        OnBonusSlotTapped();
        yield return Shot(folder, "24-offer");
        CloseAllPopups();
        Purchases.BuyRemoveAds(); // no store on desktop: granted at once
        OpenPopup(shop);
        yield return Shot(folder, "25-shop-noads");
        CloseAllPopups();
        OnBonusSlotTapped();
        yield return Shot(folder, "26-offer-noads");
        CloseAllPopups();

        Debug.Log("[UiTour] done");
        Application.Quit();
    }
}
