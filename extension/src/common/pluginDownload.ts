import { RECOMMENDED_PLUGIN_VERSION } from "./FeatureFlags";

// Release mit genau dem Plugin, das zu dieser Erweiterung gehört (auch bei "KeePassFerry Prerelease")
const REPOSITORY = "https://github.com/KeePassFerry/KeePassFerry";
export const PLUGIN_SETUP_URL = `${REPOSITORY}/releases/download/v${RECOMMENDED_PLUGIN_VERSION}/KeePassFerry-Setup.exe`;
export const PLUGIN_RELEASE_PAGE = `${REPOSITORY}/releases/tag/v${RECOMMENDED_PLUGIN_VERSION}`;

// Willkommensseite mit Download und Anleitung
export const WELCOME_PAGE = "/dist/install-notes/index.html";
