/*
pageImage.ts: Bilder laden, deren Adresse eine Website vorgibt (QR-Code auf der Seite, Website-Symbol).
Cookies nur bei derselben Herkunft wie die Seite und nur ohne Weiterleitung, sonst Abruf ohne Cookies.
*/
export async function loadPageImage(src: string, pageUrl: string): Promise<Blob> {
    if (sameOrigin(src, pageUrl)) {
        try {
            const res = await fetch(src, { credentials: "include", redirect: "error" });
            return await res.blob();
        } catch {
            // Weiterleitung oder nicht erreichbar: weiter ohne Cookies
        }
    }
    const res = await fetch(src, { credentials: "omit" });
    return await res.blob();
}

function sameOrigin(src: string, pageUrl: string): boolean {
    try {
        const { origin } = new URL(src);
        return origin !== "null" && origin === new URL(pageUrl).origin;
    } catch {
        return false;
    }
}
