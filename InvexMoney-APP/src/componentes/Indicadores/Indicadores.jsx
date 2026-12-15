import { useCallback, useEffect, useRef, useState } from "react";
import { FiRefreshCw, FiTrendingDown, FiTrendingUp } from "react-icons/fi";
import mercadoAPI from "../../Services/mercadoApi";
import { horaLocal, inteiro, moeda, numero, percentual } from "../../Services/formatadores";
import style from "./Indicadores.module.css";

const INTERVALO_MS = 30 * 60 * 1000; // 30 minutos

function formatarValor(indicador) {
    if (!indicador.disponivel || indicador.valor == null) {
        return "Indisponível";
    }
    if (indicador.unidade === "BRL") return moeda(indicador.valor);
    if (indicador.unidade === "%") return `${numero(indicador.valor)}%`;
    if (indicador.unidade === "PTS") return inteiro(indicador.valor);
    return numero(indicador.valor);
}

export function Indicadores() {
    const [indicadores, setIndicadores] = useState([]);
    const [carregando, setCarregando] = useState(true);
    const [erroInicial, setErroInicial] = useState(false);
    const [desatualizado, setDesatualizado] = useState(false);
    const [atualizadoEm, setAtualizadoEm] = useState(null);
    const temDadosRef = useRef(false);

    const buscarIndicadores = useCallback(async () => {
        try {
            const resposta = await mercadoAPI.indicadores();
            const lista = resposta.data?.indicadores ?? [];
            setIndicadores(lista);
            if (lista.length > 0) {
                temDadosRef.current = true;
            }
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
        const idInicial = setTimeout(() => buscarIndicadores(), 0);
        const idIntervalo = setInterval(() => buscarIndicadores(), INTERVALO_MS);
        return () => {
            clearTimeout(idInicial);
            clearInterval(idIntervalo);
        };
    }, [buscarIndicadores]);

    function tentarNovamente() {
        setCarregando(true);
        setErroInicial(false);
        buscarIndicadores();
    }

    if (carregando) {
        return (
            <section className={style.secao} aria-label="Carregando indicadores econômicos">
                <div className={style.grade}>
                    {[0, 1, 2, 3].map((idx) => (
                        <div key={idx} className={`${style.card} ${style.esqueleto_card}`}>
                            <div className={style.esqueleto_rotulo} />
                            <div className={style.esqueleto_valor} />
                            <div className={style.esqueleto_rodape} />
                        </div>
                    ))}
                </div>
            </section>
        );
    }

    if (erroInicial) {
        return (
            <section className={style.secao} aria-label="Indicadores econômicos">
                <div className={style.erro_bloco} role="alert">
                    <span>Não foi possível carregar os indicadores econômicos.</span>
                    <button type="button" className={style.botao_tentar} onClick={tentarNovamente}>
                        <FiRefreshCw aria-hidden="true" />
                        Tentar novamente
                    </button>
                </div>
            </section>
        );
    }

    return (
        <section className={style.secao} aria-label="Indicadores econômicos">
            {desatualizado && atualizadoEm && (
                <div className={style.aviso_desatualizado} role="status">
                    Indicadores desatualizados · última atualização às {horaLocal(atualizadoEm)}
                </div>
            )}

            <div className={style.grade}>
                {indicadores.map((item) => {
                    const temVariacao = item.disponivel && item.variacao != null;
                    const ehAlta = temVariacao && item.variacao > 0;
                    const ehQueda = temVariacao && item.variacao < 0;
                    const classeVar = ehAlta
                        ? style.var_alta
                        : ehQueda
                            ? style.var_queda
                            : style.var_neutra;

                    return (
                        <article key={item.codigo || item.nome} className={style.card}>
                            <p className={style.rotulo}>{item.nome}</p>
                            <p className={`${style.valor} ${!item.disponivel ? style.valor_indisponivel : ""}`}>
                                {formatarValor(item)}
                            </p>

                            {!item.disponivel ? (
                                <p className={style.subtexto}>Fonte temporariamente indisponível</p>
                            ) : temVariacao ? (
                                <p className={`${style.variacao} ${classeVar}`}>
                                    {ehAlta && <FiTrendingUp aria-hidden="true" />}
                                    {ehQueda && <FiTrendingDown aria-hidden="true" />}
                                    <span>{percentual(item.variacao)}</span>
                                </p>
                            ) : (
                                <p className={style.subtexto}>
                                    {item.dataReferencia
                                        ? `Ref. ${item.dataReferencia}`
                                        : atualizadoEm
                                            ? `Atualizado às ${horaLocal(atualizadoEm)}`
                                            : "Atualizado hoje"}
                                </p>
                            )}
                        </article>
                    );
                })}
            </div>
        </section>
    );
}
