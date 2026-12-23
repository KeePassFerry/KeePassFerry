// Normale Erweiterung oder "KeePassFerry Prerelease" (Build-Schalter VITE_KEE_CHANNEL=prerelease)
export const IS_PRERELEASE = typeof __PRERELEASE__ !== "undefined" && __PRERELEASE__;
export const APP_NAME = IS_PRERELEASE ? "KeePassFerry Prerelease" : "KeePassFerry";
