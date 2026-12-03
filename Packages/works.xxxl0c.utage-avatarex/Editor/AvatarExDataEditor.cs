using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Utage;

namespace XXXL0C.UtagePlugins.AvatarEx.Editor
{
    /// <summary>
    /// AvatarExData 専用インスペクタ。
    /// AvatarData.NovelAvatarDataInspector は editorForChildClasses 未指定のためサブクラスには
    /// 継承されず、このエディタが単独で有効になる（Spec_AvatarEx.md 4章）
    /// </summary>
    [CustomEditor(typeof(AvatarExData))]
    public sealed class AvatarExDataEditor : UnityEditor.Editor
    {
        AvatarExData Data => target as AvatarExData;

        // Apply による categories の再構築を検知するための直前スナップショット。
        // AvatarData.UpdateFunction の Apply 分岐は内部で EditorUtility.SetDirty を呼ばないため
        // （Reimport 分岐はボタン押下時点で呼んでいるが、Apply は呼んでいない）、
        // タグ構成が変わらない Apply（スプライトの差し替えのみ等）では asset が dirty にならず
        // 保存が漏れる可能性がある。ここで前回描画時との差分を見て補う
        string lastCategorySignature;

        public override void OnInspectorGUI()
        {
            // AvatarData 標準の UI（Apply / ReimportResources ボタン等）をそのまま描画する。
            // これは Utage の [UpdateFunction] ドロワー経由で GUIUtility.ExitGUI() を送出することがあるため、
            // try/catch で握り潰してはいけない（Apply/Reimport 自体が壊れる）
            // Apply 実行時はこの GUIUtility.ExitGUI() でここから下のコードごと処理が打ち切られるため、
            // 変化の検知は「前回の OnInspectorGUI 呼び出し時点の状態」との比較を次回描画で行う形になる
            base.OnInspectorGUI();

            AvatarExData data = Data;
            if (data == null)
            {
                return;
            }

            string signature = BuildCategorySignature(data);
            if (lastCategorySignature != null && lastCategorySignature != signature)
            {
                // 前回描画時から categories の中身が変わっている＝Apply が実行された
                EditorUtility.SetDirty(data);
            }
            lastCategorySignature = signature;

            if (data.ConsumeLegacyMigrated())
            {
                // 読み込み時に移行したタグ単位の旧設定を、アセットに保存させる
                EditorUtility.SetDirty(data);
            }

            SyncFolderExtraSettings(data);
            DrawFolderExtraSettingsUI(data);
            DrawConsistencyWarnings(data);
        }

        // categories の内容を比較用の文字列に変換する（フォルダ・タグ・並び順・スプライト構成の変化を検知するため）
        static string BuildCategorySignature(AvatarExData data)
        {
            var parts = new List<string>();
            foreach (AvatarData.Category category in data.categories)
            {
                var spriteIds = category.Sprites.Select(s => s == null ? EntityId.None : s.GetEntityId());
                parts.Add($"{category.Name}:{category.Tag}:{category.SortOrder}:[{string.Join(",", spriteIds)}]");
            }
            return string.Join(";", parts);
        }

        // categories の現在のフォルダ一覧と FolderExtraSettings を突き合わせ、差分がある場合のみ書き戻す
        void SyncFolderExtraSettings(AvatarExData data)
        {
            List<string> currentFolders = new List<string>();
            foreach (AvatarData.Category category in data.categories)
            {
                if (!currentFolders.Contains(category.Name))
                {
                    currentFolders.Add(category.Name);
                }
            }

            HashSet<string> existingFolders = new HashSet<string>();
            List<AvatarExData.FolderExtraSetting> toRemove = new List<AvatarExData.FolderExtraSetting>();
            foreach (AvatarExData.FolderExtraSetting setting in data.FolderExtraSettings)
            {
                existingFolders.Add(setting.Folder);
                if (!currentFolders.Contains(setting.Folder))
                {
                    toRemove.Add(setting);
                }
            }

            List<string> toAdd = currentFolders.Where(x => !existingFolders.Contains(x)).ToList();
            if (toRemove.Count == 0 && toAdd.Count == 0)
            {
                return;
            }

            Undo.RecordObject(data, "Sync AvatarEx Folder Settings");
            foreach (AvatarExData.FolderExtraSetting setting in toRemove)
            {
                data.FolderExtraSettings.Remove(setting);
            }
            foreach (string folder in toAdd)
            {
                data.FolderExtraSettings.Add(new AvatarExData.FolderExtraSetting(folder));
            }
            EditorUtility.SetDirty(data);
        }

        void DrawFolderExtraSettingsUI(AvatarExData data)
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("AvatarEx 拡張設定（フォルダ単位のブレンドモード・クリッピングマスク）", EditorStyles.boldLabel);

            List<string> duplicatedFolders = data.categories
                .GroupBy(x => x.Name)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();
            if (duplicatedFolders.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    $"同じ名前のフォルダが複数あります（{string.Join(", ", duplicatedFolders)}）。"
                    + "拡張設定はフォルダ名で紐づくため、先頭のフォルダにだけ適用されます。フォルダ名を変えてください。",
                    MessageType.Warning);
            }

            foreach (AvatarExData.FolderExtraSetting setting in data.FolderExtraSettings)
            {
                using (new EditorGUILayout.VerticalScope(GUI.skin.box))
                {
                    AvatarData.Category category = data.categories.Find(x => x.Name == setting.Folder);
                    string label = category != null ? $"{setting.Folder}（タグ: {category.Tag}）" : setting.Folder;
                    EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

                    EditorGUI.BeginChangeCheck();
                    AvatarExBlendMode newBlendMode = (AvatarExBlendMode)EditorGUILayout.EnumPopup("Blend Mode", setting.BlendMode);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(data, "Change AvatarEx Blend Mode");
                        setting.BlendMode = newBlendMode;
                        EditorUtility.SetDirty(data);
                    }

                    DrawClipMaskSourceFolders(data, setting);

                    EditorGUI.BeginChangeCheck();
                    bool invert = EditorGUILayout.Toggle("Invert Mask", setting.InvertMask);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(data, "Change AvatarEx Invert Mask");
                        setting.InvertMask = invert;
                        EditorUtility.SetDirty(data);
                    }

                    if (setting.ClipMaskSourceFolders.Count > 0
                        && !AvatarExValidation.ValidateSetting(data, setting, out AvatarExValidation.Result errorResult, out string errorFolder))
                    {
                        EditorGUILayout.HelpBox(AvatarExValidation.ToMessage(errorResult, errorFolder), MessageType.Warning);
                    }
                }
            }
        }

        void DrawClipMaskSourceFolders(AvatarExData data, AvatarExData.FolderExtraSetting setting)
        {
            EditorGUILayout.LabelField($"Clip Mask Sources（最大{AvatarExData.MaxClipMaskSources}件・OR合成）");

            List<string> selectable = AvatarExValidation.EnumerateSelectableSourceFolders(data).ToList();
            List<string> sources = setting.ClipMaskSourceFolders;

            for (int i = 0; i < sources.Count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var options = new List<string> { "(なし)" };
                    options.AddRange(selectable);

                    string current = sources[i];
                    int currentIndex = options.IndexOf(current);
                    if (currentIndex < 0)
                    {
                        // 選択可能条件から外れた不正値でも、現在値として表示だけはする
                        options.Add(current);
                        currentIndex = options.Count - 1;
                    }

                    int newIndex = EditorGUILayout.Popup(currentIndex, options.ToArray());
                    if (GUILayout.Button("-", GUILayout.Width(24)))
                    {
                        Undo.RecordObject(data, "Remove AvatarEx Clip Mask Source");
                        sources.RemoveAt(i);
                        EditorUtility.SetDirty(data);
                        GUIUtility.ExitGUI();
                    }
                    else if (newIndex != currentIndex)
                    {
                        Undo.RecordObject(data, "Change AvatarEx Clip Mask Source");
                        if (newIndex == 0)
                        {
                            sources.RemoveAt(i);
                        }
                        else
                        {
                            sources[i] = options[newIndex];
                        }
                        EditorUtility.SetDirty(data);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            using (new EditorGUI.DisabledScope(sources.Count >= AvatarExData.MaxClipMaskSources))
            {
                if (GUILayout.Button("+ マスクソースを追加"))
                {
                    string firstAvailable = selectable.FirstOrDefault(x => x != setting.Folder && !sources.Contains(x));
                    if (firstAvailable != null)
                    {
                        Undo.RecordObject(data, "Add AvatarEx Clip Mask Source");
                        sources.Add(firstAvailable);
                        EditorUtility.SetDirty(data);
                    }
                    GUIUtility.ExitGUI();
                }
            }
        }

        void DrawConsistencyWarnings(AvatarExData data)
        {
            List<string> issues = AvatarExSpriteConsistencyChecker.Check(data);
            if (issues.Count == 0)
            {
                return;
            }

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("パーツスプライトの検証", EditorStyles.boldLabel);
            foreach (string issue in issues)
            {
                EditorGUILayout.HelpBox(issue, MessageType.Warning);
            }
        }

        // 素のプレビュー（単純重ね、ブレンド・マスクなし）自体は維持する（4.2節）
        public override bool HasPreviewGUI()
        {
            return true;
        }

        public override void OnPreviewGUI(Rect r, GUIStyle background)
        {
            AvatarExData data = Data;
            if (data == null)
            {
                return;
            }

            SerializedProperty previewPatternProperty = serializedObject.FindProperty("previewPattern");
            if (previewPatternProperty == null)
            {
                return;
            }

            AvatarPattern pattern = previewPatternProperty.boxedValue as AvatarPattern;
            if (pattern == null)
            {
                return;
            }

            data.OnPreviewGUI(r, background, pattern);
        }
    }
}
