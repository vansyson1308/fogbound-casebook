using System;
using System.Xml;
using Fogbound.EditorTools;
using Fogbound.Services;
using NUnit.Framework;

namespace Fogbound.Tests.EditMode
{
    public class SpeechTests
    {
        [TestCase("vi", "vi-VN")]
        [TestCase("en", "en-GB")]
        [TestCase("fr", "en-GB")]
        public void Should_MapGameLanguageToRecogniserLocale_When_Starting(string lang, string locale)
        {
            Assert.AreEqual(locale, SpeechLocale.For(lang));
        }

        [TestCase(SpeechErrors.Permission, true)]
        [TestCase(SpeechErrors.Unavailable, true)]
        [TestCase(SpeechErrors.NoMatch, false)]
        [TestCase(SpeechErrors.Network, false)]
        public void Should_HideMicOnlyForRefusalOrMissingRecogniser_When_SpeechFails(string code, bool hides)
        {
            Assert.AreEqual(hides, SpeechErrors.HidesMic(code));
        }

        [Test]
        public void Should_WriteValidPcmWav_When_Encoding()
        {
            var wav = Wav.Encode(new[] { 0f, 1f, -1f, 2f }, 1, 16000);
            Assert.AreEqual(Wav.HeaderBytes + 8, wav.Length);
            Assert.AreEqual("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
            Assert.AreEqual("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
            Assert.AreEqual(36 + 8, BitConverter.ToInt32(wav, 4));
            Assert.AreEqual(16000, BitConverter.ToInt32(wav, 24));
            Assert.AreEqual(8, BitConverter.ToInt32(wav, 40));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(wav, 46));
            Assert.AreEqual(-short.MaxValue, BitConverter.ToInt16(wav, 48));
            Assert.AreEqual(short.MaxValue, BitConverter.ToInt16(wav, 50), "clamped");
        }

        [Test]
        public void Should_DeclareRecognitionServiceQueryOnce_When_GradleProjectGenerated()
        {
            var doc = new XmlDocument();
            doc.LoadXml("<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"><application/></manifest>");
            Assert.IsTrue(SpeechAndroidStep.AddRecognitionQuery(doc));
            Assert.IsFalse(SpeechAndroidStep.AddRecognitionQuery(doc), "idempotent");
            var actions = doc.GetElementsByTagName("action");
            Assert.AreEqual(1, actions.Count);
            Assert.AreEqual(SpeechAndroidStep.RecognitionAction,
                ((XmlElement)actions[0]).GetAttribute("name", "http://schemas.android.com/apk/res/android"));
        }

        [Test]
        public void Should_KeepMicHidden_When_NoNativeRecogniserInEditor()
        {
            var speech = SpeechFactory.Create(new MockRemoteConfig(new DevConfig.Entry[] { new DevConfig.Entry { key = SpeechFactory.CloudFlag, value = "true" } }), null);
            Assert.IsFalse(speech.Available);
        }
    }
}
