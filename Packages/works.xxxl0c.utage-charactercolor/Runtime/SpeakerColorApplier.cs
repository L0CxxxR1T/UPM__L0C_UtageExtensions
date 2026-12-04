using System;
using UnityEngine;
using UnityEngine.UI;
using Utage;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    /// <summary>
    /// 話しているキャラのパターンの固有カラーを Graphic の RGB に反映する。アルファは Graphic 側の値を保つ
    /// Message Window を指定すると、そのウィンドウに表示された話者だけを反映する
    /// </summary>
    [AddComponentMenu("UtageCharacterColor/Speaker Color Applier")]
    public sealed class SpeakerColorApplier : MonoBehaviour
    {
        const string DEFAULT_COLUMN_NAME = "Color";
        const string LOG_PREFIX = "[UtageCharacterColor] ";

        [SerializeField]
        AdvEngine _engine;

        [SerializeField]
        Graphic _graphic;

        [SerializeField]
        [Tooltip("固有カラーを書いたCharacterシートの列名です。")]
        string _columnName = DEFAULT_COLUMN_NAME;

        [SerializeField]
        [Tooltip("地の文や、固有カラーが未設定のキャラのときに使う色です。")]
        Color _defaultColor = Color.white;

        [SerializeField]
        [Tooltip("色を追いかけるメッセージウィンドウのGameObjectです。未設定なら、どのウィンドウに表示されても現在のページの話者を反映します。")]
        GameObject _messageWindow;

        CharacterColorSource _source;
        AdvMessageWindowManager _windowManager;
        string _appliedLabel = "";

        // 名前欄は話者がいないと非表示になることが多いため、非表示の間も話者を追えるよう購読は生存期間に合わせる
        void Awake()
        {
            _source = new CharacterColorSource(_engine, _columnName);
            _windowManager = _engine.MessageWindowManager;
            _engine.OnPageTextChange.AddListener(OnPageTextChange);
            _windowManager.OnChangeActiveWindows.AddListener(OnChangeActiveWindows);
            _windowManager.OnReset.AddListener(OnResetWindows);
            ApplyInitial();
        }

        void OnDestroy()
        {
            _engine.OnPageTextChange.RemoveListener(OnPageTextChange);
            _windowManager.OnChangeActiveWindows.RemoveListener(OnChangeActiveWindows);
            _windowManager.OnReset.RemoveListener(OnResetWindows);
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

        void ApplyInitial()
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
                Debug.LogError(LOG_PREFIX + $"メッセージウィンドウ「{_messageWindow.name}」が宴に登録されていません。Message Windowには宴のメッセージウィンドウのGameObjectを指定してください。", this);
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
            Color color = _defaultColor;
            if (!string.IsNullOrEmpty(characterLabel) && _source.TryGetColor(characterLabel, pattern, out Color found))
            {
                color = found;
            }
            _appliedLabel = characterLabel;
            color.a = _graphic.color.a;
            _graphic.color = color;
        }
    }
}
