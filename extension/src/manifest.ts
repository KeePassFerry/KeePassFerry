/* eslint-disable camelcase */
import fs from "fs-extra";
import type PkgType from "../package.json";
import { isPrerelease, isDev, isChrome, port, r } from "../scripts/utils";

type Manifest = chrome.runtime.Manifest;

// Öffentlicher Schlüssel der Entwicklungs-ID pjafpdemjepcjioimoicjogcmkijighm
const DEV_EXTENSION_PUBLIC_KEY =
    // eslint-disable-next-line @stylistic/max-len
    "MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAoR6uwJUTSigMLasfk42bUmKx/7P+Oj4NgBFWnDYkO8J2PCGrO3Gqj7A5TxkCFrnbShPEUSsyJlFz+S4cWs/UX1ip2bw8zkNiej5MJlo3aBt36qFE52RYTvgXQZW+DWo7/2kLaOM2EKq5Ev6IewwndHHLYNrDF/mbwZOXVwupBxaWkIY7s+1COfv1KV1lv6SEYPlSH7EEYVZc4aS+RfJydZxoWN65TQhZgrHRZOYVIM1mNec6Aa44nBj+SjNBEegFV+r/O7SKBzCe7WXtzWh9M8NU2XUc+GPGA+5E73caMB6HzpFghUywDUslOwDiH6b/j6ThGomzfgtRaJ9IzLLc1wIDAQAB";

export async function getManifest() {
    const pkg = (await fs.readJSON(r("package.json"))) as typeof PkgType;
    // update this file to update this manifest.json
    // can also be conditional based on your need
    const manifest: Manifest = {
        manifest_version: 3,
        // Übersetzbar (_locales), damit Browser und Store Name und Beschreibung je Sprache zeigen
        name: isPrerelease ? "__MSG_extNamePrerelease__" : "__MSG_extName__",
        version: pkg.version,
        description: "__MSG_extDescription__",
        default_locale: "en",
        version_name: pkg.version,

        // necessary to omit scripts in 2024 to avoid warning noise in Chrome
        // background: {
        //     service_worker: "dist/background/index.js",
        //     scripts: ["dist/background/index.js"],
        //     type: "module"
        //   } as any, // type error - doesn't support scripts
        background: {
            service_worker: "dist/background/index.js",
            type: "module"
        },
        content_scripts: [{
            // Passkeys: übernimmt navigator.credentials in der Seitenwelt, so früh wie möglich
            all_frames: true,
            matches: ["<all_urls>"],
            js: ["dist/webauthn/index.global.js"],
            run_at: "document_start",
            world: "MAIN"
        } as any, {
            all_frames: true,
            matches: ["<all_urls>"],
            js: [
                "dist/page/index.global.js"
            ],
            run_at: "document_end"
        }
        ],
        icons: {
            "16": "assets/images/16.png",
            "32": "assets/images/32.png",
            "48": "assets/images/48.png",
            "64": "assets/images/64.png",
            "96": "assets/images/96.png",
            "128": "assets/images/128.png"
        },
        action: {
            "default_icon": {
                "16": "assets/images/16.png",
                "32": "assets/images/32.png",
                "48": "assets/images/48.png",
                "64": "assets/images/64.png"
            },
            "default_title": isPrerelease ? "KeePassFerry Prerelease" : "KeePassFerry",
            default_popup: "dist/popup/index.html"
        },
        options_ui: {
            page: "dist/settings/index.html",
            open_in_tab: true
        },
        permissions: [
            "alarms",
            "tabs",
            "contextMenus",
            "storage",
            "clipboardWrite",
            "webNavigation",
            "activeTab",
            "privacy",
            "webRequestAuthProvider", // Supported in Firefox 126+ (https://bugzilla.mozilla.org/show_bug.cgi?id=1820569)
            "webRequest",
            "notifications",
            "idle",
            "nativeMessaging",
            "scripting" // Inhaltsskripte in schon offene Tabs laden (nach Installation/Update)
        ] as any, // type error - doesn't support webRequestAuthProvider

        // As of 2024 host permission management is still chaotic across Firefox and Chrome but if
        // they can ever come up with the promised solution for optional per-site management, we
        // could look into requesting "optional_host_permissions": ["<all_urls>"] and
        // host_permissions to give end users more
        // options for risk management.
        // Nur auf Knopfdruck "Aus Zwischenablage einfügen" angefragt; hält Updates nicht an
        optional_permissions: ["clipboardRead"] as any,

        host_permissions: ["<all_urls>"],

        // http and https only(no file) - otherwise should be identical to <all_urls>
        //host_permissions: ["*://*/*"],

        web_accessible_resources: [
            {
                resources: ["dist/panels/*"],
                matches: ["<all_urls>"]
            }
        ],
        content_security_policy: {
            extension_pages: isDev
                // http://localhost:${port} is required on dev for Vite script to load
                // http://localhost:8099 for Vue devtools connection
                // https://bugzilla.mozilla.org/show_bug.cgi?id=1864284 prevents this from working in Firefox
                ? `script-src 'self' http://localhost:${port} http://localhost:8099`
                : "script-src 'self'" // default FF 106 & Chrome 111
        },
        commands: {
            "_execute_action": {
                "suggested_key": {
                    "default": "Alt+Shift+K"
                }
            },
            "primary-action": {
                "suggested_key": {
                    "default": "Alt+Shift+V"
                },
                "description": "__MSG_KB_shortcut_simple_2_desc__"
            },
            "generate-password": {
                "suggested_key": {
                    "default": "Alt+Shift+G"
                },
                "description": "__MSG_Menu_Button_copyNewPasswordToClipboard_label__"
            },
            "detect-forms": {
                "suggested_key": {
                    "default": "Alt+Shift+M"
                },
                "description": "__MSG_Menu_Button_fillCurrentDocument_label__"
            }
        },
        "browser_specific_settings": {
            "gecko": {
                "id": "keepassferry@keepassferry",
                "strict_min_version": "128.0", // content_scripts world: "MAIN" (Passkeys) ab Firefox 128
                // Erklärung für addons.mozilla.org: keine Daten an den Entwickler (Anfragen gehen nur an besuchte Seiten)
                "data_collection_permissions": { "required": ["none"] }
            } as any
        },
        minimum_chrome_version: "123"
    };

    if (isPrerelease) {
        manifest.version_name += " prerelease";
    }

    if (isChrome) {
        // still necessary to remove this in 2024 to avoid warning noise
        delete manifest.browser_specific_settings;

        // Fester Schlüssel = feste Erweiterungs-ID beim entpackten Laden (muss zu allowed_origins des Native-Messaging-Hosts passen)
        (manifest as any).key = DEV_EXTENSION_PUBLIC_KEY;

        // required in Chromium until bug 40252021/40738001 is fixed. Prohibited in Firefox
        manifest.permissions?.push("offscreen");

        // Panel-Seiten nur unter einer Adresse, die je Browsersitzung wechselt: Websites erkennen die Erweiterung nicht an
        // der festen ID (wie Bitwarden). Firefox vergibt von sich aus eine zufällige
        (manifest.web_accessible_resources as any[]).forEach(entry => (entry.use_dynamic_url = true));
    } else {
        delete manifest.version_name;
        (manifest as any).background = {
            scripts: ["dist/background/index.js"],
            type: "module"
        };
        (manifest as any).action.default_area = "navbar";
    }

    //TODO:f: test if below is possible on Firefox
    // impossible unless https://bugs.chromium.org/p/chromium/issues/detail?id=1198822 is resolved.
    // Until then, all changes to content scripts require a manual browser reload and content page reload.
    // if (isDev) {
    //     // for content script, as browsers will cache them for each reload,
    //     // we use a background script to always inject the latest version
    //     // see src/background/contentScriptHMR.ts
    //     delete manifest.content_scripts;
    //     //manifest.permissions?.push("webNavigation");
    // }

    return manifest;
}
