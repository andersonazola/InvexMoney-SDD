import { useEffect, useState } from "react";
import { Spinner } from "react-bootstrap";
import { IoIosInformationCircleOutline } from "react-icons/io";
import { FiChevronDown, FiChevronUp, FiDownload } from "react-icons/fi";
import { HiOutlineSparkles } from "react-icons/hi2";
import { useAlert } from "../Alert/AlertContext";
import { horaDoServidor } from "../../Services/formatadores";
import mercadoAPI from "../../Services/mercadoApi";
import logo from "../../assets/logo.png";
import style from "./Relatorio.module.css";

export function Relatorio() {
    const { mostrarAlerta } = useAlert();
    const [relatorio, setRelatorio] = useState(null);
    const [carregandoInicial, setCarregandoInicial] = useState(true);
    const [gerando, setGerando] = useState(false);
    const [expandido, setExpandido] = useState(false);
    const [avisoRecente, setAvisoRecente] = useState(false);

    // Ao abrir a tela, mostra o último relatório salvo (não chama a IA)
    useEffect(() => {
        let cancelado = false;

        async function carregarUltimo() {
            try {
                const r = await mercadoAPI.ultimoRelatorio();
                if (!cancelado) {
                    setRelatorio(r.data);
                }
            } catch {
                // 404 ou indisponibilidade inicial exibe estado vazio
            } finally {
                if (!cancelado) {
                    setCarregandoInicial(false);
                }
            }
        }

        carregarUltimo();
        return () => {
            cancelado = true;
        };
    }, []);

    async function gerar() {
        setGerando(true);
        setAvisoRecente(false);
        try {
            const r = await mercadoAPI.gerarRelatorio();
            setRelatorio(r.data);

            if (r.data?.reaproveitado) {
                setAvisoRecente(true);
                mostrarAlerta("Relatório recente reaproveitado (atualizações a cada 5 min).", "info");
            }
        } catch {
            mostrarAlerta("Não foi possível gerar o relatório agora.", "danger");
        } finally {
            setGerando(false);
        }
    }

    const paragrafos = relatorio?.conteudo?.split(/\n{2,}/).filter((p) => p.trim()) ?? [];
    const temMaisTexto = paragrafos.length > 1 || (relatorio?.conteudo?.length ?? 0) > 260;

    return (
        <section className={style.secao_relatorio} aria-label="Análise do mercado pela Invex AI">
            <div className={style.card_analise}>
                <div className={style.cabecalho_card}>
                    <div className={style.titulo_bloco}>
                        <span className={style.icone_ia} aria-hidden="true">
                            <img src={logo} alt="" className={style.logo_ia} />
                        </span>
                        <div>
                            <h2 className={style.titulo_relatorio}>Análise da Invex AI</h2>
                            {relatorio?.geradoEm && (
                                <p className={style.horario_relatorio}>
                                    Gerado às {horaDoServidor(relatorio.geradoEm)}
                                </p>
                            )}
                        </div>
                    </div>

                    <div className={style.botoes_relatorio}>
                        <button
                            type="button"
                            className={style.botao_gerar}
                            onClick={gerar}
                            disabled={gerando}
                        >
                            {gerando ? (
                                <>
                                    <Spinner size="sm" aria-hidden="true" />
                                    <span>Gerando...</span>
                                </>
                            ) : (
                                <>
                                    <HiOutlineSparkles aria-hidden="true" />
                                    <span>Gerar novo</span>
                                </>
                            )}
                        </button>

                        <button
                            type="button"
                            className={style.botao_pdf}
                            onClick={() => window.print()}
                            disabled={!relatorio}
                        >
                            <FiDownload aria-hidden="true" />
                            <span>PDF</span>
                        </button>
                    </div>
                </div>

                {avisoRecente && (
                    <div className={style.aviso_reaproveitado} role="status">
                        Relatório gerado há menos de 5 minutos mantido para evitar novas chamadas à IA.
                    </div>
                )}

                <div className={style.corpo_analise}>
                    {carregandoInicial ? (
                        <div className={style.esqueleto_bloco} aria-label="Carregando análise">
                            <div className={style.esqueleto_linha} />
                            <div className={style.esqueleto_linha} />
                            <div className={`${style.esqueleto_linha} ${style.esqueleto_curta}`} />
                        </div>
                    ) : paragrafos.length === 0 ? (
                        <p className={style.sem_relatorio}>
                            Nenhum relatório disponível ainda. Clique em &ldquo;Gerar novo&rdquo; para criar a análise de hoje.
                        </p>
                    ) : (
                        <div className={`${style.conteudo_texto} ${!expandido && temMaisTexto ? style.conteudo_resumido : ""}`}>
                            {paragrafos.map((p, i) => (
                                <p key={i} className={style.texto_analise}>
                                    {p}
                                </p>
                            ))}
                        </div>
                    )}
                </div>

                <div className={style.rodape_card}>
                    {temMaisTexto && !carregandoInicial ? (
                        <button
                            type="button"
                            className={style.botao_expandir}
                            onClick={() => setExpandido((atual) => !atual)}
                            aria-expanded={expandido}
                        >
                            {expandido ? (
                                <>
                                    <span>Recolher</span>
                                    <FiChevronUp aria-hidden="true" />
                                </>
                            ) : (
                                <>
                                    <span>Ler análise completa</span>
                                    <FiChevronDown aria-hidden="true" />
                                </>
                            )}
                        </button>
                    ) : (
                        <span />
                    )}

                    <p className={style.aviso}>
                        <IoIosInformationCircleOutline size={16} aria-hidden="true" />
                        <span>Conteúdo informativo. Não é recomendação de investimento.</span>
                    </p>
                </div>
            </div>
        </section>
    );
}
