// Anlässe, zu denen das Symbol im Popup geschmückt ist. Datum und Zeitzone kommen vom PC, es wird nichts abgefragt
// oder gesendet. Aus der Zeitzone ergibt sich, wo ein Anlass gefeiert wird; unbekannte Zonen zeigen nur Neujahr.

export type Season = "winter" | "christmas" | "newyear" | "lunar" | "easter" | "halloween" | "moon";

const zones = (area: string, names: string) => names.split(" ").map(name => area + "/" + name);

// Orthodoxes Osterdatum, Weihnachten am 25. Dezember
const ORTHODOX_DECEMBER = new Set([...zones("Europe", "Athens Bucharest Sofia Kiev Kyiv Uzhgorod Zaporozhye"), "Asia/Nicosia"]);

// Orthodoxes Osterdatum, Weihnachten am 7. Januar
const ORTHODOX_JANUARY = new Set([
    ...zones("Europe", "Belgrade Skopje Podgorica Chisinau Tiraspol Minsk Moscow Kaliningrad Samara Saratov Volgograd Astrakhan Ulyanovsk Kirov"),
    ...zones("Asia", "Tbilisi Yekaterinburg Omsk Novosibirsk Barnaul Tomsk Novokuznetsk Krasnoyarsk Irkutsk Chita Yakutsk Khandyga " +
        "Vladivostok Ust-Nera Magadan Sakhalin Srednekolymsk Kamchatka Anadyr")
]);

const LUNAR = new Set(zones("Asia", "Shanghai Urumqi Chongqing Harbin Kashgar Hong_Kong Macau Macao Taipei Singapore Kuala_Lumpur Kuching"));
const MOON = new Set([...LUNAR, ...zones("Asia", "Ho_Chi_Minh Saigon")]);

// USA und Kanada
const NORTH_AMERICA = new RegExp("^America/(" + [
    "New_York|Detroit|Kentucky/.+|Louisville|Indiana/.+|Indianapolis|Fort_Wayne|Chicago|Menominee|North_Dakota/.+|Denver|Boise|Phoenix",
    "Los_Angeles|Anchorage|Juneau|Sitka|Metlakatla|Yakutat|Nome|Adak|Toronto|Montreal|Thunder_Bay|Nipigon|Rainy_River|Atikokan",
    "Coral_Harbour|Halifax|Glace_Bay|Moncton|Goose_Bay|Blanc-Sablon|St_Johns|Winnipeg|Regina|Swift_Current|Edmonton|Calgary|Yellowknife",
    "Inuvik|Cambridge_Bay|Rankin_Inlet|Resolute|Iqaluit|Pangnirtung|Vancouver|Creston|Dawson|Dawson_Creek|Fort_Nelson|Whitehorse"
].join("|") + ")$");

const OCEANIA = /^(Australia\/.+|Pacific\/(Auckland|Chatham|Honolulu))$/;
const HALLOWEEN_EUROPE = new Set(zones("Europe", "London Dublin Berlin Busingen Vienna Zurich"));
const WINTER_ASIA = new Set(zones("Asia", "Shanghai Urumqi Chongqing Harbin Kashgar Tokyo Seoul"));

// Termine nach dem chinesischen Kalender (Intl weicht in einzelnen Jahren um einen Tag ab)
const LUNAR_NEW_YEAR = ["2027-02-06", "2028-01-26", "2029-02-13", "2030-02-03", "2031-01-23", "2032-02-11", "2033-01-31", "2034-02-19", "2035-02-08", "2036-01-28"];
const MOON_FESTIVAL = ["2027-09-15", "2028-10-03", "2029-09-22", "2030-09-12", "2031-10-01", "2032-09-19", "2033-09-08", "2034-09-27", "2035-09-16", "2036-10-04"];

const DAY = 24 * 60 * 60 * 1000;

// Kalendertag als Zahl, unabhängig von Uhrzeit und Sommerzeit
const dayNumber = (year: number, month: number, day: number) => Date.UTC(year, month - 1, day) / DAY;

function listed(dates: string[], today: number, days: number): boolean {
    return dates.some(date => {
        const start = Date.parse(date + "T00:00:00Z") / DAY;
        return today >= start && today < start + days;
    });
}

// Ostersonntag nach gregorianischem Kalender (Westkirchen)
export function westernEaster(year: number): number {
    const a = year % 19;
    const b = Math.floor(year / 100);
    const c = year % 100;
    const d = (19 * a + b - Math.floor(b / 4) - Math.floor((b - Math.floor((b + 8) / 25) + 1) / 3) + 15) % 30;
    const e = (32 + 2 * (b % 4) + 2 * Math.floor(c / 4) - d - (c % 4)) % 7;
    const f = d + e - 7 * Math.floor((a + 11 * d + 22 * e) / 451) + 114;
    return dayNumber(year, Math.floor(f / 31), (f % 31) + 1);
}

// Ostersonntag der orthodoxen Kirchen (julianisch berechnet, 13 Tage Abstand gilt bis 2099)
export function orthodoxEaster(year: number): number {
    const d = (19 * (year % 19) + 15) % 30;
    const e = (2 * (year % 4) + 4 * (year % 7) - d + 34) % 7;
    const f = d + e + 114;
    return dayNumber(year, Math.floor(f / 31), (f % 31) + 1) + 13;
}

export function currentTimeZone(): string {
    try {
        return Intl.DateTimeFormat().resolvedOptions().timeZone || "";
    } catch (e) {
        return "";
    }
}

export function seasonFor(date: Date, zone: string): Season | null {
    const year = date.getFullYear();
    const month = date.getMonth() + 1;
    const day = date.getDate();
    const today = dayNumber(year, month, day);

    if ((month === 12 && day === 31) || (month === 1 && day === 1)) return "newyear";

    const orthodoxJanuary = ORTHODOX_JANUARY.has(zone);
    const orthodox = orthodoxJanuary || ORTHODOX_DECEMBER.has(zone);
    const europe = zone.startsWith("Europe/") && zone !== "Europe/Istanbul";
    const christian = orthodox || europe || zone.startsWith("America/") || OCEANIA.test(zone) ||
        /^Atlantic\/(Reykjavik|Canary|Madeira|Azores|Faroe|Faeroe)$/.test(zone) || zone === "Asia/Manila" || zone === "Africa/Johannesburg";

    if (christian) {
        if (orthodoxJanuary ? month === 1 && (day === 6 || day === 7) : month === 12 && day >= 24 && day <= 26) return "christmas";
        // Karfreitag bis Ostermontag
        const easter = orthodox ? orthodoxEaster(year) : westernEaster(year);
        if (today >= easter - 2 && today <= easter + 1) return "easter";
    }
    if (month === 10 && day === 31 && (NORTH_AMERICA.test(zone) || OCEANIA.test(zone) || HALLOWEEN_EUROPE.has(zone))) return "halloween";
    // Neujahrstag bis Laternenfest
    if (LUNAR.has(zone) && listed(LUNAR_NEW_YEAR, today, 15)) return "lunar";
    if (MOON.has(zone) && listed(MOON_FESTIVAL, today, 1)) return "moon";

    const winter = europe || orthodox || NORTH_AMERICA.test(zone) || WINTER_ASIA.has(zone) || zone === "Atlantic/Reykjavik";
    // 1. Dezember bis Ende Februar
    if (winter && (month === 12 || month <= 2)) return "winter";
    return null;
}
