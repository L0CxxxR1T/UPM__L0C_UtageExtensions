using UnityEngine;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    internal static class TextColorRange
    {
        /// <summary>
        /// start から length 文字の範囲を count 文字に収めた [begin, end) を返す。length が 0 以下なら末尾まで
        /// </summary>
        public static (int begin, int end) Clamp(int start, int length, int count)
        {
            int begin = Mathf.Clamp(start, 0, count);
            int end = length <= 0 || length > count - begin ? count : begin + length;
            return (begin, end);
        }
    }
}
