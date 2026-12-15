import { useCallback, useEffect, useRef, useState } from "react";
import { Modal } from "react-bootstrap";
import { FiClock, FiRefreshCw, FiTrendingDown, FiTrendingUp, FiX } from "react-icons/fi";
import mercadoAPI from "../../Services/mercadoApi";
import { dataCurtaIso, dataPorExtenso, horaLocal, moeda, percentual } from "../../Services/formatadores";
import { Topbar } from "../../componentes/TopBar/Topbar";
import { FaixaCotacoes } from "../../componentes/FaixaCotacoes/FaixaCotacoes";
import { BuscaAtivo } from "../../componentes/BuscaAtivo/BuscaAtivo";
import { Indicadores } from "../../componentes/Indicadores/Indicadores";
import { Relatorio } from "../../componentes/Relatorio/Relatorio";
import { ListaDestaques } from "../../componentes/Destaques/Destaques";
import style from "./Home.module.css";

const INTERVALO_MS = 5 * 60 * 1000; // 5 minutos

export function Home() {
    const [destaques, setDestaques] = useState(null);
    const [carregando, setCarregando] = useState(true);
    const [erroInicial, setErroInicial] = useState(false);
    const [desatualizado, setDesatualizado] = useState(false);
    const [atualizadoEm, setAtualizadoEm] = useState(null);
    const [selecionado, setSelecionado] = useState(null);
    const ultimoFocoRef = useRef(null);
    const temDadosRef = useRef(false);

    const buscarDestaques = useCallback(async () => {
        try {
            const resposta = await mercadoAPI.destaques();
            setDestaques(resposta.data);
            temDadosRef.current = true;
            setAtualizadoEm(new Date());
            setErroInicial(false);
            setDesatualizado(false);
        } catch {
            if (temDadosRef.current) {
                setDesatualizado(true);
            } else {
                setErroInicial(true);
            }
        } finally {
            setCarregando(false);
        }
    }, []);

    useEffect(() => {
        const idInicial = setTimeout(() => buscarDestaques(), 0);
        const idIntervalo = setInterval(() => buscarDestaques(), INTERVALO_MS);
        return () => {
            clearTimeout(idInicial);
            clearInterval(idIntervalo);
        };
    }, [buscarDestaques]);

    function tentarNovamente() {
        setCarregando(true);
        setErroInicial(false);
        buscarDestaques();
    }

    function abrirDetalhe(ativo) {
        ultimoFocoRef.current = document.activeElement;
        setSelecionado(ativo);
    }

    function fecharDetalhe() {
        setSelecionado(null);
        // Garante retorno do foco ao item que abriu o painel (acessibilidade)
        requestAnimationFrame(() => {
            if (ultimoFocoRef.current && typeof ultimoFocoRef.current.focus === "function") {
                ultimoFocoRef.current.focus();
            }
        });
    }

    const dataHoje = dataPorExtenso();
    const pregaoAberto = destaques?.pregaoAberto ?? false;
    const dataFechamento = dataCurtaIso(destaques?.dataReferencia);
    const rotuloPeriodo = pregaoAberto ? "Hoje" : dataFechamento ? `Fechamento ${dataFechamento}` : "Fechamento";

    const variacaoSelecionado = Number(selecionado?.variacao) || 0;
    const selecionadoAlta = variacaoSelecionado > 0;
    const selecionadoQueda = variacaoSelecionado < 0;

    return (
        <>
            <div className={style.pagina_fundo} data-bs-theme="dark">
                <Topbar>
                    <FaixaCotacoes
                        ativos={destaques?.faixaCotacoes ?? []}
                        pregaoAberto={pregaoAberto}
                        carregando={carregando}
                        onSelecionar={abrirDetalhe}
                    />

                    <main className={style.pagina_conteudo}>
                        <div className={style.cabecalho_pagina}>
                            <div>
                                <p className={style.data_topo}>{dataHoje}</p>
                                <div className={style.linha_titulo}>
                                    <h1 className={style.titulo_pagina}>Mercado Invex</h1>
                                    {destaques && !pregaoAberto && dataFechamento && (
                                        <span className={style.selo_fechamento} role="status">
                                            <FiClock className={style.selo_fechamento_icone} aria-hidden="true" />
                                            <span>Fechamento · {dataFechamento}</span>
                                        </span>
                                    )}
                                </div>
                            </div>

                            <BuscaAtivo onSelecionar={abrirDetalhe} />
                        </div>

                        <Indicadores />
                        <Relatorio />

                        {desatualizado && atualizadoEm && (
                            <div className={style.aviso_desatualizado} role="status">
                                Rankings desatualizados · última atualização às {horaLocal(atualizadoEm)}
                            </div>
                        )}

                        {carregando ? (
                            <div className={style.listas_destaques} aria-label="Carregando maiores altas e quedas">
                                {[0, 1].map((idx) => (
                                    <div key={idx} className={style.esqueleto_ranking}>
                                        <div className={style.esqueleto_cabecalho} />
                                        {[0, 1, 2, 3, 4].map((linha) => (
                                            <div key={linha} className={style.esqueleto_item} />
                                        ))}
                                    </div>
                                ))}
                            </div>
                        ) : erroInicial ? (
                            <div className={style.erro_rankings} role="alert">
                                <span>Não foi possível carregar os destaques do mercado.</span>
                                <button
                                    type="button"
                                    className={style.botao_tentar}
                                    onClick={tentarNovamente}
                                >
                                    <FiRefreshCw aria-hidden="true" />
                                    Tentar novamente
                                </button>
                            </div>
                        ) : (
                            <>
                                <div className={style.listas_destaques}>
                                    <ListaDestaques
                                        titulo="Maiores altas"
                                        tipo="alta"
                                        rotuloPeriodo={rotuloPeriodo}
                                        ativos={destaques?.maioresAltas ?? []}
                                        onSelecionar={abrirDetalhe}
                                    />
                                    <ListaDestaques
                                        titulo="Maiores quedas"
                                        tipo="queda"
                                        rotuloPeriodo={rotuloPeriodo}
                                        ativos={destaques?.maioresQuedas ?? []}
                                        onSelecionar={abrirDetalhe}
                                    />
                                </div>

                                <div className={style.resumo_mercado}>
                                    <span className={style.item_resumo}>
                                        <span className={`${style.ponto_resumo} ${style.ponto_alta}`} aria-hidden="true" />
                                        {destaques?.ativosSubindo ?? 0} em alta
                                    </span>
                                    <span className={style.item_resumo}>
                                        <span className={`${style.ponto_resumo} ${style.ponto_queda}`} aria-hidden="true" />
                                        {destaques?.ativosCaindo ?? 0} em queda
                                    </span>
                                </div>
                            </>
                        )}
                    </main>
                </Topbar>
            </div>

            <Modal
                show={!!selecionado}
                onHide={fecharDetalhe}
                centered
                data-bs-theme="dark"
                contentClassName={style.modal_conteudo}
            >
                <div className={style.modal_cabecalho}>
                    <div>
                        <h2 className={style.modal_ticker}>{selecionado?.ticker}</h2>
                        <p className={style.modal_nome}>{selecionado?.nome}</p>
                    </div>
                    <button
                        type="button"
                        className={style.modal_fechar}
                        onClick={fecharDetalhe}
                        aria-label="Fechar detalhes do ativo"
                    >
                        <FiX aria-hidden="true" />
                    </button>
                </div>

                <div className={style.modal_corpo}>
                    <div className={style.modal_preco_box}>
                        <div>
                            <p className={style.modal_rotulo}>Preço atual</p>
                            <p className={style.modal_preco}>
                                {selecionado ? moeda(selecionado.preco) : "—"}
                            </p>
                        </div>

                        {selecionado && (
                            <span
                                className={`${style.modal_pilula} ${
                                    selecionadoAlta
                                        ? style.pilula_alta
                                        : selecionadoQueda
                                            ? style.pilula_queda
                                            : style.pilula_neutra
                                }`}
                            >
                                {selecionadoAlta && <FiTrendingUp aria-hidden="true" />}
                                {selecionadoQueda && <FiTrendingDown aria-hidden="true" />}
                                {percentual(variacaoSelecionado)}
                            </span>
                        )}
                    </div>

                    <div className={style.modal_grade}>
                        <div className={style.modal_subcard}>
                            <p className={style.modal_rotulo}>Setor</p>
                            <p className={style.modal_subvalor}>{selecionado?.setor || "—"}</p>
                        </div>

                        <div className={style.modal_subcard}>
                            <p className={style.modal_rotulo}>Variação do dia</p>
                            <p
                                className={`${style.modal_subvalor_mono} ${
                                    selecionadoAlta
                                        ? style.texto_alta
                                        : selecionadoQueda
                                            ? style.texto_queda
                                            : style.texto_neutro
                                }`}
                            >
                                {selecionado ? percentual(variacaoSelecionado) : "—"}
                            </p>
                        </div>
                    </div>
                </div>
            </Modal>
        </>
    );
}
