import punycode from "punycode/";
import publicSuffixList from "@gorhill/publicsuffixlist";
// Public Suffix List (Mozilla, MPL-2.0) unverändert als Datei; aktualisieren mit scripts/update-public-suffix-list.ts
import pslData from "./siteData/public_suffix_list.dat?raw";
import { registerDomainLookup } from "./utils";

// Nur für Hintergrund und Erweiterungsfenster (nicht im Seitenskript: 366 KB, Einlesen je Frame)
let parsed = false;
function ready() {
    if (!parsed) {
        publicSuffixList.parse(pslData, punycode.toASCII);
        parsed = true;
    }
    return publicSuffixList;
}

registerDomainLookup({
    getDomain: hostname => ready().getDomain(hostname),
    getPublicSuffix: hostname => ready().getPublicSuffix(hostname)
});
