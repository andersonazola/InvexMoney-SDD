import { FiTrendingDown, FiTrendingUp } from "react-icons/fi";
import { moeda, percentual } from "../../Services/formatadores";
import style from "./FaixaCotacoes.module.css";

export function FaixaCotacoes({ ativos = [], pregaoAberto = false, carregando = false, onSelecionar }) {
    const statusTexto = pregaoAberto ? "Pregão B3 aberto" : "Pregão B3 fechado";

    if (carregando) {
        return (
            <div className={style.faixa} aria-label="Carregando cotações da B3">
                <div className={style.selo_b3}>
                    <span className={`${style.ponto} ${style.ponto_neutro}`} />
                    <span>B3</span>
                </div>
                <div className={style.esqueleto_linha} />
            </div>
        );
    }

    if (ativos.length === 0) {
        return null;
    }

    // Duplica a lista para criar rolagem contínua sem saltos visuais
    const itensContinuos = [...ativos, ...ativos];

    return (
        <div className={style.faixa} role="region" aria-label="Cotações de destaque da B3">
            <div className={style.selo_b3} title={statusTexto} aria-label={statusTexto}>
                <span
                    className={`${style.ponto} ${pregaoAberto ? style.ponto_aberto : style.ponto_fechado}`}
                    aria-hidden="true"
                />
                <span>B3</span>
            </div>

            <div className={style.trilho_viewport}>
                <div className={style.trilho}>
                    {itensContinuos.map((ativo, indice) => {
                        const ehAlta = ativo.variacao > 0;
                        const ehQueda = ativo.variacao < 0;
                        const classeVar = ehAlta
                            ? style.var_alta
                            : ehQueda
                                ? style.var_queda
                                : style.var_neutra;

                        return (
                            <button
                                key={`${ativo.ticker}-${indice}`}
                                type="button"
                                className={style.item}
                                onClick={() => onSelecionar(ativo)}
                            >
                                <span className={style.ticker}>{ativo.ticker}</span>
                                <span className={style.preco}>{moeda(ativo.preco)}</span>
                                <span className={`${style.variacao} ${classeVar}`}>
                                    {ehAlta && <FiTrendingUp aria-hidden="true" />}
                                    {ehQueda && <FiTrendingDown aria-hidden="true" />}
                                    {percentual(ativo.variacao)}
                                </span>
                            </button>
                        );
                    })}
                </div>
            </div>
        </div>
    );
}
