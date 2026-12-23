// Zeigt unter dem Formular, welche Werte angekommen sind (auch in durchsichtigen Feldern). Ohne localStorage, damit es in
// einer Sandbox läuft
setInterval(() => {
    const namen = { benutzer: "Benutzername", passwort: "Passwort", otp: "Einmalcode", kdnr: "Kundennummer" };
    const da = Object.keys(namen).filter(id => document.getElementById(id)?.value).map(id => namen[id]);
    document.getElementById("angekommen").textContent = da.length ? da.join(", ") : "nichts";
}, 200);
document.getElementById("formular").addEventListener("submit", e => e.preventDefault());
