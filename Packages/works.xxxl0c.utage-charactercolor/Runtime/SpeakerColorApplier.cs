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

        SpeakerColorTracker _tracker;

        // 名前欄は話者がいないと非表示になることが多いため、非表示の間も話者を追えるよう購読は生存期間に合わせる
        void Awake()
        {
            _tracker = new SpeakerColorTracker(_engine, _columnName, _messageWindow, OnColorChanged, this);
            _tracker.Refresh();
        }

        void OnDestroy()
        {
            _tracker.Dispose();
        }

        void OnColorChanged(Color? found)
        {
            Color color = found ?? _defaultColor;
            color.a = _graphic.color.a;
            _graphic.color = color;
        }
    }
}
