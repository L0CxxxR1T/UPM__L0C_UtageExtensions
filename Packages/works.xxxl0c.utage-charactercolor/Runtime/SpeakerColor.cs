using UnityEngine;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    internal enum SpeakerKind
    {
        /// <summary>地の文など、話者がいない</summary>
        None,

        /// <summary>話者はいるが、固有カラーが決まっていない</summary>
        Uncolored,

        /// <summary>話者の固有カラーが決まっている</summary>
        Colored,
    }

    /// <summary>
    /// 話者の状態と固有カラー。Color は Kind が Colored のときだけ意味を持つ
    /// </summary>
    internal readonly struct SpeakerColor
    {
        public static SpeakerColor None => new SpeakerColor(SpeakerKind.None, default);
        public static SpeakerColor Uncolored => new SpeakerColor(SpeakerKind.Uncolored, default);

        public readonly SpeakerKind Kind;
        public readonly Color Color;

        SpeakerColor(SpeakerKind kind, Color color)
        {
            Kind = kind;
            Color = color;
        }

        public static SpeakerColor Colored(Color color)
        {
            return new SpeakerColor(SpeakerKind.Colored, color);
        }
    }
}
