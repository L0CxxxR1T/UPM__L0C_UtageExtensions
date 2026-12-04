using System.Collections.Generic;
using UnityEngine;
using Utage;

namespace XXXL0C.UtagePlugins.CharacterColor
{
    /// <summary>
    /// 宴のCharacterシートの指定列から固有カラーを引く
    /// </summary>
    internal sealed class CharacterColorSource
    {
        const string LOG_PREFIX = "[UtageCharacterColor] ";

        readonly AdvEngine _engine;
        readonly AdvCharacterSetting _setting;
        readonly string _columnName;

        CharacterColorTable _table;
        int _builtCount = -1;
        AdvCharacterSettingData _builtLast;

        public CharacterColorSource(AdvEngine engine, string columnName)
        {
            _engine = engine;
            _setting = engine.DataManager.SettingDataManager.CharacterSetting;
            _columnName = columnName;
        }

        /// <summary>
        /// キャラ名とパターン名に対応する固有カラーを返す。pattern が空なら表示中のパターンを使う。色が決まっていなければ false
        /// </summary>
        public bool TryGetColor(string characterLabel, string pattern, out Color color)
        {
            RebuildIfChanged();
            return _table.TryGetColor(characterLabel, ResolvePattern(characterLabel, pattern), out color);
        }

        // パターン省略のセリフでは、宴は表示中のキャラを描き直さず元のパターンのまま残すため、表示中のパターンを使う
        string ResolvePattern(string characterLabel, string pattern)
        {
            if (!string.IsNullOrEmpty(pattern))
            {
                return pattern;
            }
            AdvGraphicObject shown = _engine.GraphicManager.CharacterManager.FindObject(characterLabel);
            if (shown != null && shown.LastResource?.SettingData is AdvCharacterSettingData data)
            {
                return data.Pattern;
            }
            return pattern;
        }

        // 章の追加ロードでCharacterシートの行が増えるため、件数と末尾の要素で変化を見て作り直す
        void RebuildIfChanged()
        {
            List<AdvCharacterSettingData> list = _setting.List;
            AdvCharacterSettingData last = list.Count > 0 ? list[list.Count - 1] : null;
            if (_table != null && _builtCount == list.Count && _builtLast == last)
            {
                return;
            }

            List<CharacterColorEntry> entries = new List<CharacterColorEntry>(list.Count);
            foreach (AdvCharacterSettingData data in list)
            {
                // パターン内の条件分岐用の継続行は見ず、パターンの先頭行だけを使う
                string colorText = data.RowData.ParseCellOptional<string>(_columnName, "");
                entries.Add(new CharacterColorEntry(data.Name, data.Pattern, colorText));
            }

            _table = new CharacterColorTable(entries);
            _builtCount = list.Count;
            _builtLast = last;

            foreach (int index in _table.InvalidEntryIndices)
            {
                StringGridRow row = list[index].RowData;
                Debug.LogError(LOG_PREFIX + row.ToErrorString(
                    $"{_columnName}列の値「{entries[index].ColorText}」を色として解析できません。#RRGGBB、#RRGGBBAA、または宴の色名で指定してください。"));
            }
        }
    }
}
