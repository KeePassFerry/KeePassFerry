// Anmeldung einer Website, die in einer anderen Website eingebettet ist (foreignEmbedding.ts)
export interface Embedding {
    // Website der Anmeldung (Frame)
    site: string;
    // Website in der Adressleiste
    top: string;
}
