using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace Brickmates
{
    /// <summary>
    /// In-game updates. At start (and when back on the title screen, at most every 10 minutes) the game reads
    /// hub/feed.json from the repo. If it names a higher versionCode, a panel offers "Update now" / "Later".
    /// "Update now" downloads the APK with Android's DownloadManager (progress shown) and opens the installer.
    /// Online play needs the newest version (both phones must run the same game rules).
    /// </summary>
    public partial class Game
    {
        const string FeedUrl = "https://raw.githubusercontent.com/polemarxos/Android-Brickmates/main/hub/feed.json";

        [System.Serializable] class Feed { public int versionCode; public string versionName; public string apk; }

        Feed upd;                 // newer version found, or null
        bool updShown, updLater;  // panel open / dismissed for this session
        float updCheckT = -999f;
        bool updBusy;             // a check is running
        long dlId = -1;           // DownloadManager id while downloading
        float dlFrac; string dlMsg;

        static int myCode = -1;
        static int MyVersionCode
        {
            get
            {
                if (myCode >= 0) return myCode;
                myCode = 0;
#if UNITY_ANDROID && !UNITY_EDITOR
                try
                {
                    using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                    using var pm = act.Call<AndroidJavaObject>("getPackageManager");
                    using var info = pm.Call<AndroidJavaObject>("getPackageInfo", act.Call<string>("getPackageName"), 0);
                    myCode = info.Get<int>("versionCode");
                }
                catch { myCode = 0; }
#endif
                return myCode;
            }
        }

        bool UpdVisible => upd != null && updShown && (screen == Scr.Title || screen == Scr.Online || dlId >= 0);

        /// <summary>True when a newer version is known: online play is closed until the update.</summary>
        bool Outdated => upd != null;

        void UpdateTick()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (shots || updBusy || dlId >= 0) return;
            if (screen != Scr.Title && Time.realtimeSinceStartup > 5f) return;
            if (Time.realtimeSinceStartup - updCheckT < 600f) return;
            updCheckT = Time.realtimeSinceStartup;
            StartCoroutine(CheckUpdate());
#endif
        }

        IEnumerator CheckUpdate()
        {
            updBusy = true;
            using (var rq = UnityWebRequest.Get(FeedUrl + "?t=" + System.DateTime.UtcNow.Ticks))
            {
                rq.timeout = 10;
                yield return rq.SendWebRequest();
                if (rq.result == UnityWebRequest.Result.Success)
                {
                    Feed f = null;
                    try { f = JsonUtility.FromJson<Feed>(rq.downloadHandler.text); } catch { }
                    int mine = MyVersionCode;
                    if (f != null && mine > 0 && f.versionCode > mine && !string.IsNullOrEmpty(f.apk))
                    {
                        upd = f;
                        if (!updLater) updShown = true;
                    }
                }
            }
            updBusy = false;
        }

        /// <summary>The update panel (over everything on the title / online screens).</summary>
        void DrawUpdate()
        {
            if (dlId >= 0) PollDownload();
            if (!UpdVisible) return;
            Box(new Rect(0, 0, VW, VH), new Color(0f, 0f, 0f, 0.6f), 0);
            var r = new Rect(70, VH * 0.5f - 300f, VW - 140, 600);
            Card(r, Panel, 40, 12f);
            Frame(r, Main, 5, 40);
            TxtS(new Rect(r.x, r.y + 40, r.width, 90), "Update available", 60, Main, TextAnchor.MiddleCenter, Head);
            string mine = Application.version;
            Txt(new Rect(r.x + 40, r.y + 150, r.width - 80, 60), "Brickmates " + upd.versionName + "  (you have " + mine + ")", 38, Lum(Panel) > 0.5f ? Ink : Color.white, TextAnchor.MiddleCenter, Body);
            if (dlId >= 0)
            {
                Txt(new Rect(r.x + 40, r.y + 240, r.width - 80, 60), dlMsg ?? "Downloading…", 36, th.dim, TextAnchor.MiddleCenter, Body);
                var bar = new Rect(r.x + 80, r.y + 330, r.width - 160, 36);
                Box(bar, A(Ink, 0.35f), 18);
                Box(new Rect(bar.x, bar.y, Mathf.Max(36f, bar.width * dlFrac), bar.height), Main, 18);
                if (Btn(new Rect(r.x + 160, r.y + 440, r.width - 320, 110), "HIDE", 2, 38)) { updShown = false; }
                return;
            }
            const string why = "Online play needs the newest version.";
            Txt(new Rect(r.x + 50, r.y + 225, r.width - 100, 100), why, Fit(why, Body, 36, r.width - 100), th.dim, TextAnchor.MiddleCenter, Body);
            if (Btn(new Rect(r.x + 60, r.y + 350, r.width - 120, 120), "UPDATE NOW", 0, 48)) StartDownload();
            if (Btn(new Rect(r.x + 160, r.y + 490, r.width - 320, 90), "LATER", 2, 34)) { updShown = false; updLater = true; }
        }

        void StartDownload()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                // remove an old download so the new file keeps its name
                using (var dir = act.Call<AndroidJavaObject>("getExternalFilesDir", "Download"))
                {
                    if (dir != null)
                    {
                        string path = dir.Call<string>("getAbsolutePath") + "/Brickmates-update.apk";
                        if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                    }
                }
                using var uriC = new AndroidJavaClass("android.net.Uri");
                using var uri = uriC.CallStatic<AndroidJavaObject>("parse", upd.apk);
                using var req = new AndroidJavaObject("android.app.DownloadManager$Request", uri);
                req.Call<AndroidJavaObject>("setTitle", "Brickmates " + upd.versionName);
                req.Call<AndroidJavaObject>("setMimeType", "application/vnd.android.package-archive");
                req.Call<AndroidJavaObject>("setNotificationVisibility", 1);
                req.Call<AndroidJavaObject>("setDestinationInExternalFilesDir", act, "Download", "Brickmates-update.apk");
                using var dm = act.Call<AndroidJavaObject>("getSystemService", "download");
                dlId = dm.Call<long>("enqueue", req);
                dlFrac = 0f; dlMsg = "Downloading…";
            }
            catch (System.Exception e)
            {
                Debug.Log("[Brickmates] update download failed: " + e.Message);
                Application.OpenURL(upd.apk);   // fall back to the browser
                updShown = false;
            }
#else
            Application.OpenURL(upd.apk);
#endif
        }

        float dlPollT;

        void PollDownload()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (Event.current.type != EventType.Repaint || Time.realtimeSinceStartup - dlPollT < 0.3f) return;
            dlPollT = Time.realtimeSinceStartup;
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var act = up.GetStatic<AndroidJavaObject>("currentActivity");
                using var dm = act.Call<AndroidJavaObject>("getSystemService", "download");
                using var q = new AndroidJavaObject("android.app.DownloadManager$Query");
                q.Call<AndroidJavaObject>("setFilterById", new long[] { dlId });
                using var c = dm.Call<AndroidJavaObject>("query", q);
                if (c == null || !c.Call<bool>("moveToFirst")) { dlId = -1; return; }
                int status = c.Call<int>("getInt", c.Call<int>("getColumnIndex", "status"));
                long got = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "bytes_so_far"));
                long total = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "total_size"));
                c.Call("close");
                if (total > 0) { dlFrac = Mathf.Clamp01((float)got / total); dlMsg = "Downloading… " + (got / 1048576f).ToString("0.0") + " / " + (total / 1048576f).ToString("0.0") + " MB"; }
                if (status == 8) // STATUS_SUCCESSFUL
                {
                    long id = dlId; dlId = -1; updShown = true;
                    using var apkUri = dm.Call<AndroidJavaObject>("getUriForDownloadedFile", id);
                    using var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
                    intent.Call<AndroidJavaObject>("setDataAndType", apkUri, "application/vnd.android.package-archive");
                    intent.Call<AndroidJavaObject>("addFlags", 0x10000000 | 0x00000001); // NEW_TASK | GRANT_READ_URI_PERMISSION
                    act.Call("startActivity", intent);
                }
                else if (status == 16) // STATUS_FAILED
                {
                    dlId = -1;
                    Note("The download failed. Opening it in the browser.");
                    Application.OpenURL(upd.apk);
                }
            }
            catch (System.Exception e)
            {
                Debug.Log("[Brickmates] update poll failed: " + e.Message);
                dlId = -1;
                Application.OpenURL(upd.apk);
            }
#endif
        }
    }
}
