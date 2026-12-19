// userVerification der Website ("required", "preferred" = Standard, "discouraged" = nicht erwünscht):
// Kennzeichen UV melden außer bei "discouraged"
export function userVerifiedFor(userVerification: unknown): boolean {
    return userVerification !== "discouraged";
}
