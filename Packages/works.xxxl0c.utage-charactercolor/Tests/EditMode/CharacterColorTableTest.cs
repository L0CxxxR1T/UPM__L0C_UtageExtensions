using NUnit.Framework;
using UnityEngine;

namespace XXXL0C.UtagePlugins.CharacterColor.Tests.EditMode
{
    public sealed class CharacterColorTableTest
    {
        static readonly Color RED = new Color(1f, 0f, 0f);
        static readonly Color BLUE = new Color(0f, 0f, 1f);

        [Test]
        public void 指定したパターンの色を返す()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
                new CharacterColorEntry("mio", "angry", "#0000FF"),
            });

            Assert.IsTrue(table.TryGetColor("mio", "angry", out Color color));
            Assert.AreEqual(BLUE, color);
        }

        [Test]
        public void 空欄のパターンは直前のパターンの色を引き継ぐ()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
                new CharacterColorEntry("mio", "smile", ""),
                new CharacterColorEntry("mio", "angry", "#0000FF"),
                new CharacterColorEntry("mio", "sad", ""),
            });

            Assert.IsTrue(table.TryGetColor("mio", "smile", out Color smile));
            Assert.AreEqual(RED, smile);
            Assert.IsTrue(table.TryGetColor("mio", "sad", out Color sad));
            Assert.AreEqual(BLUE, sad);
        }

        [Test]
        public void 別キャラの色は引き継がない()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
                new CharacterColorEntry("taro", "normal", ""),
            });

            Assert.IsFalse(table.TryGetColor("taro", "normal", out _));
        }

        [Test]
        public void 離れた行に定義した同じキャラにも引き継ぐ()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
                new CharacterColorEntry("taro", "normal", "#0000FF"),
                new CharacterColorEntry("mio", "smile", ""),
            });

            Assert.IsTrue(table.TryGetColor("mio", "smile", out Color color));
            Assert.AreEqual(RED, color);
        }

        [Test]
        public void パターン省略時は最初のパターンの色を返す()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
                new CharacterColorEntry("mio", "angry", "#0000FF"),
            });

            Assert.IsTrue(table.TryGetColor("mio", "", out Color color));
            Assert.AreEqual(RED, color);
        }

        [Test]
        public void 色より前のパターンは色なしになる()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", ""),
                new CharacterColorEntry("mio", "angry", "#0000FF"),
            });

            Assert.IsFalse(table.TryGetColor("mio", "normal", out _));
            Assert.IsFalse(table.TryGetColor("mio", "", out _));
        }

        [Test]
        public void シートにないキャラは色なしになる()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
            });

            Assert.IsFalse(table.TryGetColor("unknown", "", out _));
        }

        [Test]
        public void 解析できない値は記録して空欄として扱う()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "#FF0000"),
                new CharacterColorEntry("mio", "angry", "not-a-color"),
            });

            CollectionAssert.AreEqual(new[] { 1 }, table.InvalidEntryIndices);
            Assert.IsTrue(table.TryGetColor("mio", "angry", out Color color));
            Assert.AreEqual(RED, color);
        }

        [Test]
        public void 色名でも指定できる()
        {
            CharacterColorTable table = new CharacterColorTable(new[]
            {
                new CharacterColorEntry("mio", "normal", "blue"),
            });

            Assert.IsTrue(table.TryGetColor("mio", "normal", out Color color));
            Assert.AreEqual(BLUE, color);
        }
    }
}
