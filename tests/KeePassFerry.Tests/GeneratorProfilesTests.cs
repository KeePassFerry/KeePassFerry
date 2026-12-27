using System.Collections.Generic;
using System.Linq;
using KeePass.Util;
using KeePassLib.Cryptography.PasswordGenerator;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    [TestClass]
    public class GeneratorProfilesTests
    {
        private static PwProfile Pattern(string name, string pattern)
        {
            return new PwProfile { Name = name, GeneratorType = PasswordGeneratorType.Pattern, Pattern = pattern };
        }

        [TestMethod]
        public void OwnOf_LeavesOutBuiltInAndUnnamed()
        {
            var all = new List<PwProfile>(PwGeneratorUtil.BuiltInProfiles);
            Assert.IsTrue(all.Count > 0);
            all.Add(Pattern("Bank", "d{4}"));
            all.Add(Pattern("", "d{4}"));
            CollectionAssert.AreEqual(new[] { "Bank" }, GeneratorProfiles.OwnOf(all).Select(p => p.Name).ToArray());
        }

        [TestMethod]
        public void Generate_FollowsPatternAndCharSet()
        {
            StringAssert.Matches(GeneratorProfiles.Generate(Pattern("PIN", "d{6}"), null), new System.Text.RegularExpressions.Regex("^[0-9]{6}$"));
            var chars = new PwProfile { Name = "Zeichen", GeneratorType = PasswordGeneratorType.CharSet, Length = 24, CharSet = new PwCharSet("ab#") };
            StringAssert.Matches(GeneratorProfiles.Generate(chars, null), new System.Text.RegularExpressions.Regex("^[ab#]{24}$"));
        }

        [TestMethod]
        public void Generate_LeavesProfileUnchanged()
        {
            PwProfile p = Pattern("PIN", "d{6}");
            GeneratorProfiles.Generate(p, null);
            Assert.AreEqual("PIN", p.Name);
            Assert.AreEqual("d{6}", p.Pattern);
        }

        [TestMethod]
        public void Generate_WithoutResult_IsNull()
        {
            Assert.IsNull(GeneratorProfiles.Generate(null, null));
            Assert.IsNull(GeneratorProfiles.Generate(new PwProfile { Name = "Leer", GeneratorType = PasswordGeneratorType.CharSet, Length = 10, CharSet = new PwCharSet("") }, null));
        }

        [TestMethod]
        public void Find_ByExactName()
        {
            var list = new[] { Pattern("Bank", "d"), Pattern("bank", "l") };
            Assert.AreSame(list[1], GeneratorProfiles.Find(list, "bank"));
            Assert.IsNull(GeneratorProfiles.Find(list, "Post"));
            Assert.IsNull(GeneratorProfiles.Find(list, null));
        }
    }
}
