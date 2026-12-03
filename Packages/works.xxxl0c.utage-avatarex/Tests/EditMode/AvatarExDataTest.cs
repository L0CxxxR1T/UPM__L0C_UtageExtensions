using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace XXXL0C.UtagePlugins.AvatarEx.Tests.EditMode
{
    public sealed class AvatarExDataTest
    {
        // フォルダ名: タグ の組。hair タグは前髪・後ろ髪の2フォルダに分かれている
        const string CATEGORIES_JSON =
            "\"categories\":["
            + "{\"name\":\"hair_back\",\"sortOrder\":0,\"tag\":\"hair\",\"sprites\":[]},"
            + "{\"name\":\"body\",\"sortOrder\":1,\"tag\":\"body\",\"sprites\":[]},"
            + "{\"name\":\"eye\",\"sortOrder\":2,\"tag\":\"eye\",\"sprites\":[]},"
            + "{\"name\":\"hair_front\",\"sortOrder\":3,\"tag\":\"hair\",\"sprites\":[]},"
            + "{\"name\":\"acc\",\"sortOrder\":4,\"tag\":\"accessory\",\"sprites\":[]}"
            + "],\"optionTag\":\"accessory\"";

        AvatarExData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<AvatarExData>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_data);
        }

        [Test]
        public void 旧タグ設定はそのタグの全フォルダに複製される()
        {
            Load("\"partExtraSettings\":[{\"tag\":\"hair\",\"blendMode\":1,\"clipMaskSourceTags\":[\"eye\"],\"invertMask\":1}]");

            foreach (string folder in new[] { "hair_back", "hair_front" })
            {
                AvatarExData.FolderExtraSetting setting = _data.FindSetting(folder);
                Assert.That(setting, Is.Not.Null, folder);
                Assert.That(setting.BlendMode, Is.EqualTo(AvatarExBlendMode.Multiply));
                Assert.That(setting.ClipMaskSourceFolders, Is.EqualTo(new List<string> { "eye" }));
                Assert.That(setting.InvertMask, Is.True);
            }
            Assert.That(_data.ConsumeLegacyMigrated(), Is.True);
            Assert.That(_data.ConsumeLegacyMigrated(), Is.False);
        }

        [Test]
        public void 旧マスクソースのタグはそのタグの先頭フォルダに置き換わる()
        {
            Load("\"partExtraSettings\":[{\"tag\":\"body\",\"blendMode\":0,\"clipMaskSourceTags\":[\"hair\",\"missing\"],\"invertMask\":0}]");

            AvatarExData.FolderExtraSetting setting = _data.FindSetting("body");
            Assert.That(setting.ClipMaskSourceFolders, Is.EqualTo(new List<string> { "hair_back", "missing" }));
        }

        [Test]
        public void フォルダ設定が既にあれば旧設定は移行せず破棄する()
        {
            Load("\"folderExtraSettings\":[{\"folder\":\"body\",\"blendMode\":2,\"clipMaskSourceFolders\":[],\"invertMask\":0}],"
                + "\"partExtraSettings\":[{\"tag\":\"hair\",\"blendMode\":1,\"clipMaskSourceTags\":[],\"invertMask\":0}]");

            Assert.That(_data.FolderExtraSettings.Count, Is.EqualTo(1));
            Assert.That(_data.FindSetting("body").BlendMode, Is.EqualTo(AvatarExBlendMode.Additive));
            Assert.That(_data.FindSetting("hair_back"), Is.Null);
            Assert.That(_data.ConsumeLegacyMigrated(), Is.True);
        }

        [Test]
        public void 旧設定が無ければ移行扱いにしない()
        {
            Load("\"folderExtraSettings\":[]");

            Assert.That(_data.ConsumeLegacyMigrated(), Is.False);
        }

        [Test]
        public void 同じタグでもフォルダごとに別のマスクソースを指定できる()
        {
            Load("\"folderExtraSettings\":["
                + "{\"folder\":\"hair_front\",\"blendMode\":0,\"clipMaskSourceFolders\":[\"hair_back\"],\"invertMask\":0}"
                + "]");

            bool valid = AvatarExValidation.ValidateSetting(_data, _data.FindSetting("hair_front"), out AvatarExValidation.Result result, out string _);

            Assert.That(valid, Is.True);
            Assert.That(result, Is.EqualTo(AvatarExValidation.Result.Ok));
        }

        [TestCase("missing", AvatarExValidation.Result.FolderNotFound)]
        [TestCase("acc", AvatarExValidation.Result.IsOptionTag)]
        [TestCase("hair_front", AvatarExValidation.Result.MultiLevelReference)]
        [TestCase("eye", AvatarExValidation.Result.Ok)]
        public void マスクソースのフォルダを検証する(string sourceFolder, AvatarExValidation.Result expected)
        {
            Load("\"folderExtraSettings\":["
                + "{\"folder\":\"hair_front\",\"blendMode\":0,\"clipMaskSourceFolders\":[\"eye\"],\"invertMask\":0}"
                + "]");

            Assert.That(AvatarExValidation.ValidateSourceFolder(_data, sourceFolder), Is.EqualTo(expected));
        }

        [Test]
        public void マスクを使うフォルダとOptionTagのフォルダは選択肢に出ない()
        {
            Load("\"folderExtraSettings\":["
                + "{\"folder\":\"hair_front\",\"blendMode\":0,\"clipMaskSourceFolders\":[\"eye\"],\"invertMask\":0}"
                + "]");

            List<string> selectable = new List<string>(AvatarExValidation.EnumerateSelectableSourceFolders(_data));

            Assert.That(selectable, Is.EqualTo(new List<string> { "hair_back", "body", "eye" }));
        }

        // JsonUtility 経由で読み込み、アセット読み込み時と同じく OnAfterDeserialize を通す
        void Load(string settingsJson)
        {
            JsonUtility.FromJsonOverwrite("{" + CATEGORIES_JSON + "," + settingsJson + "}", _data);
        }
    }
}
