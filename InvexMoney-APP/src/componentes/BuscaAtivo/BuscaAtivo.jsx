import { useEffect, useRef, useState } from "react";
import { FiSearch, FiTrendingDown, FiTrendingUp } from "react-icons/fi";
import mercadoAPI from "../../Services/mercadoApi";
import { moeda, percentual } from "../../Services/formatadores";
import style from "./BuscaAtivo.module.css";

export function BuscaAtivo({ onSelecionar }) {
    const [termo, setTermo] = useState("");
    const [resultados, setResultados] = useState([]);
    const [buscando, setBuscando] = useState(false);
    const [erro, setErro] = useState(false);
    const [aberto, setAberto] = useState(false);
    const containerRef = useRef(null);

    useEffect(() => {
        function aoClicarFora(evento) {
            if (containerRef.current && !containerRef.current.contains(evento.target)) {
                setAberto(false);
            }
        }
        document.addEventListener("mousedown", aoClicarFora);
        return () => document.removeEventListener("mousedown", aoClicarFora);
    }, []);

    useEffect(() => {
        const texto = termo.trim();
        if (!texto) {
            return;
        }

        let cancelado = false;

        const timer = setTimeout(async () => {
            try {
                const resposta = await mercadoAPI.buscarAtivos(texto);
                if (!cancelado) {
                    setResultados(resposta.data ?? []);
                }
            } catch {
                if (!cancelado) {
                    setErro(true);
                    setResultados([]);
                }
            } finally {
                if (!cancelado) {
                    setBuscando(false);
                }
            }
        }, 250);

        return () => {
            cancelado = true;
            clearTimeout(timer);
        };
    }, [termo]);

    function aoDigitar(evento) {
        const novoValor = evento.target.value;
        setTermo(novoValor);

        if (!novoValor.trim()) {
            setResultados([]);
            setBuscando(false);
            setErro(false);
            setAberto(false);
        } else {
            setBuscando(true);
            setErro(false);
            setAberto(true);
        }
    }

    function selecionar(ativo) {
        onSelecionar(ativo);
        setTermo("");
        setResultados([]);
        setAberto(false);
    }

    function aoPressionarTecla(evento) {
        if (evento.key === "Escape") {
            setAberto(false);
        }
    }

    return (
        <div className={style.container} ref={containerRef}>
            <FiSearch className={style.icone} aria-hidden="true" />
            <input
                id="busca-ativo"
                name="buscaAtivo"
                type="search"
                value={termo}
                onChange={aoDigitar}
                onFocus={() => termo.trim() && setAberto(true)}
                onKeyDown={aoPressionarTecla}
                placeholder="Buscar ativo (ex.: PETR4)"
                aria-label="Buscar ativo"
                className={style.campo}
            />

            {aberto && termo.trim() && (
                <div className={style.lista_sugestoes} role="listbox" aria-label="Sugestões de ativos">
                    {buscando ? (
                        <p className={style.mensagem}>Buscando ativos...</p>
                    ) : erro ? (
                        <p className={style.mensagem_erro}>Não foi possível consultar os ativos agora.</p>
                    ) : resultados.length === 0 ? (
                        <p className={style.mensagem}>Ativo não encontrado.</p>
                    ) : (
                        resultados.map((ativo) => {
                            const ehAlta = ativo.variacao > 0;
                            const ehQueda = ativo.variacao < 0;
                            const classeVar = ehAlta
                                ? style.var_alta
                                : ehQueda
                                    ? style.var_queda
                                    : style.var_neutra;

                            return (
                                <button
                                    key={ativo.ticker}
                                    type="button"
                                    role="option"
                                    className={style.item}
                                    onClick={() => selecionar(ativo)}
                                >
                                    <span className={style.identificacao}>
                                        <span className={style.ticker}>{ativo.ticker}</span>
                                        <span className={style.nome}>{ativo.nome}</span>
                                    </span>
                                    <span className={style.cotacao}>
                                        <span className={style.preco}>{moeda(ativo.preco)}</span>
                                        <span className={`${style.variacao} ${classeVar}`}>
                                            {ehAlta && <FiTrendingUp aria-hidden="true" />}
                                            {ehQueda && <FiTrendingDown aria-hidden="true" />}
                                            {percentual(ativo.variacao)}
                                        </span>
                                    </span>
                                </button>
                            );
                        })
                    )}
                </div>
            )}
        </div>
    );
}
