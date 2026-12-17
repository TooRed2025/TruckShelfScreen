using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using RepoNetcodeMini;
using TMPro;
using UnityEngine;

namespace TruckShelfScreen
{
    public class ScreenUI : MonoBehaviour
    {
        private sealed class PageSlot
        {
            public System.Func<string> Provider;
            public string Cached;
            public bool Synced;
            public bool Remote;
        }

        private TextMeshProUGUI label;
        private Transform[] buttonObjs;
        private Vector3[] homePositions;
        private float[] aimRadii;
        private AudioSource pressSfx;
        private AudioSource releaseSfx;
        private Camera camera;

        internal const int ButtonPages = 3;
        private const int DefaultPage = -1;
        private const float LiveRefresh = 0.25f;
        private int currentPage = DefaultPage;

        private float liveTimer;

        private static readonly PageSlot[] Slots =
        [
            new PageSlot { Provider = () => "I asked an atom: \"Are you okay?\"\n" +
                                            "\"I'm fine. Just a little unstable.\"\n" +
                                            "So should I trust it? \"Nope.\"\n" +
                                            "It makes up everything." },
            new PageSlot { Provider = () => "Page 1" },
            new PageSlot { Provider = () => "Page 2" },
            new PageSlot { Provider = () => "Page 3" },
        ];
        private static ScreenUI instance;

        private static int lastTextPage = int.MinValue;
        private static string lastText;

        private int aimed = -1;
        private bool pressing;

        private const float MaxDistance = 3f;
        private const float AimPadding = 1.15f;
        private const float PressDepth = 0.012f;
        private const float PressTime = 0.1f;


        private static int Slot(int page) => page + 1;
        private static bool Valid(int page) => page >= DefaultPage && page < ButtonPages;

        //检查页码，顺便挡住主机接管后的本地写入
        private static bool TryWrite(int page, out PageSlot slot)
        {
            slot = null;
            if (!Valid(page)) return false;

            slot = Slots[Slot(page)];
            return !slot.Remote;
        }

        internal static ScreenUI Bind(GameObject screen)
        {
            var ui = screen.AddComponent<ScreenUI>();
            ui.label = screen.GetComponentInChildren<TextMeshProUGUI>(true);

            var sfxPress = screen.transform.Find("SfxPress");
            var sfxRelease = screen.transform.Find("SfxRelease");
            ui.pressSfx = sfxPress?.GetComponent<AudioSource>();
            ui.releaseSfx = sfxRelease?.GetComponent<AudioSource>();

            var list = new List<Transform>();
            foreach (var n in new[] { "柱体", "柱体.001", "柱体.002" })
            {
                var t = screen.transform.Find(n);
                if (t != null) list.Add(t);
                else Main.BugLog("Button not found under screen: " + n);
            }

            ui.buttonObjs = [.. list];
            ui.homePositions = new Vector3[ui.buttonObjs.Length];
            ui.aimRadii = new float[ui.buttonObjs.Length];

            for (int i = 0; i < ui.buttonObjs.Length; i++)
            {
                ui.homePositions[i] = ui.buttonObjs[i].position;

                var rend = ui.buttonObjs[i].GetComponent<Renderer>();
                if (rend != null)
                {
                    var b = rend.bounds;
                    var e = new[] { b.extents.x, b.extents.y, b.extents.z };
                    System.Array.Sort(e);
                    ui.aimRadii[i] = e[1] * AimPadding;
                }
                else
                {
                    ui.aimRadii[i] = 0.2f * AimPadding;
                }
            }

            instance = ui;
            ui.ApplyFont();
            ui.Refresh();
            return ui;
        }

        private void ApplyFont()
        {
            if (label == null) return;
            label.enableAutoSizing = false;
            label.fontSize = Main.ScreenFontSize.Value;
            Utils.InitGameFont();
            if (Utils.gameFont == null) return;
            label.font = Utils.gameFont;
            label.fontSharedMaterial = Utils.gameFont.material;
        }

        internal static void ApplyFontSize()
        {
            if (instance == null || instance.label == null) return;
            instance.label.fontSize = Main.ScreenFontSize.Value;
        }

        internal static void ApplyFontAsset()
        {
            if (instance == null) return;
            instance.ApplyFont();
        }

        private void Update()
        {
            //if (Input.GetKeyDown(KeyCode.F8)) TestBroadcast();

            if (camera == null) camera = Camera.main;
            if (camera == null) return;

            aimed = AimIndex(camera);
            UpdateAimIndicator();

            if (Valid(currentPage) && Slots[Slot(currentPage)].Provider != null)
            {
                liveTimer += Time.deltaTime;
                if (liveTimer >= LiveRefresh)
                {
                    liveTimer = 0f;
                    Refresh();
                }
            }

            if (!InputManager.instance.KeyDown(InputKey.Interact) && !InputManager.instance.KeyDown(InputKey.Grab)) return;
            if (aimed < 0 || pressing) return;

            int next = (currentPage == aimed) ? DefaultPage : aimed;
            ShowPage(next);
            SyncPage(next);
            StartCoroutine(PressCo(aimed, camera));
        }

        private void UpdateAimIndicator()
        {
            if (aimed < 0) return;
            if (PhysGrabber.instance.grabbed) return;

            Aim.instance.SetState(pressing ? Aim.State.Grab : Aim.State.Grabbable);
        }

        private int AimIndex(Camera cam)
        {
            Vector3 camPos = cam.transform.position;
            Vector3 fwd = cam.transform.forward;

            int best = -1;
            float bestPerp = float.MaxValue;

            for (int i = 0; i < buttonObjs.Length; i++)
            {
                if (buttonObjs[i] == null) continue;

                Vector3 to = homePositions[i] - camPos;
                float along = Vector3.Dot(to, fwd);
                if (along <= 0.1f || along > MaxDistance) continue;

                Vector3 perp = to - fwd * along;
                float perpDist = perp.magnitude;
                if (perpDist > aimRadii[i]) continue;

                if (perpDist < bestPerp)
                {
                    bestPerp = perpDist;
                    best = i;
                }
            }
            return best;
        }

        private IEnumerator PressCo(int index, Camera cam)
        {
            var t = buttonObjs[index];
            if (t == null) yield break;

            pressing = true;
            Vector3 dir = cam.transform.forward;
            Vector3 home = homePositions[index];

            pressSfx?.Play();

            for (float e = 0f; e < PressTime; e += Time.deltaTime)
            {
                t.position = home - dir * (PressDepth * (e / PressTime));
                yield return null;
            }

            t.position = home - dir * PressDepth;
            releaseSfx?.Play();

            for (float e = 0f; e < PressTime; e += Time.deltaTime)
            {
                t.position = home - dir * (PressDepth * (1f - e / PressTime));
                yield return null;
            }

            t.position = home;
            pressing = false;
        }

        internal void SetText(string text)
        {
            if (label == null || label.text == text) return;
            label.text = text;
        }

        private void Refresh()
        {
            var s = Slots[Slot(currentPage)];
            //被主机接管的页只显示下发内容
            if (!s.Remote && s.Provider != null) s.Cached = s.Provider();

            string text = s.Cached ?? string.Empty;
            SetText(text);

            if (s.Synced) SendText(currentPage, text);
        }

        //纯文本
        internal static void SetPageText(int page, string text, bool sync = false)
        {
            if (!TryWrite(page, out var s)) return;

            s.Provider = null;
            s.Synced = sync;
            bool changed = s.Cached != text;
            s.Cached = text;
            if (changed || sync) instance?.RefreshIfShowing(page);
        }

        //委托
        internal static void SetPageProvider(int page, System.Func<string> provider, bool sync = false)
        {
            if (!TryWrite(page, out var s)) return;

            s.Provider = provider;
            s.Synced = sync;
            s.Cached = null;
            instance?.RefreshIfShowing(page);
        }

        internal static string GetPageText(int page)
            => Valid(page) ? Slots[Slot(page)].Cached : null;

        internal static void ClearPage(int page, bool sync = false)
        {
            if (!TryWrite(page, out var s)) return;

            s.Provider = null;
            s.Synced = sync;
            s.Cached = null;
            instance?.RefreshIfShowing(page);
        }

        //主机交还某页
        internal static void ReleasePage(int page)
        {
            if (!Valid(page)) return;
            var s = Slots[Slot(page)];

            s.Remote = false;
            s.Synced = false;
            s.Provider = null;
            s.Cached = null;
            lastTextPage = int.MinValue;
            lastText = null;
            instance?.RefreshIfShowing(page);

            if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.IsMultiplayer())
                SendText(page, null);
        }

        //切页
        internal static bool ShowPage(int page, bool sync = false)
        {
            if (instance == null || !Valid(page)) return false;
            instance.currentPage = page;
            instance.liveTimer = 0f;
            instance.Refresh();
            if (sync) SyncPage(page);
            return true;
        }

        private void RefreshIfShowing(int page)
        {
            if (currentPage == page) Refresh();
        }

        //同步
        private static void SyncPage(int page)
        {
            if (!SemiFunc.IsMultiplayer()) return;

            if (SemiFunc.IsMasterClientOrSingleplayer()) SendPage(page, ReceiverGroup.Others);
            else SendPage(page, ReceiverGroup.MasterClient);
        }

        private static void SendPage(int page, ReceiverGroup receivers)
        {
            if (!SemiFunc.IsMultiplayer()) return;

            SendRaw("PageSet", page, receivers);
        }

        //按事件名取码并发出去
        private static bool SendRaw(string eventName, object payload, ReceiverGroup receivers)
        {
            byte code = Main.Net.CodeOf(eventName);
            if (code == 0) return false;

            PhotonNetwork.RaiseEvent(
                code,
                payload,
                new RaiseEventOptions { Receivers = receivers },
                SendOptions.SendReliable);
            return true;
        }

        //收取页码
        internal static void OnPageSet(object data)
        {
            if (data is not int page || !Valid(page))
            {
                WarnPayload("PageSet", data);
                return;
            }

            ShowPage(page);

            //主机分发
            if (SemiFunc.IsMasterClientOrSingleplayer()) SendPage(page, ReceiverGroup.Others);
        }

        //解包失败
        private static void WarnPayload(string eventName, object data)
        {
            Main.Log.LogError($"[Net] {eventName} carries a malformed payload: {data ?? "null"} ({data?.GetType().Name ?? "null"})");
        }

        //主机下发当前页文字.null表示交还该页
        private static void SendText(int page, string text)
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!SemiFunc.IsMultiplayer()) return;
            if (lastTextPage == page && lastText == text) return;

            lastTextPage = page;
            lastText = text;
            SendRaw("TextSet", new object[] { page, text }, ReceiverGroup.Others);
        }

        //收取主机下发的文字包
        internal static void OnTextSet(object data)
        {
            if (data is not object[] pack || pack.Length < 2)
            {
                WarnPayload("TextSet", data);
                return;
            }

            if (pack[0] is not int page || !Valid(page))
            {
                WarnPayload("TextSet", pack[0]);
                return;
            }

            var s = Slots[Slot(page)];

            //主机交还
            if (pack[1] is not string text)
            {
                s.Remote = false;
                s.Synced = false;
                s.Cached = null;
                instance?.RefreshIfShowing(page);
                return;
            }

            s.Remote = true;
            if (s.Cached == text) return;
            s.Cached = text;
            instance?.RefreshIfShowing(page);
        }

        /*/测试用：F8 直接广播切页和文本，自己不先写本地，靠回包更新
        private static void TestBroadcast()
        {
            const int page = 0;
            const string text = "F8 test text";

            Main.Log.LogInfo($"[F8] ready={Netcode.IsReady} pageCode={Main.Net.CodeOf("PageSet")} textCode={Main.Net.CodeOf("TextSet")}");

            if (!SemiFunc.IsMultiplayer())
            {
                //一个人时没法广播，直接走一遍本地接收逻辑方便看效果
                Main.Log.LogWarning("[F8] not in a multiplayer room with another player, running receive path locally instead");
                OnPageSet(page);
                OnTextSet(new object[] { page, text });
                return;
            }

            SendRaw("PageSet", page, ReceiverGroup.All);
            SendRaw("TextSet", new object[] { page, text }, ReceiverGroup.All);
        }*/

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}