

export const moeda = (v) =>
    Number(v).toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

export const numero = (v) => Number(v).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export const percentual = (v) => Number(v).toLocaleString("pt-BR", {minimumFractionDigits:2, maximumFractionDigits:2, signDisplay: "exceptZero",}) + "%";


// A API gravaem UTC, mas quando o dado vem do banco o json pode chegar sem o "Z".
// Sem ele o react entende como horário local e a hora aparece errada.
export function horaDoServidor(iso) {
    const temFuso = /(Z|[+-]\d{2}:\d{2})$/.test(iso);
    return new Date(temFuso ? iso : iso + "Z").toLocaleTimeString("pt-BR", {
        hour: "2-digit",
        minute: "2-digit",
    });
}