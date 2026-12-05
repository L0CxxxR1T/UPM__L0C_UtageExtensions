using NUnit.Framework;

namespace XXXL0C.UtagePlugins.CharacterColor.Tests.EditMode
{
    public sealed class TextColorRangeTest
    {
        [Test]
        public void 先頭1文字を指定できる()
        {
            Assert.AreEqual((0, 1), TextColorRange.Clamp(0, 1, 5));
        }

        [Test]
        public void 途中から指定できる()
        {
            Assert.AreEqual((2, 4), TextColorRange.Clamp(2, 2, 5));
        }

        [Test]
        public void 文字数0なら末尾まで()
        {
            Assert.AreEqual((1, 5), TextColorRange.Clamp(1, 0, 5));
        }

        [Test]
        public void 文字数が残りより多ければ末尾で止める()
        {
            Assert.AreEqual((3, 5), TextColorRange.Clamp(3, 10, 5));
        }

        [Test]
        public void 開始位置が文字数以上なら空の範囲になる()
        {
            Assert.AreEqual((5, 5), TextColorRange.Clamp(7, 1, 5));
        }

        [Test]
        public void 文字が無ければ空の範囲になる()
        {
            Assert.AreEqual((0, 0), TextColorRange.Clamp(0, 1, 0));
        }

        [Test]
        public void 文字数が非常に大きくてもあふれない()
        {
            Assert.AreEqual((1, 5), TextColorRange.Clamp(1, int.MaxValue, 5));
        }
    }
}
