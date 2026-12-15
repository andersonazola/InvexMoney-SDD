import { HTTPClient } from "./client";

const mercadoAPI = {
    indicadores: () => HTTPClient.get("/Mercado/Indicadores"),
    destaques: () => HTTPClient.get("/Mercado/Destaques"),
    buscarAtivos: (termo) => HTTPClient.get("/Mercado/Buscar", { params: { termo } }),
    ultimoRelatorio: () => HTTPClient.get("/Relatorio/UltimoRelatorio"),
    gerarRelatorio: () => HTTPClient.get("/Relatorio/GerarRelatorio"),
};

export default mercadoAPI;
