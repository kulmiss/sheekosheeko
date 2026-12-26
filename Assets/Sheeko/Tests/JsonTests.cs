using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using NUnit.Framework;

namespace Sheeko.Core.Tests
{
    public class JsonTests
    {
        [Test]
        public void ReadsAndWritesEveryKindOfValue()
        {
            const string text = "{\"a\":[1,-2.5,1e3,true,false,null],\"b\":{\"c\":\"ri' \\\"x\\\" \\u0041 \\n\"}}";
            var o = Json.ParseObject(text);
            var again = Json.ParseObject(Json.Write(o));
            Assert.AreEqual(new List<object> { 1.0, -2.5, 1000.0, true, false, null }, again.List("a"));
            Assert.AreEqual("ri' \"x\" A \n", again.Object("b").Text("c"));
        }

        [TestCase("")]
        [TestCase("{")]
        [TestCase("[]")]
        [TestCase("{\"a\":1,}")]
        [TestCase("{\"a\" 1}")]
        [TestCase("{\"a\":1} x")]
        [TestCase("{\"a\":\"open}")]
        [TestCase("{\"a\":\"\\u12\"}")]
        [TestCase("{\"a\":\"\\u 12\"}")]
        [TestCase("{\"a\":1-2}")]
        [TestCase("{\"a\":1e999}")]
        [TestCase("{\"a\":nul}")]
        [TestCase("{\"a\":1,\"a\":2}")]
        [TestCase(null)]
        public void BadTextGivesADataException(string text) => Assert.Throws<DataException>(() => Json.ParseObject(text));

        [Test]
        public void VeryDeepNestingIsRefusedInsteadOfCrashing() => Assert.Throws<DataException>(() => Json.Parse(new string('[', 100000)));

        [Test]
        public void ErrorsNameTheLine()
        {
            var e = Assert.Throws<DataException>(() => Json.Parse("{\n\"a\": 1\n\"b\": 2}"));
            StringAssert.Contains("line 3", e.Message);
        }

        [Test]
        public void NumbersDoNotDependOnThePhoneLanguage()
        {
            var before = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo("sv-SE");
                Assert.AreEqual("[2.5,-3]", Json.Write(new List<object> { 2.5, -3 }));
                Assert.AreEqual(new List<object> { 2.5, -3.0 }, Json.Parse("[2.5,-3]"));
            }
            finally { Thread.CurrentThread.CurrentCulture = before; }
        }

        [Test]
        public void EmojiAndBrokenSurrogatesSurvive()
        {
            foreach (var s in new[] { "🐪", "a\uD83D" }) Assert.AreEqual(s, Json.Parse(Json.Write(s)));
        }
    }
}
