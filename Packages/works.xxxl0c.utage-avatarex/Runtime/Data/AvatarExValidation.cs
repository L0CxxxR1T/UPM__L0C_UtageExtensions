using System.Collections.Generic;
using Utage;

namespace XXXL0C.UtagePlugins.AvatarEx
{
    /// <summary>
    /// マスクソースフォルダ（ClipMaskSourceFolders）の検証ロジック
    /// Runtime/Editor 双方から呼ぶため #if UNITY_EDITOR は含めない
    /// </summary>
    public static class AvatarExValidation
    {
        public enum Result
        {
            Ok,
            FolderNotFound,
            IsOptionTag,
            MultiLevelReference,
        }

        /// <summary>
        /// 1つのマスクソースフォルダを検証する。同名フォルダが複数ある場合は
        /// categories の並び順で最初に見つかったものを見る（実行時の解決と一致させる）
        /// </summary>
        public static Result ValidateSourceFolder(AvatarExData data, string sourceFolder)
        {
            AvatarData.Category found = FindCategory(data, sourceFolder);
            if (found == null)
            {
                return Result.FolderNotFound;
            }
            if (found.Tag == data.OptionTag)
            {
                return Result.IsOptionTag;
            }

            AvatarExData.FolderExtraSetting sourceSetting = data.FindSetting(sourceFolder);
            if (sourceSetting != null && sourceSetting.ClipMaskSourceFolders.Count > 0)
            {
                return Result.MultiLevelReference;
            }
            return Result.Ok;
        }

        /// <summary>
        /// 設定内の全マスクソースフォルダを検証する。1つでもNGならfalseを返し、最初のエラーを out で返す
        /// （部分適用はせず設定全体を無効にする）
        /// </summary>
        public static bool ValidateSetting(AvatarExData data, AvatarExData.FolderExtraSetting setting, out Result firstError, out string errorFolder)
        {
            firstError = Result.Ok;
            errorFolder = null;
            if (setting == null)
            {
                return true;
            }
            foreach (string folder in setting.ClipMaskSourceFolders)
            {
                Result result = ValidateSourceFolder(data, folder);
                if (result != Result.Ok)
                {
                    firstError = result;
                    errorFolder = folder;
                    return false;
                }
            }
            return true;
        }

        public static string ToMessage(Result result, string folder)
        {
            switch (result)
            {
                case Result.FolderNotFound:
                    return $"マスクソースのフォルダ \"{folder}\" が見つかりません。";
                case Result.IsOptionTag:
                    return $"マスクソースのフォルダ \"{folder}\" はOptionTag（アクセサリ等）のためマスクソースに指定できません。";
                case Result.MultiLevelReference:
                    return $"マスクソースのフォルダ \"{folder}\" は自身もマスクを使用しているため多段参照になります。";
                default:
                    return null;
            }
        }

        /// <summary>
        /// マスクソースとして選択可能なフォルダを列挙する（Editorのドロップダウン用）
        /// </summary>
        public static IEnumerable<string> EnumerateSelectableSourceFolders(AvatarExData data)
        {
            var seen = new HashSet<string>();
            foreach (AvatarData.Category category in data.categories)
            {
                if (category.Tag == data.OptionTag)
                {
                    continue;
                }
                if (!seen.Add(category.Name))
                {
                    continue;
                }
                AvatarExData.FolderExtraSetting setting = data.FindSetting(category.Name);
                if (setting != null && setting.ClipMaskSourceFolders.Count > 0)
                {
                    continue;
                }
                yield return category.Name;
            }
        }

        static AvatarData.Category FindCategory(AvatarExData data, string folder)
        {
            foreach (AvatarData.Category category in data.categories)
            {
                if (category.Name == folder)
                {
                    return category;
                }
            }
            return null;
        }
    }
}
