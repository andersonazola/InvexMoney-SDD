import { useEffect, useState } from "react";
import { Alert, Button, Card, Spinner } from "react-bootstrap";
import { IoIosInformationCircleOutline } from "react-icons/io";
import { useAlert } from "../Alert/AlertContext";
import { horaDoServidor } from "../../Services/formatadores";
import mercadoAPI from "../../Services/MercadoApi";

export function Relatorio() {
    const { mostrarAlerta } = useAlert();
    const [relatorio, setRelatorio] = useState(null);
    const [gerando, setGerando] = useState(false);

    // Ao abrir a tela, mostra o último relatório salvo (não vaichama  IA)
    useEffect(() => {
        mercadoAPI.ultimoRelatorio()
            .then((r) => setRelatorio(r.data))
            .catch(() => {}); 
    }, []);

    async function gerar() {
        setGerando(true);
        try {
            const r = await mercadoAPI.gerarRelatorio();
            setRelatorio(r.data);
        } catch {
            mostrarAlerta("Não foi possível gerar o relatório", "danger");
        } finally {
            setGerando(false);
        }
    }

    const paragrafos = relatorio?.conteudo?.split(/\n{2,}/) ?? [];
    return (
        <section className="mb-4">
            <div className="d-flex justify-content-between align-items-center mb-3">
                <h2 className="h4 m-0">Mercado</h2>
                <div className="d-flex gap-2 d-print-none">
                {/* Botão de gerar fica desabilitado enquanto esta gerando o relatorio */}
                    <Button onClick={gerar} disabled={gerando}> 
                        {gerando ? (
                            <>
                                <Spinner size="sm" className="me-2" />
                                Gerando...
                            </>
                        ) : (
                            "Gerar relatório"
                        )}
                    </Button>
                    <Button variant="outline-secondary" onClick={() => window.print()} disabled={!relatorio}>  {/*Botão fica desativado enquanto não existe relatorio*/}
                        Baixar PDF
                    </Button>
                </div>
            </div>

            <Card>
                <Card.Header>Análise da IA</Card.Header>
                <Card.Body>
                    {paragrafos.length === 0 ? (
                        <p className="text-muted m-0">
                            Nenhum relatório ainda. Clique em "Gerar relatório".
                        </p>
                    ) : (
                        paragrafos.map((p, i) => (
                            <p key={i} style={{ whiteSpace: "pre-line" }}>
                                {p}
                            </p>
                        ))
                    )}

                    <Alert variant="secondary" className="d-flex align-items-center gap-2 py-2">
                        <IoIosInformationCircleOutline size={20} />
                        Conteúdo informativo gerado por IA. Não é uma recomendação de compra,
                        venda ou alocação de ativos.
                    </Alert>

                    {relatorio && (
                        <small className="text-muted">
                            Relatório gerado às {horaDoServidor(relatorio.geradoEm)}
                        </small>
                    )}
                </Card.Body>
            </Card>
        </section>
    );
}







