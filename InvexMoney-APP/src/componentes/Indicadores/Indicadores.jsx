import { useEffect, useState } from "react";
import { Card } from "react-bootstrap";
import mercadoAPI from "../../Services/MercadoApi";
import { moeda, numero } from "../../Services/formatadores";

const intervalo = 30 * 60 * 1000; // 30 minutos

export function Indicadores() {
    const [dados, setDados] = useState(null);
    const [atualizadoEm, setAtualizadoEm] = useState(null);

    useEffect(() => {
        async function carregar() {
            try {
                const [selic, ipca, dolar] = await Promise.all([
                    mercadoAPI.selic(),
                    mercadoAPI.ipca(),
                    mercadoAPI.dolar(),
                ]);
                // vai devolver uma lista com um 1 valor
                setDados({ selic: selic.data[0], ipca: ipca.data[0], dolar: dolar.data[0] });
                setAtualizadoEm(new Date());
            } catch {

            }
        }

        carregar();
        const id = setInterval(carregar, intervalo);
        return () => clearInterval(id);
    }, []);

    const itens = [
        {rotulo: "Dólar", valor: dados? moeda(dados.dolar): "-"},
        {rotulo:"Selic (a.a)", valor: dados? `${numero(dados.selic)}%`: "-"},
        {rotulo: "Ipca (12 meses)", valor: dados? `${numero(dados.ipca)}%`: "-"},
    ];


    return (
        <Card className="mb-4">
            <Card.Body className="d-flex flex-wrap align-items-center gap-4">
                {itens.map((i) => (
                    <div key={i.rotulo}>
                        <div className="text-muted small">{i.rotulo}</div>
                        <div className="fw-bold fs-5">{i.valor}</div>
                    </div>
                ))}
                <div className="ms-auto text-muted small">
                    {atualizadoEm && 
                    `atualizado ${atualizadoEm.toLocaleTimeString("pt-BR", {
                        hour: "2-digit",
                        minute: "2-digit",
                    })}`}
                </div>
            </Card.Body>
        </Card>
    );
}