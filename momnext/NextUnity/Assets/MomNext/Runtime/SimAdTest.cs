#if MOM_TEST_ADS
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MomNext
{
    /// iOS Simulator ad test only (IosBuild.BuildXcodeSimTest sets MOM_TEST_ADS; the App Store build refuses it): plays the
    /// game by itself so every ad format gets its chance, with Google's public test units, while the workflow takes
    /// screenshots and reads the log. The menu with its banner and the app-open ad, an endless run on the autopilot that
    /// gets caught, the revive offer taken with a rewarded ad, the result screen with its native card, the bonus rewarded
    /// interstitial on leaving it, then a second run whose result screen leads to the interstitial. Every step logs
    /// "[simtest] ..." (the native side logs "[MomAds] ..."). The native side closes each full-screen test ad by itself
    /// after a while, since nobody taps in the simulator.
    public sealed class SimAdTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<SimAdTest>()) return;
            var go = new GameObject("SimAdTest"); DontDestroyOnLoad(go);
            go.AddComponent<SimAdTest>();
        }

        static void Log(string s) => Debug.Log("[simtest] t=" + Time.realtimeSinceStartup.ToString("0.0") + " " + s);

        static HaraGame Game() => FindFirstObjectByType<HaraGame>();

        static IEnumerator Until(Func<bool> ok, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                bool done = false; try { done = ok(); } catch { }
                if (done) yield break;
                yield return null;
            }
        }

        static bool OnMenu()
        {
            var g = Game();
            return g && g.MenuOnMenu && g.MenuForCapture && !g.MenuForCapture.AnyOpen;
        }

        static string State() =>
            $"rewardedReady={Monetize.RewardedReady} riReady={Monetize.RewardedInterReady} noAds={Monetize.NoAds} appOpens={Monetize.SimAppOpensShown}";

        IEnumerator Start()
        {
            Log("start " + State());
            yield return Until(OnMenu, 90f);
            Log("menu " + (OnMenu() ? "up" : "not up") + " " + State());

            // the app-open ad: the menu asks once at a cold start, usually before the ad has loaded; ask again until it showed
            float t0 = Time.realtimeSinceStartup;
            while (Monetize.SimAppOpensShown == 0 && Time.realtimeSinceStartup - t0 < 60f)
            {
                if (OnMenu()) Monetize.TryAppOpen(true, 0);
                yield return new WaitForSecondsRealtime(2f);
            }
            Log("app open " + (Monetize.SimAppOpensShown > 0 ? "shown" : "never shown") + " " + State());
            yield return new WaitForSecondsRealtime(10f);   // the menu with its banner
            Log("menu banner window over " + State());

            yield return Run(1, true);
            yield return Until(OnMenu, 120f);
            Log("back on the menu " + State());
            yield return new WaitForSecondsRealtime(8f);
            yield return Run(2, false);
            yield return Until(OnMenu, 120f);
            Log("back on the menu " + State());
            yield return new WaitForSecondsRealtime(15f);
            Log("done " + State());
        }

        IEnumerator Run(int n, bool takeRevive)
        {
            yield return Until(OnMenu, 30f);
            var g = Game();
            if (!g) { Log("run " + n + ": no game"); yield break; }
            g.Pilot = new Autopilot(); g.BeginEndlessForCapture();
            Log("run " + n + " started " + State());
            yield return new WaitForSecondsRealtime(14f);   // past ReviveRules.MinRunSeconds, so the second chance is offered
            g = Game(); if (!g) yield break;
            g.Pilot = null;   // let go: the kid runs into things and Mom catches him
            Log("run " + n + ": autopilot off " + State());
            bool revived = false; ReviveView handled = null;
            float end = Time.realtimeSinceStartup + 150f;
            while (Time.realtimeSinceStartup < end)
            {
                g = Game(); if (!g) { yield return null; continue; }
                if (g.Hud && g.Hud.ResultPanel && g.Hud.ResultPanel.activeInHierarchy && !g.MenuInRun) break;
                var e = g.Endless;
                if (e != null && g.MenuInRun && e.Gap > .6f) e.Gap = .6f;
                var rv = FindFirstObjectByType<ReviveView>();
                if (rv && rv.isActiveAndEnabled)
                {
                    if (handled != rv)
                    {
                        handled = rv;
                        yield return new WaitForSecondsRealtime(.5f);
                        if (takeRevive && !revived && Monetize.RewardedReady)
                        {
                            revived = true; Log("run " + n + ": revive offer, taking the rewarded ad " + State());
                            rv.OnAd?.Invoke();
                        }
                        else { Log("run " + n + ": revive offer, no (" + State() + ")"); rv.OnNo?.Invoke(); }
                    }
                }
                else handled = null;
                yield return null;
            }
            Log("run " + n + " result screen " + State() + " lastRewardError=" + Monetize.LastRewardError);
            yield return new WaitForSecondsRealtime(10f);   // the score counts up, the native card comes in at the top
            g = Game();
            Button home = null;
            if (g && g.Hud && g.Hud.ResultPanel)
                foreach (var b in g.Hud.ResultPanel.GetComponentsInChildren<Button>())
                    if (b.transform.parent && b.transform.parent.name == "Home") { home = b; break; }
            Log("run " + n + ": leaving the result screen with " + (home ? "Home" : "no Home button") + " " + State());
            if (home) home.onClick.Invoke(); else if (g && g.MenuForCapture) AdGate.Then(g.MenuForCapture.Home);
        }
    }
}
#endif
