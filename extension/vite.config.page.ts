import { defineConfig } from "vite";
import { sharedConfig } from "./vite.config";
import { isPrerelease, isDev, r } from "./scripts/utils";
import packageJson from "./package.json";

// bundling the content script using Vite
export default defineConfig({
    ...sharedConfig,
    define: {
        "__DEV__": isDev,
        "__PRERELEASE__": isPrerelease,
        // https://github.com/vitejs/vite/issues/9320
        // https://github.com/vitejs/vite/issues/9186
        "process.env.NODE_ENV": JSON.stringify(isDev ? "development" : "production")
    },
    // esbuild: {
    //     minifyIdentifiers: false,
    //     minifySyntax: false,
    //     minifyWhitespace: true,
    // },
    build: {
        watch: isDev
            ? {}
            : undefined,
        outDir: r("extension/dist/page"),
        cssCodeSplit: false,
        emptyOutDir: false,
        sourcemap: isDev ? "inline" : false,
        lib: {
            entry: r("src/page/page.ts"),
            name: packageJson.name,
            formats: ["iife"]
        },
        rollupOptions: {
            output: {
                entryFileNames: "index.global.js",
                extend: true
            }
        },
        reportCompressedSize: false,
        // Verkleinert: das Skript läuft in jedem Tab und iframe (Quellcode für die Firefox-Prüfung liegt bei)
        minify: !isDev
    }
});
