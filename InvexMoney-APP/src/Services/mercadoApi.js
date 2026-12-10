import {HTTPClient} from "./client";


const mercadoAPI = {
    destaques: () => HTTPClient.get("/Brapi/DestaquesDoDia"),
    selic: () => HTTPClient.get("/BancoCentral/ObterSelic"),
    ipca: () => HTTPClient.get("/BancoCentral/ObterIpca"),
    dolar: () => HTTPClient.get("/BancoCentral/ObterPtax"),
    ultimoRelatorio: () => HTTPClient.get("/Relatorio/UltimoRelatorio"),
    gerarRelatorio: () => HTTPClient.get("/Relatorio/GerarRelatorio"),
};

export default mercadoAPI;
