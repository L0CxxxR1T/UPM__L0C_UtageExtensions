using System;
using UnityEngine;
using Utage;
using Object = UnityEngine.Object;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    /// <summary>
    /// 話者と固有カラーを追いかけ、ページやウィンドウが変わるたびに通知する
    /// messageWindow を渡すと、そのウィンドウに表示された話者だけを追う
    /// </summary>
    internal sealed class SpeakerColorTracker : IDisposable
    {
        const string LOG_PREFIX = "[UtageCharacterColor] ";

        readonly AdvEngine _engine;
        readonly AdvMessageWindowManager _windowManager;
        readonly CharacterColorSource _source;
        readonly GameObject _messageWindow;
        readonly Action<SpeakerColor> _onChanged;
        readonly Object _logContext;

        string _appliedLabel = "";

        public SpeakerColorTracker(AdvEngine engine, string columnName, GameObject messageWindow, Action<SpeakerColor> onChanged, Object logContext)
        {
            _engine = engine;
            _windowManager = engine.MessageWindowManager;
            _source = new CharacterColorSource(engine, columnName);
            _messageWindow = messageWindow;
            _onChanged = onChanged;
            _logContext = logContext;

            _engine.OnPageTextChange.AddListener(OnPageTextChange);
            _windowManager.OnChangeActiveWindows.AddListener(OnChangeActiveWindows);
            _windowManager.OnReset.AddListener(OnResetWindows);
        }

        public void Dispose()
        {
            _engine.OnPageTextChange.RemoveListener(OnPageTextChange);
            _windowManager.OnChangeActiveWindows.RemoveListener(OnChangeActiveWindows);
            _windowManager.OnReset.RemoveListener(OnResetWindows);
        }

        /// <summary>
        /// 現在の状態から色を決めて通知する。途中から有効になったコンポーネントの初期化に使う
        /// </summary>
        public void Refresh()
        {
            // CurrentWindow が null の間は宴が起動前で、どのウィンドウにも話者はいない
            if (_windowManager.CurrentWindow == null)
            {
                ApplySpeaker("", "");
            }
            else if (IsTargetWindowCurrent())
            {
                ApplyPageSpeaker();
            }
            else
            {
                ApplySpeaker(FindTargetWindowLabel(), "");
            }
        }

        void OnPageTextChange(AdvEngine engine)
        {
            if (IsTargetWindowCurrent())
            {
                ApplyPageSpeaker();
            }
        }

        // ロード時は各ウィンドウの話者がキャラ名だけ復元され、その後にこのイベントが来る
        void OnChangeActiveWindows(AdvMessageWindowManager manager)
        {
            if (_messageWindow == null)
            {
                return;
            }
            string label = FindTargetWindowLabel();
            if (!string.Equals(label, _appliedLabel, StringComparison.Ordinal))
            {
                ApplySpeaker(label, "");
            }
        }

        void OnResetWindows(AdvMessageWindowManager manager)
        {
            ApplySpeaker("", "");
        }

        bool IsTargetWindowCurrent()
        {
            if (_messageWindow == null)
            {
                return true;
            }
            AdvMessageWindow current = _windowManager.CurrentWindow;
            return current != null && string.Equals(current.Name, _messageWindow.name, StringComparison.Ordinal);
        }

        // ウィンドウは非アクティブになると宴側で話者がクリアされるので、ここでは区別しない
        string FindTargetWindowLabel()
        {
            if (!_windowManager.AllWindows.TryGetValue(_messageWindow.name, out AdvMessageWindow window))
            {
                Debug.LogError(LOG_PREFIX + $"メッセージウィンドウ「{_messageWindow.name}」が宴に登録されていません。Message Windowには宴のメッセージウィンドウのGameObjectを指定してください。", _logContext);
                return "";
            }
            return window.CharacterLabel;
        }

        void ApplyPageSpeaker()
        {
            // CharacterInfo が null なのは地の文のページ
            AdvCharacterInfo info = _engine.Page.CharacterInfo;
            if (info == null)
            {
                ApplySpeaker("", "");
            }
            else
            {
                ApplySpeaker(info.Label, info.Pattern);
            }
        }

        void ApplySpeaker(string characterLabel, string pattern)
        {
            _appliedLabel = characterLabel;
            if (string.IsNullOrEmpty(characterLabel))
            {
                _onChanged(SpeakerColor.None);
            }
            else if (_source.TryGetColor(characterLabel, pattern, out Color color))
            {
                _onChanged(SpeakerColor.Colored(color));
            }
            else
            {
                _onChanged(SpeakerColor.Uncolored);
            }
        }
    }
}
