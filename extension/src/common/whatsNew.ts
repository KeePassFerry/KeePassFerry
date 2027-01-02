/*
whatsNew.ts: Neuerungen je Version für die Ansicht "Neuigkeiten und Tipps" im Popup (neueste Version aufgeklappt,
frühere zugeklappt) und den einmaligen Hinweis nach einem Update.
Pro Release 2–5 Punkte in Alltagssprache (Texte in _locales, Schlüssel ferry_news_<version>_<n>_title/_text);
die vollständige Liste steht im CHANGELOG. Ohne Eintrag für die installierte Version erscheint kein Hinweis.
*/

export type NewsIcon = "shield-check" | "wand" | "key" | "sparkles" | "trash" | "lock" | "text-plus" | "refresh" | "shield-lock" | "fingerprint" | "clock" | "database";

export interface NewsItem {
    icon: NewsIcon;
    // Schlüssel ohne _title/_text
    key: string;
}

// Neueste Version zuerst
export const WHATS_NEW: { version: string; items: NewsItem[] }[] = [
    {
        version: "1.0.65",
        items: [
            { icon: "shield-check", key: "ferry_news_1_0_65_1" },
            { icon: "sparkles", key: "ferry_news_1_0_65_2" },
            { icon: "refresh", key: "ferry_news_1_0_65_3" }
        ]
    },
    {
        version: "1.0.64",
        items: [
            { icon: "fingerprint", key: "ferry_news_1_0_64_1" },
            { icon: "clock", key: "ferry_news_1_0_64_2" }
        ]
    },
    {
        version: "1.0.63",
        items: [
            { icon: "fingerprint", key: "ferry_news_1_0_63_1" },
            { icon: "database", key: "ferry_news_1_0_63_2" }
        ]
    },
    {
        version: "1.0.62",
        items: [
            { icon: "key", key: "ferry_news_1_0_62_1" },
            { icon: "clock", key: "ferry_news_1_0_62_2" },
            { icon: "wand", key: "ferry_news_1_0_62_3" },
            { icon: "trash", key: "ferry_news_1_0_62_4" }
        ]
    },
    {
        version: "1.0.61",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_61_1" }
        ]
    },
    {
        version: "1.0.60",
        items: [
            { icon: "key", key: "ferry_news_1_0_60_1" },
            { icon: "sparkles", key: "ferry_news_1_0_60_2" }
        ]
    },
    {
        version: "1.0.59",
        items: [
            { icon: "shield-check", key: "ferry_news_1_0_59_1" },
            { icon: "sparkles", key: "ferry_news_1_0_59_2" },
            { icon: "wand", key: "ferry_news_1_0_59_3" }
        ]
    },
    {
        version: "1.0.58",
        items: [
            { icon: "fingerprint", key: "ferry_news_1_0_58_1" },
            { icon: "clock", key: "ferry_news_1_0_58_2" },
            { icon: "wand", key: "ferry_news_1_0_58_3" }
        ]
    },
    {
        version: "1.0.57",
        items: [
            { icon: "fingerprint", key: "ferry_news_1_0_57_1" },
            { icon: "wand", key: "ferry_news_1_0_57_2" }
        ]
    },
    {
        version: "1.0.56",
        items: [
            { icon: "shield-check", key: "ferry_news_1_0_56_1" },
            { icon: "key", key: "ferry_news_1_0_56_2" }
        ]
    },
    {
        version: "1.0.55",
        items: [
            { icon: "shield-check", key: "ferry_news_1_0_55_1" },
            { icon: "clock", key: "ferry_news_1_0_55_2" },
            { icon: "lock", key: "ferry_news_1_0_55_3" }
        ]
    },
    {
        version: "1.0.54",
        items: [
            { icon: "shield-check", key: "ferry_news_1_0_54_1" },
            { icon: "refresh", key: "ferry_news_1_0_54_2" },
            { icon: "text-plus", key: "ferry_news_1_0_54_3" }
        ]
    },
    {
        version: "1.0.53",
        items: [
            { icon: "refresh", key: "ferry_news_1_0_53_1" },
            { icon: "sparkles", key: "ferry_news_1_0_53_2" },
            { icon: "wand", key: "ferry_news_1_0_53_3" }
        ]
    },
    {
        version: "1.0.52",
        items: [
            { icon: "lock", key: "ferry_news_1_0_52_2" },
            { icon: "shield-check", key: "ferry_news_1_0_52_3" },
            { icon: "refresh", key: "ferry_news_1_0_52_4" }
        ]
    },
    {
        version: "1.0.51",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_51_1" },
            { icon: "shield-lock", key: "ferry_news_1_0_51_2" },
            { icon: "sparkles", key: "ferry_news_1_0_51_3" }
        ]
    },
    {
        version: "1.0.50",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_50_1" },
            { icon: "shield-check", key: "ferry_news_1_0_50_2" }
        ]
    },
    {
        version: "1.0.49",
        items: [
            { icon: "lock", key: "ferry_news_1_0_49_1" },
            { icon: "database", key: "ferry_news_1_0_49_2" },
            { icon: "text-plus", key: "ferry_news_1_0_49_3" },
            { icon: "sparkles", key: "ferry_news_1_0_49_4" }
        ]
    },
    {
        version: "1.0.48",
        items: [
            { icon: "refresh", key: "ferry_news_1_0_48_1" },
            { icon: "wand", key: "ferry_news_1_0_48_2" },
            { icon: "sparkles", key: "ferry_news_1_0_48_3" }
        ]
    },
    {
        version: "1.0.47",
        items: [
            { icon: "shield-lock", key: "ferry_news_1_0_47_1" },
            { icon: "key", key: "ferry_news_1_0_47_2" },
            { icon: "text-plus", key: "ferry_news_1_0_47_3" }
        ]
    },
    {
        version: "1.0.46",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_46_1" },
            { icon: "text-plus", key: "ferry_news_1_0_46_2" },
            { icon: "wand", key: "ferry_news_1_0_46_3" }
        ]
    },
    {
        version: "1.0.45",
        items: [
            { icon: "wand", key: "ferry_news_1_0_45_1" },
            { icon: "shield-lock", key: "ferry_news_1_0_45_2" },
            { icon: "lock", key: "ferry_news_1_0_45_3" }
        ]
    },
    {
        version: "1.0.44",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_44_1" },
            { icon: "key", key: "ferry_news_1_0_44_2" },
            { icon: "sparkles", key: "ferry_news_1_0_44_3" }
        ]
    },
    {
        version: "1.0.43",
        items: [
            { icon: "wand", key: "ferry_news_1_0_43_1" },
            { icon: "key", key: "ferry_news_1_0_43_2" }
        ]
    },
    {
        version: "1.0.42",
        items: [
            { icon: "shield-lock", key: "ferry_news_1_0_42_1" },
            { icon: "clock", key: "ferry_news_1_0_42_2" },
            { icon: "text-plus", key: "ferry_news_1_0_42_3" },
            { icon: "key", key: "ferry_news_1_0_42_4" }
        ]
    },
    {
        version: "1.0.41",
        items: [{ icon: "key", key: "ferry_news_1_0_41_1" }]
    },
    {
        version: "1.0.40",
        items: [
            { icon: "shield-lock", key: "ferry_news_1_0_40_1" },
            { icon: "lock", key: "ferry_news_1_0_40_2" }
        ]
    },
    {
        version: "1.0.39",
        items: [{ icon: "clock", key: "ferry_news_1_0_39_1" }]
    },
    {
        version: "1.0.38",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_38_1" },
            { icon: "wand", key: "ferry_news_1_0_38_2" },
            { icon: "database", key: "ferry_news_1_0_38_3" }
        ]
    },
    {
        version: "1.0.37",
        items: [
            { icon: "fingerprint", key: "ferry_news_1_0_37_1" },
            { icon: "database", key: "ferry_news_1_0_37_2" }
        ]
    },
    {
        version: "1.0.36",
        items: [{ icon: "key", key: "ferry_news_1_0_36_1" }]
    },
    {
        version: "1.0.35",
        items: [
            { icon: "refresh", key: "ferry_news_1_0_35_1" },
            { icon: "text-plus", key: "ferry_news_1_0_35_2" }
        ]
    },
    {
        version: "1.0.34",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_34_1" }
        ]
    },
    {
        version: "1.0.33",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_33_1" }
        ]
    },
    {
        version: "1.0.32",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_32_1" },
            { icon: "shield-check", key: "ferry_news_1_0_32_2" }
        ]
    },
    {
        version: "1.0.31",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_31_1" }
        ]
    },
    {
        version: "1.0.30",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_30_1" }
        ]
    },
    {
        version: "1.0.29",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_29_1" }
        ]
    },
    {
        version: "1.0.28",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_28_1" }
        ]
    },
    {
        version: "1.0.27",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_27_1" }
        ]
    },
    {
        version: "1.0.26",
        items: [
            { icon: "sparkles", key: "ferry_news_1_0_26_1" }
        ]
    },
    {
        version: "1.0.25",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_25_1" },
            { icon: "sparkles", key: "ferry_news_1_0_25_2" }
        ]
    },
    {
        version: "1.0.24",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_24_1" },
            { icon: "shield-check", key: "ferry_news_1_0_24_2" }
        ]
    },
    {
        version: "1.0.22",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_22_1" },
            { icon: "key", key: "ferry_news_1_0_22_2" },
            { icon: "database", key: "ferry_news_1_0_22_3" }
        ]
    },
    {
        version: "1.0.21",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_21_1" },
            { icon: "key", key: "ferry_news_1_0_21_2" }
        ]
    },
    {
        version: "1.0.20",
        items: [
            { icon: "wand", key: "ferry_news_1_0_20_1" },
            { icon: "clock", key: "ferry_news_1_0_20_2" },
            { icon: "shield-check", key: "ferry_news_1_0_20_3" }
        ]
    },
    {
        version: "1.0.19",
        items: [
            { icon: "key", key: "ferry_news_1_0_19_1" },
            { icon: "database", key: "ferry_news_1_0_19_2" },
            { icon: "lock", key: "ferry_news_1_0_19_3" }
        ]
    },
    {
        version: "1.0.18",
        items: [
            { icon: "clock", key: "ferry_news_1_0_18_1" },
            { icon: "wand", key: "ferry_news_1_0_18_2" },
            { icon: "sparkles", key: "ferry_news_1_0_18_3" }
        ]
    },
    {
        version: "1.0.17",
        items: [
            { icon: "database", key: "ferry_news_1_0_17_1" },
            { icon: "wand", key: "ferry_news_1_0_17_2" },
            { icon: "key", key: "ferry_news_1_0_17_3" }
        ]
    },
    {
        version: "1.0.16",
        items: [
            { icon: "refresh", key: "ferry_news_1_0_16_1" },
            { icon: "key", key: "ferry_news_1_0_16_2" }
        ]
    },
    {
        version: "1.0.15",
        items: [
            { icon: "shield-check", key: "ferry_news_1_0_15_1" },
            { icon: "clock", key: "ferry_news_1_0_15_4" },
            { icon: "wand", key: "ferry_news_1_0_15_2" },
            { icon: "database", key: "ferry_news_1_0_15_5" },
            { icon: "key", key: "ferry_news_1_0_15_3" }
        ]
    },
    {
        version: "1.0.14",
        items: [
            { icon: "trash", key: "ferry_news_1_0_14_1" },
            { icon: "fingerprint", key: "ferry_news_1_0_14_2" },
            { icon: "lock", key: "ferry_news_1_0_14_3" }
        ]
    },
    {
        version: "1.0.13",
        items: [
            { icon: "text-plus", key: "ferry_news_1_0_13_1" },
            { icon: "refresh", key: "ferry_news_1_0_13_2" },
            { icon: "shield-lock", key: "ferry_news_1_0_13_3" }
        ]
    }
];

export const NEWS_SEEN_KEY = "ferryNewsSeen";

export function currentVersion(): string {
    return chrome.runtime.getManifest().version;
}

export function newsFor(version: string): NewsItem[] {
    return WHATS_NEW.find(v => v.version === version)?.items ?? null;
}

// Neuigkeiten der installierten Version, solange sie noch nicht angesehen oder ausgeblendet wurden
export async function unseenNews(): Promise<{ version: string; items: NewsItem[] }> {
    const version = currentVersion();
    const items = newsFor(version);
    if (!items?.length) return null;
    try {
        const r = await chrome.storage.local.get(NEWS_SEEN_KEY);
        if (r?.[NEWS_SEEN_KEY] === version) return null;
    } catch (e) {
        return null;
    }
    return { version, items };
}

export async function markNewsSeen() {
    try {
        await chrome.storage.local.set({ [NEWS_SEEN_KEY]: currentVersion() });
    } catch (e) {
        // ohne Merken
    }
}
