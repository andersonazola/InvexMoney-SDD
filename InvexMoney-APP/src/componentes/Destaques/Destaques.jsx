import { FiTrendingDown, FiTrendingUp } from "react-icons/fi";
import { moeda, percentual } from "../../Services/formatadores";
import style from "./Destaques.module.css";

export function ListaDestaques({ titulo, tipo = "alta", rotuloPeriodo = "Hoje", ativos = [], onSelecionar }) {
    const ehAlta = tipo === "alta";
    const maiorAbsoluto = ativos.reduce((max, item) => Math.max(max, Math.abs(Number(item.variacao) || 0)), 0);

    return (
        <article className={style.card}>
            <div className={style.cabecalho}>
                <div className={style.titulo_grupo}>
                    <span
                        className={`${style.icone_badge} ${ehAlta ? style.icone_alta : style.icone_queda}`}
                        aria-hidden="true"
                    >
                        {ehAlta ? <FiTrendingUp /> : <FiTrendingDown />}
                    </span>
                    <h2 className={style.titulo}>{titulo}</h2>
                </div>
                <span className={style.periodo}>{rotuloPeriodo}</span>
            </div>

            {ativos.length === 0 ? (
                <p className={style.vazio}>Nenhum ativo disponível neste ranking.</p>
            ) : (
                <ul className={style.lista}>
                    {ativos.map((ativo, indice) => {
                        const variacao = Number(ativo.variacao) || 0;
                        const larguraBarra = maiorAbsoluto > 0
                            ? Math.max(8, Math.round((Math.abs(variacao) / maiorAbsoluto) * 100))
                            : 0;

                        const varPositiva = variacao > 0;
                        const varNegativa = variacao < 0;
                        const classeVar = varPositiva
                            ? style.var_alta
                            : varNegativa
                                ? style.var_queda
                                : style.var_neutra;

                        return (
                            <li key={ativo.ticker} className={style.item_li}>
                                <button
                                    type="button"
                                    className={style.item_botao}
                                    onClick={() => onSelecionar(ativo)}
                                >
                                    <span className={style.posicao}>{indice + 1}</span>

                                    <span className={style.info_ativo}>
                                        <span className={style.ticker}>{ativo.ticker}</span>
                                        <span className={style.nome}>{ativo.nome}</span>
                                    </span>

                                    <span className={style.lado_direito}>
                                        <span className={style.preco}>{moeda(ativo.preco)}</span>
                                        <span className={style.linha_variacao}>
                                            <span className={style.trilho_barra} aria-hidden="true">
                                                <span
                                                    className={`${style.barra} ${ehAlta ? style.barra_alta : style.barra_queda}`}
                                                    style={{ width: `${larguraBarra}%` }}
                                                />
                                            </span>
                                            <span className={`${style.variacao} ${classeVar}`}>
                                                {varPositiva && <FiTrendingUp aria-hidden="true" />}
                                                {varNegativa && <FiTrendingDown aria-hidden="true" />}
                                                {percentual(variacao)}
                                            </span>
                                        </span>
                                    </span>
                                </button>
                            </li>
                        );
                    })}
                </ul>
            )}
        </article>
    );
}
