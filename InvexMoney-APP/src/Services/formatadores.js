export const moeda = (v) =>
    Number(v).toLocaleString("pt-BR", { style: "currency", currency: "BRL" });

export const numero = (v) =>
    Number(v).toLocaleString("pt-BR", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export const inteiro = (v) =>
    Math.round(Number(v)).toLocaleString("pt-BR");

export const percentual = (v) =>
    Number(v).toLocaleString("pt-BR", {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2,
        signDisplay: "exceptZero",
    }) + "%";

// A API grava em UTC, mas quando o dado vem do banco o JSON pode chegar sem o "Z".
// Sem ele o React entende como horário local e a hora aparece errada.
export function horaDoServidor(iso) {
    if (!iso) return "";
    const temFuso = /(Z|[+-]\d{2}:\d{2})$/.test(iso);
    return new Date(temFuso ? iso : iso + "Z").toLocaleTimeString("pt-BR", {
        hour: "2-digit",
        minute: "2-digit",
    });
}

export function horaLocal(data) {
    if (!data) return "";
    return data.toLocaleTimeString("pt-BR", {
        hour: "2-digit",
        minute: "2-digit",
    });
}

export function dataPorExtenso(data = new Date()) {
    return data.toLocaleDateString("pt-BR", {
        weekday: "long",
        day: "numeric",
        month: "long",
    });
}

// Converte "2026-12-11" (DateOnly ISO) para "11/12"
export function dataCurtaIso(isoDateOnly) {
    if (!isoDateOnly || typeof isoDateOnly !== "string") return "";
    const partes = isoDateOnly.split("-");
    if (partes.length !== 3) return isoDateOnly;
    return `${partes[2]}/${partes[1]}`;
}

export function iniciaisUsuario(nome) {
    if (!nome) return "IN";
    const partes = nome.trim().split(/\s+/).filter(Boolean);
    if (partes.length === 1) return partes[0].slice(0, 2).toUpperCase();
    return (partes[0][0] + partes[partes.length - 1][0]).toUpperCase();
}
