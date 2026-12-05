using UnityEngine;
using UnityEngine.UI;
using Utage;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    /// <summary>
    /// 話しているキャラのパターンの固有カラーを Graphic の RGB に反映する。固有カラーのときのアルファは起動時の Graphic の値を使う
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
        [Tooltip("固有カラーが決まっていないキャラのときに使う色です。アルファも反映します。Use Narration Colorがオフなら、地の文でもこの色を使います。")]
        Color _defaultColor = Color.white;

        [SerializeField]
        [Tooltip("地の文のときに、Default Colorの代わりにNarration Colorを使います。")]
        bool _useNarrationColor;

        [SerializeField]
        [Tooltip("地の文のときに使う色です。アルファも反映します。")]
        Color _narrationColor = Color.white;

        [SerializeField]
        [Tooltip("色を追いかけるメッセージウィンドウのGameObjectです。未設定なら、どのウィンドウに表示されても現在のページの話者を反映します。")]
        GameObject _messageWindow;

        SpeakerColorTracker _tracker;
        float _baseAlpha;

        // 名前欄は話者がいないと非表示になることが多いため、非表示の間も話者を追えるよう購読は生存期間に合わせる
        void Awake()
        {
            // 既定色でアルファを書き換えたあとも、固有カラーのときは元のアルファに戻せるよう覚えておく
            _baseAlpha = _graphic.color.a;
            _tracker = new SpeakerColorTracker(_engine, _columnName, _messageWindow, OnSpeakerChanged, this);
            _tracker.Refresh();
        }

        void OnDestroy()
        {
            _tracker.Dispose();
        }

        void OnSpeakerChanged(SpeakerColor speaker)
        {
            // 既定色を常に使うので、戻り値は常に true になる
            SpeakerColorRule.TrySelect(speaker, true, _defaultColor, _useNarrationColor, _narrationColor, out Color color, out bool rgbOnly);
            if (rgbOnly)
            {
                color.a = _baseAlpha;
            }
            _graphic.color = color;
        }
    }
}
