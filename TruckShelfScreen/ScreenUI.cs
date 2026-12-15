using System.Collections;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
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

        private TextMeshProUGUI _text;
        private Transform[] _buttons;
        private Vector3[] _baseWorld;
        private float[] _aimRadius;
        private AudioSource _press;
        private AudioSource _release;
        private Camera _cam;

        internal const int ButtonPages = 3;
        private const int DefaultPage = -1;
        private const float LiveRefresh = 0.25f;
        private int _page = DefaultPage;

        private float _liveTimer;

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
        private static ScreenUI _instance;

        internal const byte PageSetCode = 167;
        internal const byte TextSetCode = 168;

        private static int _lastTextPage = int.MinValue;
        private static string _lastText;

        private int _aim = -1;
        private bool _pressing;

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
            ui._text = screen.GetComponentInChildren<TextMeshProUGUI>(true);

            var sfxPress = screen.transform.Find("SfxPress");
            var sfxRelease = screen.transform.Find("SfxRelease");
            ui._press = sfxPress?.GetComponent<AudioSource>();
            ui._release = sfxRelease?.GetComponent<AudioSource>();

            var list = new List<Transform>();
            foreach (var n in new[] { "柱体", "柱体.001", "柱体.002" })
            {
                var t = screen.transform.Find(n);
                if (t != null) list.Add(t);
                else Main.BugLog("Button not found under screen: " + n);
            }

            ui._buttons = [.. list];
            ui._baseWorld = new Vector3[ui._buttons.Length];
            ui._aimRadius = new float[ui._buttons.Length];

            for (int i = 0; i < ui._buttons.Length; i++)
            {
                ui._baseWorld[i] = ui._buttons[i].position;

                var rend = ui._buttons[i].GetComponent<Renderer>();
                if (rend != null)
                {
                    var b = rend.bounds;
                    var e = new[] { b.extents.x, b.extents.y, b.extents.z };
                    System.Array.Sort(e);
                    ui._aimRadius[i] = e[1] * AimPadding;
                }
                else
                {
                    ui._aimRadius[i] = 0.2f * AimPadding;
                }
            }

            _instance = ui;
            ui.ApplyFont();
            ui.Refresh();
            return ui;
        }

        private void ApplyFont()
        {
            if (_text == null) return;
            _text.enableAutoSizing = false;
            _text.fontSize = Main.ScreenFontSize.Value;
            Utils.InitGameFont();
            if (Utils.gameFont == null) return;
            _text.font = Utils.gameFont;
            _text.fontSharedMaterial = Utils.gameFont.material;
        }

        internal static void ApplyFontSize()
        {
            if (_instance == null || _instance._text == null) return;
            _instance._text.fontSize = Main.ScreenFontSize.Value;
        }

        internal static void ApplyFontAsset()
        {
            if (_instance == null) return;
            _instance.ApplyFont();
        }

        private void Update()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;

            _aim = AimIndex(_cam);
            UpdateAimIndicator();

            if (Valid(_page) && Slots[Slot(_page)].Provider != null)
            {
                _liveTimer += Time.deltaTime;
                if (_liveTimer >= LiveRefresh)
                {
                    _liveTimer = 0f;
                    Refresh();
                }
            }

            if (!InputManager.instance.KeyDown(InputKey.Interact) && !InputManager.instance.KeyDown(InputKey.Grab)) return;
            if (_aim < 0 || _pressing) return;

            int next = (_page == _aim) ? DefaultPage : _aim;
            ShowPage(next);
            SyncPage(next);
            StartCoroutine(PressCo(_aim, _cam));
        }

        private void UpdateAimIndicator()
        {
            if (_aim < 0) return;
            if (PhysGrabber.instance.grabbed) return;

            Aim.instance.SetState(_pressing ? Aim.State.Grab : Aim.State.Grabbable);
        }

        private int AimIndex(Camera cam)
        {
            Vector3 camPos = cam.transform.position;
            Vector3 fwd = cam.transform.forward;

            int best = -1;
            float bestPerp = float.MaxValue;

            for (int i = 0; i < _buttons.Length; i++)
            {
                if (_buttons[i] == null) continue;

                Vector3 to = _baseWorld[i] - camPos;
                float along = Vector3.Dot(to, fwd);
                if (along <= 0.1f || along > MaxDistance) continue;

                Vector3 perp = to - fwd * along;
                float perpDist = perp.magnitude;
                if (perpDist > _aimRadius[i]) continue;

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
            var t = _buttons[index];
            if (t == null) yield break;

            _pressing = true;
            Vector3 dir = cam.transform.forward;
            Vector3 home = _baseWorld[index];

            _press?.Play();

            for (float e = 0f; e < PressTime; e += Time.deltaTime)
            {
                t.position = home - dir * (PressDepth * (e / PressTime));
                yield return null;
            }

            t.position = home - dir * PressDepth;
            _release?.Play();

            for (float e = 0f; e < PressTime; e += Time.deltaTime)
            {
                t.position = home - dir * (PressDepth * (1f - e / PressTime));
                yield return null;
            }

            t.position = home;
            _pressing = false;
        }

        internal void SetText(string text)
        {
            if (_text == null || _text.text == text) return;
            _text.text = text;
        }

        private void Refresh()
        {
            var s = Slots[Slot(_page)];
            //被主机接管的页只显示下发内容
            if (!s.Remote && s.Provider != null) s.Cached = s.Provider();

            string text = s.Cached ?? string.Empty;
            SetText(text);

            if (s.Synced) SendText(_page, text);
        }

        //纯文本
        internal static void SetPageText(int page, string text, bool sync = false)
        {
            if (!TryWrite(page, out var s)) return;

            s.Provider = null;
            s.Synced = sync;
            bool changed = s.Cached != text;
            s.Cached = text;
            if (changed || sync) _instance?.RefreshIfShowing(page);
        }

        //委托
        internal static void SetPageProvider(int page, System.Func<string> provider, bool sync = false)
        {
            if (!TryWrite(page, out var s)) return;

            s.Provider = provider;
            s.Synced = sync;
            s.Cached = null;
            _instance?.RefreshIfShowing(page);
        }

        internal static string GetPageText(int page)
            => Valid(page) ? Slots[Slot(page)].Cached : null;

        internal static void ClearPage(int page, bool sync = false)
        {
            if (!TryWrite(page, out var s)) return;

            s.Provider = null;
            s.Synced = sync;
            s.Cached = null;
            _instance?.RefreshIfShowing(page);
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
            _lastTextPage = int.MinValue;
            _lastText = null;
            _instance?.RefreshIfShowing(page);

            if (SemiFunc.IsMasterClientOrSingleplayer() && SemiFunc.IsMultiplayer())
                SendText(page, null);
        }

        //切页
        internal static bool ShowPage(int page, bool sync = false)
        {
            if (_instance == null || !Valid(page)) return false;
            _instance._page = page;
            _instance._liveTimer = 0f;
            _instance.Refresh();
            if (sync) SyncPage(page);
            return true;
        }

        private void RefreshIfShowing(int page)
        {
            if (_page == page) Refresh();
        }

        //同步
        private static void SyncPage(int page)
        {
            if (!SemiFunc.IsMultiplayer()) return;

            if (SemiFunc.IsMasterClientOrSingleplayer()) SendPage(page, ReceiverGroup.Others);
            else SendPage(page, ReceiverGroup.MasterClient);
        }

        private static void SendPage(int page, ReceiverGroup to)
        {
            if (!PhotonNetwork.InRoom) return;
            PhotonNetwork.RaiseEvent(PageSetCode, page,
                new RaiseEventOptions { Receivers = to }, SendOptions.SendReliable);
        }

        //收取页码
        internal static void OnPageSet(object data)
        {
            if (data is not int page || !Valid(page))
            {
                WarnForeign(PageSetCode, data);
                return;
            }

            ShowPage(page);

            //主机分发
            if (SemiFunc.IsMasterClientOrSingleplayer()) SendPage(page, ReceiverGroup.Others);
        }

        //解包失败
        private static void WarnForeign(byte code, object data)
        {
            Main.Log.LogError($"[Net] code {code} carries a foreign packet: {data ?? "null"} ({data?.GetType().Name ?? "null"})");
        }

        //主机下发当前页文字null表示交还该页
        private static void SendText(int page, string text)
        {
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!SemiFunc.IsMultiplayer() || !PhotonNetwork.InRoom) return;
            if (_lastTextPage == page && _lastText == text) return;

            _lastTextPage = page;
            _lastText = text;
            PhotonNetwork.RaiseEvent(TextSetCode, new object[] { page, text },
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }

        //收取主机下发的文字包
        internal static void OnTextSet(object data)
        {
            if (data is not object[] pack || pack.Length < 2)
            {
                WarnForeign(TextSetCode, data);
                return;
            }

            if (pack[0] is not int page || !Valid(page))
            {
                WarnForeign(TextSetCode, pack[0]);
                return;
            }

            var s = Slots[Slot(page)];

            //主机交还
            if (pack[1] is not string text)
            {
                s.Remote = false;
                s.Synced = false;
                s.Cached = null;
                _instance?.RefreshIfShowing(page);
                return;
            }

            s.Remote = true;
            if (s.Cached == text) return;
            s.Cached = text;
            _instance?.RefreshIfShowing(page);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}