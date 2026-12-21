import { IS_PRERELEASE } from "./edition";
import { RECOMMENDED_PLUGIN_VERSION } from "./FeatureFlags";

const REPOSITORY = "https://github.com/KeePassFerry/KeePassFerry";
// Normale Erweiterung: fester Starter, der das Setup des neuesten normalen Releases lädt und prüft;
// "KeePassFerry Prerelease": Setup genau der Version, die zu dieser Erweiterung gehört
export const PLUGIN_SETUP_URL = IS_PRERELEASE
    ? `${REPOSITORY}/releases/download/v${RECOMMENDED_PLUGIN_VERSION}/KeePassFerry-Setup.exe`
    : `${REPOSITORY}/releases/latest/download/KeePassFerry-Installer.exe`;
export const PLUGIN_RELEASE_PAGE = `${REPOSITORY}/releases/tag/v${RECOMMENDED_PLUGIN_VERSION}`;

// Willkommensseite mit Download und Anleitung
export const WELCOME_PAGE = "/dist/install-notes/index.html";
