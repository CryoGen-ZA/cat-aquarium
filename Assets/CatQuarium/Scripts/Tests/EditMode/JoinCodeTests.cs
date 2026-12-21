using System;
using CatQuarium.Core.Online;
using NUnit.Framework;

namespace CatQuarium.Tests.EditMode
{
    public class JoinCodeTests
    {
        [Test]
        public void AGeneratedCodeReadsBackAsItself()
        {
            Random random = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                string code = JoinCode.Generate(random);

                Assert.IsTrue(JoinCode.TryNormalise(code, out string read), code);
                Assert.AreEqual(code, read);
            }
        }

        [Test]
        public void ATypedCodeIgnoresCaseSpacesAndDashes()
        {
            Assert.IsTrue(JoinCode.TryNormalise(" ab3-k 9z ", out string code));
            Assert.AreEqual("AB3K9Z", code);
        }

        [TestCase("")]
        [TestCase("ABC")]
        [TestCase("ABCDEFG")]
        [TestCase("ABCDE1")]
        [TestCase("ABCDEO")]
        [TestCase("ABCDE!")]
        public void SomethingElseIsNotACode(string typed)
        {
            Assert.IsFalse(JoinCode.TryNormalise(typed, out _));
        }

        [Test]
        public void TheCodeIsFoundInASteamConnectString()
        {
            Assert.IsTrue(JoinCode.TryParseConnect(JoinCode.ToConnectString("AB3K9Z"), out string code));
            Assert.AreEqual("AB3K9Z", code);
        }

        [Test]
        public void TheCodeIsFoundAmongLaunchArguments()
        {
            string[] arguments = { "/games/CatQuarium", "-screen-fullscreen", "1", "+connect_lobby", "ab3k9z" };

            Assert.IsTrue(JoinCode.TryParseConnect(arguments, out string code));
            Assert.AreEqual("AB3K9Z", code);
        }

        [Test]
        public void LaunchArgumentsWithoutAJoinHaveNoCode()
        {
            Assert.IsFalse(JoinCode.TryParseConnect(new[] { "/games/CatQuarium", "+connect_lobby" }, out _));
            Assert.IsFalse(JoinCode.TryParseConnect((string)null, out _));
        }
    }
}
