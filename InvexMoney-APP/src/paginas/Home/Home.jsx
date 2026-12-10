import { useEffect, useState } from "react";
import { Modal, Spinner } from "react-bootstrap";
import mercadoAPI from "../../Services/MercadoApi";
import { moeda, percentual } from "../../Services/formatadores";
import { Topbar } from "../../componentes/Topbar/Topbar";
import { Indicadores } from "../../componentes/Indicadores/Indicadores";
import { Relatorio } from "../../componentes/Relatorio/Relatorio";
import { ListaDestaques } from "../../componentes/Destaques/Destaques";
import style from "./Home.module.css";

const Intervalo = 5 * 60 * 1000; // 5 minutos

export function Home() {
    const [destaques, setDestaques] = useState(null);
    const [selecionado, setSelecionado] = useState(null);

    useEffect(() => {
        async function carregar() {
            try {
                const r = await mercadoAPI.destaques();
                setDestaques(r.data);
            } catch {
                // mantém os últimos dados na tela
            }
        }

        carregar();
        const id = setInterval(carregar, Intervalo);
        return () => clearInterval(id);
    }, []);

    return (
        <>
            <div className={style.pagina_fundo} data-bs-theme="dark">
                <Topbar>
                    <div className={style.pagina_conteudo}>
                        <Indicadores />
                        <Relatorio />

                        {!destaques ? (
                            <div className={style.carregando}>
                                <Spinner />
                            </div>
                        ) : (
                            <>
                                <div className={style.listas_destaques}>
                                    <ListaDestaques
                                        titulo="Maiores altas"
                                        ativos={destaques.maioresAltas}
                                        onSelecionar={setSelecionado}
                                    />
                                    <ListaDestaques
                                        titulo="Maiores quedas"
                                        ativos={destaques.maioresQuedas}
                                        onSelecionar={setSelecionado}
                                    />
                                </div>
                                <p className={style.resumo_mercado}>
                                    {destaques.ativoSubindo} ativos em alta · {destaques.aitvoCaindo} em queda
                                </p>
                            </>
                        )}
                    </div>
                </Topbar>
            </div>

            <Modal show={!!selecionado} onHide={() => setSelecionado(null)} centered>
                <Modal.Header closeButton>
                    <Modal.Title>{selecionado?.ticker}</Modal.Title>
                </Modal.Header>
                <Modal.Body className={style.modal_corpo}>
                    <p><strong>{selecionado?.nome}</strong></p>
                    <p>Setor: {selecionado?.setor || "—"}</p>
                    <p>Preço: {selecionado && moeda(selecionado.preco)}</p>
                    <p>Variação: {selecionado && percentual(selecionado.variacao)}</p>
                </Modal.Body>
            </Modal>
        </>
    );
}