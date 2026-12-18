import type { ResultWrapper } from "./pluginClient";
import { FerryLog } from "../common/Logger";
import { browserName } from "../common/browserName";
import { FerryChannelClient, BrowserFerryChannelStore } from "./FerryChannel";

/*
NativeSession.ts verwaltet die Verbindung zum KeePass-Plugin über Native Messaging:
Erweiterung <-> KeePassFerryHost.exe (stdin/stdout) <-> Named Pipe <-> Plugin.

Der Host meldet seinen Zustand mit eigenen Nachrichten:
  {"keepassferryHost": "connected"}     Pipe zu KeePass offen
  {"keepassferryHost": "disconnected"}  KeePass läuft nicht oder hat die Verbindung beendet
  {"keepassferryHost": "chunk", id, index, count, data}  Teil einer Nachricht über 1 MB (Base64)
Alles andere sind Nachrichten des verschlüsselten Kanals (FerryChannel.ts). Nach dem Handshake
laufen darüber unveränderte JSON-RPC-Nachrichten; Kees alte SRP-Kopplung wird hier nicht mehr benutzt.
*/

export const NATIVE_HOST_NAME = "keepassferry";

const RECONNECT_DELAY_MS = 5000;
// Gestoppte Erstkopplung in chrome.storage.session (überdauert einen Neustart des Service Workers, endet mit dem Browser)
const PAIRING_STOP_KEY = "ferryPairingStopped";

export interface NativeSessionCallbacks {
    onOpening: () => boolean;
    onOpen: (serverFeatures: string[]) => void;
    onClose: () => void;
    onMessage: (obj: any) => void;
    onPairingCode: (code: string) => void;
    onProblem: (kind: "denied" | "needsUnlock" | "serverKeyChanged" | "pairingNeedsUpdate" | "otherChannel" | "error") => void;
    clientFeatures: () => string[];
}


// Entpackt geladene Entwicklerversion im Namen kennzeichnen (Optionen in KeePass: welche Kopplung ist welche)
let installVariant: Promise<string> = null;
function clientName(): Promise<string> {
    installVariant ??= Promise.resolve()
        .then(() => chrome.management.getSelf())
        .then(self => (self.installType === "development" ? ", dev" : ""))
        .catch(() => "");
    return installVariant.then(variant => "KeePassFerry (" + (browserName() ?? "Browser") + variant + ")");
}

export class NativeSessionManager {
    private port: chrome.runtime.Port = null;
    private channel: FerryChannelClient = null;
    private readonly store = new BrowserFerryChannelStore();
    private keePassConnected = false;
    // Host hat KeePass.exe gefunden und kann es starten (ältere Hosts melden das nicht)
    private hostCanStartKeePass = false;
    private reconnectTimer: number = null;
    private chunks = new Map<number, string[]>();
    private _features: string[] = [];
    private callbacks: Record<string, (resultWrapper: Partial<ResultWrapper>) => void> = {};

    public connectionProhibitedUntil = new Date(0);
    // Prüfcode, solange KeePass auf die Bestätigung der Kopplung wartet
    private pendingPairingCode: string = null;
    // Erstkopplung abgelehnt ("denied") oder Datenbank blieb gesperrt ("unlock"): kein neuer Versuch von selbst,
    // erst über "Erneut verbinden" (retryPairing) oder nach einem Neustart der Erweiterung
    private pairingStopped: "denied" | "unlock" | "wait" = null;
    // Ruhezeit nach einer Ablehnung: ab dann nimmt KeePass wieder eine Kopplung an (ms seit 1970, 0 = unbekannt)
    private pairingRetryAt = 0;
    public lastHostError: string = null;

    constructor(private cb: NativeSessionCallbacks) {}

    public isActive() {
        return this.port !== null && this.keePassConnected && !!this.channel?.isReady;
    }

    public features() {
        return this.isActive() ? this._features : [];
    }

    public setClaimedFeatures(features: string[]) {
        this._features = features;
    }

    public registerCallback(
        requestId: number,
        callback: (resultWrapper: Partial<ResultWrapper>) => void
    ) {
        this.callbacks[requestId] = callback;
    }

    public invokeCallback(requestId: number, resultWrapper: Partial<ResultWrapper>) {
        if (this.callbacks[requestId] != null) this.callbacks[requestId](resultWrapper);
    }

    public unregisterCallback(requestId: number) {
        delete this.callbacks[requestId];
    }

    // KeePass ist auf den anderen Kanal eingestellt (Vorabversion ↔ normale Erweiterung)
    private otherChannel = false;

    startup() {
        // Wurde die Kopplung vor einem Neustart des Service Workers gestoppt, nicht von selbst erneut fragen
        const restore = chrome.storage.session?.get(PAIRING_STOP_KEY).catch(() => undefined) ?? Promise.resolve(undefined);
        restore.then(r => {
            const saved = r?.[PAIRING_STOP_KEY];
            if (saved && !this.pairingStopped && !this.port) {
                this.pairingStopped = saved.reason;
                this.pairingRetryAt = saved.retryAt ?? 0;
                FerryLog.info("Pairing stays stopped after a restart: " + saved.reason);
            }
            this.connectHost();
        });
    }

    private setPairingStopped(reason: "denied" | "unlock" | "wait", retryAt: number) {
        this.pairingStopped = reason;
        this.pairingRetryAt = retryAt;
        const store = chrome.storage.session;
        if (!store) return;
        (reason ? store.set({ [PAIRING_STOP_KEY]: { reason, retryAt } }) : store.remove(PAIRING_STOP_KEY)).catch(() => undefined);
    }

    private connectHost() {
        this.reconnectTimer = null;
        if (this.port) return;
        // Gestoppte Kopplung: kein Host, kein Timer, bis "Erneut verbinden"
        if (this.pairingStopped) return;
        if (this.connectionProhibitedUntil.getTime() > Date.now()) {
            this.scheduleReconnect();
            return;
        }

        FerryLog.debug("Connecting to native messaging host");
        try {
            this.port = chrome.runtime.connectNative(NATIVE_HOST_NAME);
        } catch (ex) {
            this.lastHostError = String(ex);
            FerryLog.warn("Native messaging host could not be started: " + ex);
            this.port = null;
            this.scheduleReconnect();
            return;
        }

        const port = this.port;
        port.onMessage.addListener(msg => this.receive(msg));
        port.onDisconnect.addListener(() => {
            // lastError muss gelesen werden, sonst meldet Chromium einen unbehandelten Fehler; Firefox nennt den Grund in port.error
            const error = chrome.runtime.lastError?.message ?? (port as { error?: Error }).error?.message;
            if (this.port !== port) return;
            this.lastHostError = error ?? null;
            FerryLog.warn("Native messaging host disconnected" + (error ? ": " + error : ""));
            this.port = null;
            this.setKeePassDisconnected();
            this.scheduleReconnect();
        });
    }

    private scheduleReconnect() {
        if (this.reconnectTimer !== null || this.pairingStopped) return;
        const wait = Math.max(RECONNECT_DELAY_MS, this.connectionProhibitedUntil.getTime() - Date.now());
        this.reconnectTimer = self.setTimeout(() => this.connectHost(), wait);
    }

    private receive(msg: any) {
        if (!msg) return;
        const hostStatus = msg.keepassferryHost;
        if (hostStatus === undefined) {
            this.channel?.handle(msg);
            return;
        }

        // Der Host läuft, ein früherer Startfehler ist erledigt
        this.lastHostError = null;
        switch (hostStatus) {
            case "connected":
                if (this.channel) return;
                if (!this.cb.onOpening()) return;
                this.startChannel();
                break;
            case "disconnected":
                this.setKeePassDisconnected();
                break;
            case "chunk":
                this.receiveChunk(msg);
                break;
            case "canStartKeePass":
                this.hostCanStartKeePass = true;
                break;
            default:
                FerryLog.warn("Unknown native host status: " + hostStatus);
        }
    }

    // Verschlüsselten Kanal aufbauen (Handshake, ggf. Erstkopplung mit Prüfcode)
    private startChannel() {
        const channel = new FerryChannelClient(this.store, {
            send: frame => {
                try {
                    this.port?.postMessage(frame);
                } catch (ex) {
                    FerryLog.warn("Failed to send a native message: " + ex);
                }
            },
            onPairingCode: code => {
                this.setPairingStopped(null, 0);
                this.pendingPairingCode = code;
                this.cb.onPairingCode(code);
            },
            onReady: features => {
                if (this.channel !== channel) return;
                this.pendingPairingCode = null;
                this.otherChannel = false;
                this.setPairingStopped(null, 0);
                FerryLog.info("Secure channel to KeePass established");
                this.keePassConnected = true;
                this._features = features;
                this.cb.onOpen(features);
            },
            onMessage: text => {
                if (this.channel !== channel) return;
                this.cb.onMessage({ protocol: "jsonrpc", jsonrpc: text, encryptionNotRequired: true });
            },
            onDenied: (reason, seconds) => {
                // Abgelehnt oder Entsperren abgebrochen: nicht von selbst erneut fragen (KeePass würde sonst immer wieder
                // eine Abfrage zeigen), erst über "Erneut verbinden"
                // "wait": KeePass nimmt kurz nach einer Ablehnung keine neue Kopplung dieses Browsers an
                const stopped = reason === "unlock" || reason === "wait" ? reason : "denied";
                // Nach einer Ablehnung im Dialog beginnt die Ruhezeit von 2 Minuten; bei "wait" nennt KeePass die Restzeit
                this.setPairingStopped(
                    stopped,
                    reason === "wait" && seconds > 0 ? Date.now() + seconds * 1000 : stopped === "denied" ? Date.now() + 120000 : 0
                );
                FerryLog.warn("KeePass declined the pairing: " + stopped);
                this.cb.onProblem(reason === "unlock" ? "needsUnlock" : "denied");
                this.closeSession();
            },
            onSecurityError: reason => {
                FerryLog.error("Secure channel error: " + reason);
                if (reason.includes("SERVER_KEY_CHANGED") || reason.includes("SERVER_UNKNOWN")) {
                    // Möglicher Angriff oder neu eingerichtetes KeePass: nicht automatisch weiterverbinden
                    this.connectionProhibitedUntil = new Date(Date.now() + 24 * 3600 * 1000);
                    this.cb.onProblem("serverKeyChanged");
                } else if (reason.includes("OTHER_CHANNEL")) {
                    // KeePass nimmt die andere Erweiterung (Vorabversion ↔ normale): stumm bleiben, ab und zu nachsehen
                    this.otherChannel = true;
                    this.connectionProhibitedUntil = new Date(Date.now() + 30000);
                    this.cb.onProblem("otherChannel");
                } else if (reason.includes("PAIRING_NEEDS_PLUGIN_UPDATE")) {
                    // Erst nach einem Plugin-Update erneut versuchen (KeePass-Neustart verbindet ohnehin neu)
                    this.connectionProhibitedUntil = new Date(Date.now() + 10 * 60 * 1000);
                    this.cb.onProblem("pairingNeedsUpdate");
                } else {
                    this.connectionProhibitedUntil = new Date(Date.now() + 10000);
                    this.cb.onProblem("error");
                }
                this.closeSession();
            }
        });
        this.channel = channel;
        clientName()
            .then(name => (this.channel === channel ? channel.start(name, this.cb.clientFeatures()) : undefined))
            .catch(e => {
                FerryLog.error("Could not start secure channel: " + e);
                this.closeSession();
            });
    }

    private receiveChunk(msg: { id: number; index: number; count: number; data: string }) {
        let parts = this.chunks.get(msg.id);
        if (!parts) {
            parts = new Array<string>(msg.count);
            this.chunks.set(msg.id, parts);
        }
        parts[msg.index] = msg.data;
        for (let i = 0; i < msg.count; i++) {
            if (parts[i] === undefined) return;
        }
        this.chunks.delete(msg.id);

        const byteParts = parts.map(p => Uint8Array.from(atob(p), c => c.charCodeAt(0)));
        const total = byteParts.reduce((sum, b) => sum + b.length, 0);
        const bytes = new Uint8Array(total);
        let offset = 0;
        for (const b of byteParts) {
            bytes.set(b, offset);
            offset += b.length;
        }
        let obj;
        try {
            obj = JSON.parse(new TextDecoder("utf-8").decode(bytes));
        } catch (ex) {
            FerryLog.error("Could not parse chunked message from native host: " + ex);
            return;
        }
        this.channel?.handle(obj);
    }

    private setKeePassDisconnected() {
        this.pendingPairingCode = null;
        this.chunks.clear();
        this.channel?.close();
        this.channel = null;
        if (!this.keePassConnected) return;
        this.keePassConnected = false;
        this.callbacks = {};
        FerryLog.debug("Native connection to KeePass closed");
        this.cb.onClose();
    }

    // Host bitten, KeePass den Vordergrund zu erlauben (für die Windows-Hello-Abfrage)
    allowKeePassForeground() {
        try {
            this.port?.postMessage({ keepassferryHost: "allowForeground" });
        } catch (ex) {
            FerryLog.debug("allowForeground failed: " + ex);
        }
    }

    // Nach "KeePass starten" gleich entsperren lassen, sobald KeePass verbunden und noch gesperrt ist (2 min gültig)
    private unlockAfterStartUntil = 0;

    takeUnlockAfterStart(): boolean {
        const due = Date.now() < this.unlockAfterStartUntil;
        this.unlockAfterStartUntil = 0;
        return due;
    }

    // Host bitten, KeePass zu starten (nur auf Klick im Popup)
    startKeePass() {
        this.unlockAfterStartUntil = Date.now() + 120000;
        try {
            this.port?.postMessage({ keepassferryHost: "startKeePass" });
        } catch (ex) {
            FerryLog.debug("startKeePass failed: " + ex);
        }
    }

    // JSON-RPC-Text über den verschlüsselten Kanal senden
    sendMessage(data: string) {
        if (!this.port || !this.channel?.isReady) {
            FerryLog.warn("Secure channel not ready; message dropped");
            return;
        }
        this.channel.send(data).catch(ex => FerryLog.error("Failed to send over secure channel: " + ex));
    }

    // Zustand für die Einstellungsseite
    async status() {
        return {
            hostRunning: this.port !== null,
            canStartKeePass: this.port !== null && this.hostCanStartKeePass,
            connected: this.isActive(),
            paired: await this.store.isPaired(),
            pairingCode: this.isActive() ? null : this.pendingPairingCode,
            pairingStopped: this.isActive() ? null : this.pairingStopped,
            // Handshake läuft, KeePass hat noch nicht geantwortet (z. B. wartet auf die Entsperr-Abfrage)
            connecting: !this.isActive() && this.channel !== null && !this.pendingPairingCode,
            pairingRetryAt: this.pairingRetryAt > Date.now() ? this.pairingRetryAt : 0,
            blockedUntil: this.pairingStopped || this.otherChannel ? 0
                : this.connectionProhibitedUntil.getTime() > Date.now() ? this.connectionProhibitedUntil.getTime() : 0,
            hostError: this.lastHostError,
            otherChannel: this.otherChannel
        };
    }

    // "Erneut verbinden" nach abgelehnter Kopplung oder gesperrter Datenbank
    retryPairing() {
        FerryLog.info("Pairing retried by the user");
        this.setPairingStopped(null, 0);
        this.connectionProhibitedUntil = new Date(0);
        this.closeSession();
        if (this.reconnectTimer !== null) {
            clearTimeout(this.reconnectTimer);
            this.reconnectTimer = null;
        }
        this.connectHost();
    }

    // Kopplung zurücksetzen und sofort neu verbinden (KeePass fragt dann erneut mit Prüfcode)
    async resetPairing() {
        await this.store.reset();
        this.setPairingStopped(null, 0);
        this.connectionProhibitedUntil = new Date(0);
        this.closeSession();
        if (this.reconnectTimer !== null) {
            clearTimeout(this.reconnectTimer);
            this.reconnectTimer = null;
        }
        this.connectHost();
    }

    // Beendet die Sitzung; der Host wird neu gestartet und baut eine frische Pipe-Verbindung auf
    closeSession() {
        if (this.port) {
            const port = this.port;
            this.port = null;
            try {
                port.disconnect();
            } catch (ex) {
                // Port war schon getrennt
            }
        }
        this.setKeePassDisconnected();
        this.scheduleReconnect();
    }
}
