using KeePassFerry.Models.Persistent;
using KeePassFerry.Models.Shared;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace KeePassFerry.Tests
{
    /// <summary>
    /// #64: Zu jedem eigenen Feld unter "Erweitert" liefert das Plugin die Kennung des zugeordneten Seitenfelds,
    /// damit die Erweiterung dort "In die Seite eintragen" anbieten kann
    /// </summary>
    [TestClass]
    public class PageFieldTargetTests
    {
        private static Field PageField(string valuePath, string id, string name)
        {
            return new Field
            {
                Name = valuePath,
                ValuePath = valuePath,
                Type = FieldType.Text,
                MatcherConfigs = new[] { FieldMatcherConfig.ForSingleClientMatch(id, name, "text", null) }
            };
        }

        [TestMethod]
        public void StringFields_GetTheirPageFieldIdentifiers()
        {
            var conf = new EntryConfigv2
            {
                Fields = new[]
                {
                    PageField(".", "user", "user"),
                    PageField("Kundennummer", "kdnr", null),
                    PageField("Postleitzahl", null, "plz"),
                    PageField("Kundennummer", "zweites", null)
                }
            };
            var linked = FerryService.PageFieldsByString(conf);

            CollectionAssert.AreEquivalent(new[] { "Kundennummer", "Postleitzahl" }, new System.Collections.Generic.List<string>(linked.Keys));
            string id, name;
            FerryService.FieldTarget(linked["Kundennummer"], out id, out name);
            Assert.AreEqual("kdnr", id);
            FerryService.FieldTarget(linked["Postleitzahl"], out id, out name);
            Assert.AreEqual("plz", name);
        }

        [TestMethod]
        public void WithoutConfig_NothingIsLinked()
        {
            Assert.AreEqual(0, FerryService.PageFieldsByString(null).Count);
            Assert.AreEqual(0, FerryService.PageFieldsByString(new EntryConfigv2()).Count);
        }
    }
}
