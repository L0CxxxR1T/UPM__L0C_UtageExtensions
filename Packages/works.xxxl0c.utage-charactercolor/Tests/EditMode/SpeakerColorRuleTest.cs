using NUnit.Framework;
using UnityEngine;

namespace XXXL0C.UtagePlugins.CharacterColor.Tests.EditMode
{
    public sealed class SpeakerColorRuleTest
    {
        static readonly Color SPEAKER = new Color(1f, 0.5f, 0.5f, 0.25f);
        static readonly Color DEFAULT = new Color(0.5f, 0.5f, 0.5f, 1f);
        static readonly Color NARRATION = new Color(0f, 0f, 0f, 0f);

        [Test]
        public void 固有カラーはRGBだけを反映する()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.Colored(SPEAKER), true, DEFAULT, true, NARRATION, out Color color, out bool rgbOnly);

            Assert.IsTrue(paints);
            Assert.AreEqual(SPEAKER, color);
            Assert.IsTrue(rgbOnly);
        }

        [Test]
        public void 既定色を使わなくても固有カラーは反映する()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.Colored(SPEAKER), false, DEFAULT, false, NARRATION, out Color color, out _);

            Assert.IsTrue(paints);
            Assert.AreEqual(SPEAKER, color);
        }

        [Test]
        public void 色なしキャラは既定色をアルファごと反映する()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.Uncolored, true, DEFAULT, true, NARRATION, out Color color, out bool rgbOnly);

            Assert.IsTrue(paints);
            Assert.AreEqual(DEFAULT, color);
            Assert.IsFalse(rgbOnly);
        }

        [Test]
        public void 既定色を使わなければ色なしキャラは反映しない()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.Uncolored, false, DEFAULT, true, NARRATION, out _, out _);

            Assert.IsFalse(paints);
        }

        [Test]
        public void 地の文は地の文の色をアルファごと反映する()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.None, false, DEFAULT, true, NARRATION, out Color color, out bool rgbOnly);

            Assert.IsTrue(paints);
            Assert.AreEqual(NARRATION, color);
            Assert.IsFalse(rgbOnly);
        }

        [Test]
        public void 地の文の色を使わなければ地の文は既定色になる()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.None, true, DEFAULT, false, NARRATION, out Color color, out _);

            Assert.IsTrue(paints);
            Assert.AreEqual(DEFAULT, color);
        }

        [Test]
        public void どちらの色も使わなければ地の文は反映しない()
        {
            bool paints = SpeakerColorRule.TrySelect(SpeakerColor.None, false, DEFAULT, false, NARRATION, out _, out _);

            Assert.IsFalse(paints);
        }
    }
}
