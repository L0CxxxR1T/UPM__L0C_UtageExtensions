using System.Collections.Generic;
using UnityEngine;
using Utage;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    /// <summary>
    /// Characterシートの1パターン分の入力。ColorText は色列のセルの文字列そのまま
    /// </summary>
    internal readonly struct CharacterColorEntry
    {
        public readonly string CharacterName;
        public readonly string Pattern;
        public readonly string ColorText;

        public CharacterColorEntry(string characterName, string pattern, string colorText)
        {
            CharacterName = characterName;
            Pattern = pattern;
            ColorText = colorText;
        }
    }

    /// <summary>
    /// キャラ名とパターン名から固有カラーを引く表
    /// 色が空欄のパターンは、同じキャラの直前のパターンの色を引き継ぐ
    /// </summary>
    internal sealed class CharacterColorTable
    {
        readonly Dictionary<(string, string), Color> _colors = new Dictionary<(string, string), Color>();

        // 宴はパターン省略時にキャラの最初のパターンを使うため、それに合わせる
        readonly Dictionary<string, string> _defaultPatterns = new Dictionary<string, string>();

        readonly List<int> _invalidEntryIndices = new List<int>();

        /// <summary>
        /// 色として解析できなかったエントリのインデックス。該当エントリは空欄と同じ扱いになる
        /// </summary>
        public IReadOnlyList<int> InvalidEntryIndices => _invalidEntryIndices;

        public CharacterColorTable(IReadOnlyList<CharacterColorEntry> entries)
        {
            Dictionary<string, Color> lastColors = new Dictionary<string, Color>();
            for (int i = 0; i < entries.Count; i++)
            {
                CharacterColorEntry entry = entries[i];
                _defaultPatterns.TryAdd(entry.CharacterName, entry.Pattern);

                if (!string.IsNullOrEmpty(entry.ColorText))
                {
                    Color parsed = default;
                    if (ColorUtil.TryParseColor(entry.ColorText, ref parsed))
                    {
                        lastColors[entry.CharacterName] = parsed;
                    }
                    else
                    {
                        _invalidEntryIndices.Add(i);
                    }
                }

                if (lastColors.TryGetValue(entry.CharacterName, out Color color))
                {
                    _colors[(entry.CharacterName, entry.Pattern)] = color;
                }
            }
        }

        /// <summary>
        /// pattern が空ならキャラの最初のパターンの色を返す。色が決まっていなければ false
        /// </summary>
        public bool TryGetColor(string characterName, string pattern, out Color color)
        {
            if (string.IsNullOrEmpty(pattern) && !_defaultPatterns.TryGetValue(characterName, out pattern))
            {
                color = default;
                return false;
            }
            return _colors.TryGetValue((characterName, pattern), out color);
        }
    }
}
