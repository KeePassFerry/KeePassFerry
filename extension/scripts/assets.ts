import {promises as fsp} from "fs";
import fsSync from "node:fs";
import { r, log, isPrerelease } from "./utils";

export async function writeAssets(): Promise<void> {
  const outputDir = r("extension/assets/");
  if (!fsSync.existsSync(outputDir)) {
    await fsp.mkdir(outputDir);
  }
  //TODO:f: some fonts and images are only needed within dist and vite seems to
  //auto copy those to dist/assets so might want to filter for only image icons, for e.g.
  await fsp.cp(r("src/assets/"), `${outputDir}`, {recursive: true});
  // Vorabversion: orangefarbene Symbole statt der blauen (gleiche Dateinamen, alle Pfade bleiben)
  if (isPrerelease) await fsp.cp(r("src/assets-prerelease/"), `${outputDir}`, {recursive: true});
  log("PRE", "write assets done");
}

writeAssets();
