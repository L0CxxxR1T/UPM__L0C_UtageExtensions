using TMPro;
using UnityEngine;
using Utage;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    /// <summary>
    /// 話しているキャラの固有カラーを TextMeshPro の一部の文字の RGB に反映する。固有カラーのときのアルファは元の文字の値を保つ
    /// 地の文や色なしキャラのときは、既定色を使う設定ならアルファも含めて塗り、使わない設定なら元の文字色のまま表示する
    /// </summary>
    [AddComponentMenu("UtageCharacterColor/Speaker Color Text Range")]
    public sealed class SpeakerColorTextRange : MonoBehaviour
    {
        const string DEFAULT_COLUMN_NAME = "Color";
        const int VERTICES_PER_CHARACTER = 4;

        [SerializeField]
        AdvEngine _engine;

        [SerializeField]
        TMP_Text _text;

        [SerializeField]
        [Tooltip("固有カラーを書いたCharacterシートの列名です。")]
        string _columnName = DEFAULT_COLUMN_NAME;

        [SerializeField]
        [Tooltip("色を追いかけるメッセージウィンドウのGameObjectです。未設定なら、どのウィンドウに表示されても現在のページの話者を反映します。")]
        GameObject _messageWindow;

        [SerializeField]
        [Tooltip("固有カラーが決まっていないキャラのときに、Default Colorで塗ります。オフなら元の文字色のまま表示します。")]
        bool _useDefaultColor;

        [SerializeField]
        [Tooltip("固有カラーが決まっていないキャラのときに使う色です。アルファも反映します。Use Narration Colorがオフなら、地の文でもこの設定に従います。")]
        Color _defaultColor = Color.white;

        [SerializeField]
        [Tooltip("地の文のときに、Default Colorの設定の代わりにNarration Colorで塗ります。")]
        bool _useNarrationColor;

        [SerializeField]
        [Tooltip("地の文のときに使う色です。アルファも反映します。")]
        Color _narrationColor = Color.white;

        [SerializeField, UnityEngine.Min(0)]
        [Tooltip("色を変える最初の文字の位置です。0が1文字目で、リッチテキストのタグは数えません。")]
        int _startIndex;

        [SerializeField, UnityEngine.Min(0)]
        [Tooltip("色を変える文字数です。0なら末尾までです。")]
        int _length = 1;

        SpeakerColorTracker _tracker;
        bool _paints;
        Color _color;
        bool _rgbOnly;

        // 名前欄は話者がいないと非表示になることが多いため、非表示の間も話者を追えるよう購読は生存期間に合わせる
        void Awake()
        {
            _text.OnPreRenderText += OnPreRenderText;
            _tracker = new SpeakerColorTracker(_engine, _columnName, _messageWindow, OnSpeakerChanged, this);
            _tracker.Refresh();
        }

        void OnDestroy()
        {
            _tracker.Dispose();
            _text.OnPreRenderText -= OnPreRenderText;
        }

        void OnSpeakerChanged(SpeakerColor speaker)
        {
            bool paints = SpeakerColorRule.TrySelect(speaker, _useDefaultColor, _defaultColor, _useNarrationColor, _narrationColor, out Color color, out bool rgbOnly);
            if (paints == _paints && color == _color && rgbOnly == _rgbOnly)
            {
                return;
            }
            _paints = paints;
            _color = color;
            _rgbOnly = rgbOnly;
            // 頂点カラーはメッシュ生成のたびに作り直されるため、再生成させて OnPreRenderText で塗り直す
            _text.havePropertiesChanged = true;
        }

        // 宴の文字送りや既読色の変更でもメッシュが再生成されるので、そのたびにここで塗り直す
        void OnPreRenderText(TMP_TextInfo info)
        {
            if (!_paints)
            {
                return;
            }
            Color32 fill = _color;
            (int begin, int end) = TextColorRange.Clamp(_startIndex, _length, info.characterCount);
            for (int i = begin; i < end; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                // 空白は頂点を持たず、スプライトは文字色で塗ると見た目が変わるので対象外にする
                if (!character.isVisible || character.elementType != TMP_TextElementType.Character)
                {
                    continue;
                }
                Color32[] colors = info.meshInfo[character.materialReferenceIndex].colors32;
                for (int v = character.vertexIndex; v < character.vertexIndex + VERTICES_PER_CHARACTER; v++)
                {
                    colors[v] = _rgbOnly ? new Color32(fill.r, fill.g, fill.b, colors[v].a) : fill;
                }
            }
        }
    }
}
