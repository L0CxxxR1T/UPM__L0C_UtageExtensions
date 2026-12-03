using System;
using System.Collections.Generic;
using UnityEngine;
using Utage;

#if UNITY_EDITOR
using System.Reflection;
using System.Runtime.ExceptionServices;
#endif

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// AvatarData を拡張し、パーツ（Category＝フォルダ）単位のブレンドモード・クリッピングマスク設定を追加する
    /// Character シートの FileType=AvatarEx（設定により FileType=Avatar も）の行から参照される
    /// </summary>
    [CreateAssetMenu(menuName = "UtageExtension/AvatarExData")]
    public class AvatarExData : AvatarData, ISerializationCallbackReceiver
    {
        /// <summary>
        /// マスクソースとして指定できるフォルダ数の上限（シェーダー側のマスクスロット数と一致させる）
        /// </summary>
        public const int MaxClipMaskSources = 3;

        /// <summary>
        /// フォルダごとの拡張設定
        /// </summary>
        [Serializable]
        public class FolderExtraSetting
        {
            // AvatarData.Category.Name（元フォルダ名）と対応
            public string Folder { get { return folder; } set { folder = value; } }
            [SerializeField]
            string folder;

            public AvatarExBlendMode BlendMode { get { return blendMode; } set { blendMode = value; } }
            [SerializeField]
            AvatarExBlendMode blendMode = AvatarExBlendMode.Normal;

            // 空リスト = マスクなし。最大 MaxClipMaskSources 件
            public List<string> ClipMaskSourceFolders { get { return clipMaskSourceFolders; } }
            [SerializeField]
            List<string> clipMaskSourceFolders = new List<string>();

            // 合成後の結果に対して一括反転
            public bool InvertMask { get { return invertMask; } set { invertMask = value; } }
            [SerializeField]
            bool invertMask;

            public FolderExtraSetting(string folder)
            {
                this.folder = folder;
            }
        }

        // 0.2.x までのタグ単位設定。読み込み時に FolderExtraSettings へ移行するためだけに残している
        [Serializable]
        class LegacyTagSetting
        {
            public string Tag => tag;
            public AvatarExBlendMode BlendMode => blendMode;
            public List<string> ClipMaskSourceTags => clipMaskSourceTags;
            public bool InvertMask => invertMask;

            [SerializeField]
            string tag;
            [SerializeField]
            AvatarExBlendMode blendMode;
            [SerializeField]
            List<string> clipMaskSourceTags = new List<string>();
            [SerializeField]
            bool invertMask;
        }

        // フォルダ名をキーにした拡張設定の一覧（AvatarData.categories とはフォルダ名文字列で紐づく並行リスト）
        public List<FolderExtraSetting> FolderExtraSettings { get { return folderExtraSettings; } }
        [SerializeField]
        List<FolderExtraSetting> folderExtraSettings = new List<FolderExtraSetting>();

        [SerializeField, HideInInspector]
        List<LegacyTagSetting> partExtraSettings = new List<LegacyTagSetting>();

        [NonSerialized]
        bool migratedFromLegacy;

        /// <summary>
        /// フォルダ名から拡張設定を取得する。無ければ null
        /// </summary>
        public FolderExtraSetting FindSetting(string folder)
        {
            // OnPostRefresh から高頻度で呼ばれるため、クロージャを確保する List.Find は使わない
            for (int i = 0; i < folderExtraSettings.Count; i++)
            {
                if (folderExtraSettings[i].Folder == folder)
                {
                    return folderExtraSettings[i];
                }
            }
            return null;
        }

        /// <summary>
        /// 読み込み時にタグ単位の旧設定を移行していれば true を返し、フラグを下ろす。
        /// エディタがアセットを dirty にして移行結果を保存するために使う
        /// </summary>
        public bool ConsumeLegacyMigrated()
        {
            bool migrated = migratedFromLegacy;
            migratedFromLegacy = false;
            return migrated;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            if (partExtraSettings == null || partExtraSettings.Count == 0)
            {
                return;
            }
            if (folderExtraSettings.Count == 0)
            {
                MigrateLegacySettings();
            }
            partExtraSettings.Clear();
            migratedFromLegacy = true;
        }

        // タグの設定をそのタグに属する全フォルダへ複製する。マスクソースのタグは、旧実装が
        // 表示中スプライトを取っていた「そのタグの先頭フォルダ」に置き換える
        void MigrateLegacySettings()
        {
            foreach (LegacyTagSetting legacy in partExtraSettings)
            {
                foreach (Category category in categories)
                {
                    if (category.Tag != legacy.Tag || FindSetting(category.Name) != null)
                    {
                        continue;
                    }

                    FolderExtraSetting setting = new FolderExtraSetting(category.Name)
                    {
                        BlendMode = legacy.BlendMode,
                        InvertMask = legacy.InvertMask,
                    };
                    foreach (string sourceTag in legacy.ClipMaskSourceTags)
                    {
                        Category source = categories.Find(x => x.Tag == sourceTag);
                        // 該当フォルダが無いタグはそのまま残し、検証エラーとして見えるようにする
                        string sourceFolder = source != null ? source.Name : sourceTag;
                        if (!setting.ClipMaskSourceFolders.Contains(sourceFolder))
                        {
                            setting.ClipMaskSourceFolders.Add(sourceFolder);
                        }
                    }
                    folderExtraSettings.Add(setting);
                }
            }
        }

#if UNITY_EDITOR
        // Utage の属性ドロワー（GuiDrawerHelper.CallFunctionSub）は、対象の実行時型（this.GetType()）に
        // 対して Type.GetMethod で関数名を引く。Type.GetMethod は基底型の private メンバをヒットさせない
        // ため、AvatarData.cs の ReimportResources / OnApply / UpdateFunction / GetThis はすべて private
        // で、AvatarExData（派生クラス）のインスペクタでは無反応・無言で失敗する
        // （GuiDrawerHelper.cs の Assert.IsTrue(true, ...) は常に真なので警告も出ない）。
        // 同名メソッドをここに用意し、リフレクションで基底の private 実装へ委譲することで解決する。

        static readonly Dictionary<string, MethodInfo> BaseEditorMethods = new Dictionary<string, MethodInfo>();

        void ReimportResources() => InvokeBaseEditorMethod(nameof(ReimportResources));
        void OnApply() => InvokeBaseEditorMethod(nameof(OnApply));
        void UpdateFunction() => InvokeBaseEditorMethod(nameof(UpdateFunction));

        // NovelAvatarPatternDrawer（previewPattern 用）がこの名前を呼ぶ
        AvatarData GetThis() => this;

        void InvokeBaseEditorMethod(string name)
        {
            if (!BaseEditorMethods.TryGetValue(name, out MethodInfo method))
            {
                method = typeof(AvatarData).GetMethod(name,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                BaseEditorMethods[name] = method;
            }

            if (method == null)
            {
                AvatarExLog.Error(
                    $"AvatarData.{name} が見つかりません。Utage のバージョンが変わり、内部実装名が"
                    + "変更された可能性があります。AvatarExData のインスペクタ拡張の対応が必要です。",
                    this);
                return;
            }

            try
            {
                method.Invoke(this, null);
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                // AvatarData.UpdateFunction は最後に GUIUtility.ExitGUI() で ExitGUIException を
                // 投げる。これは正常フローの一部（ApplyModifiedProperties が古い値で上書きするのを
                // 防ぐ）なので、TargetInvocationException でラップしたままにせず元の型で再送出する
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
        }
#endif
    }
}
