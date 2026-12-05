using UnityEngine;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    internal static class SpeakerColorRule
    {
        /// <summary>
        /// 話者の状態から反映する色を選ぶ。固有カラーは RGB だけ、既定色はアルファも含めて反映する（rgbOnly で返す）
        /// 地の文の色を使わないときは、地の文も色なしキャラと同じ扱いにする。反映する色が無ければ false
        /// </summary>
        public static bool TrySelect(
            SpeakerColor speaker,
            bool useDefaultColor, Color defaultColor,
            bool useNarrationColor, Color narrationColor,
            out Color color, out bool rgbOnly)
        {
            if (speaker.Kind == SpeakerKind.Colored)
            {
                color = speaker.Color;
                rgbOnly = true;
                return true;
            }
            rgbOnly = false;
            if (speaker.Kind == SpeakerKind.None && useNarrationColor)
            {
                color = narrationColor;
                return true;
            }
            color = defaultColor;
            return useDefaultColor;
        }
    }
}
