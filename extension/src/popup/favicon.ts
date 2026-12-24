import { loadPageImage } from "../common/pageImage";

async function sleep(milliseconds: number) {
    return new Promise(resolve => window.setTimeout(resolve, milliseconds));
}

// Website-Symbol als PNG (Base64 ohne Präfix); undefined, wenn es nicht geht
export async function fetchFavicon(url: string, pageUrl: string): Promise<string> {
    if (!url) return undefined;
    let objectUrl: string;
    try {
        objectUrl = URL.createObjectURL(await loadPageImage(url, pageUrl));
        const img = new Image();
        await new Promise<void>((resolve, reject) => {
            img.onload = () => resolve();
            img.onerror = () => reject(new Error("favicon not loadable"));
            img.src = objectUrl;
        });
        const canvas = document.createElement("canvas");
        canvas.width = img.width;
        canvas.height = img.height;
        canvas.getContext("2d").drawImage(img, 0, 0);
        return canvas.toDataURL("image/png").substring("data:image/png;base64,".length);
    } catch {
        return undefined;
    } finally {
        if (objectUrl) URL.revokeObjectURL(objectUrl);
    }
}

// Website-Symbol des aktiven Tabs und die Adresse der Seite, zu der es gehört
export async function getFaviconSource(): Promise<{ favIconUrl: string; pageUrl: string }> {
    for (let i = 0; i < 45; i++) {
        const tab = (await chrome.tabs.query({ active: true, currentWindow: true }))[0];
        if (tab) {
            return { favIconUrl: tab.favIconUrl, pageUrl: tab.url };
        }
        await sleep(1000);
    }
    return null;
}
