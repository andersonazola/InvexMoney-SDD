import logo from "../../assets/logo.png";
import style from "./AuthLayout.module.css";

export function AuthLayout({ titulo, subtitulo, children }) {
    return (
        <main className={style.auth_pagina}>
            <section className={style.auth_card} aria-label={titulo}>
                <aside className={style.painel_esquerdo} aria-hidden="false">
                    <div className={style.esquerdo_conteudo}>
                        <div className={style.marca}>
                            <img src={logo} alt="Invex Money" className={style.logo} />
                            <span className={style.nome_marca}>
                                <span className={style.nome_invex}>INVEX</span>{" "}
                                <span className={style.nome_money}>MONEY</span>
                            </span>
                        </div>

                        <div className={style.destaque_institucional}>
                            <h2 className={style.headline}>
                                Seu patrimônio.
                                <br />
                                Mais clareza para
                                <br />
                                cada <span className={style.headline_destaque}>decisão.</span>
                            </h2>
                            <span className={style.barra_destaque} aria-hidden="true" />
                            <p className={style.descricao_institucional}>
                                Gerencie seus investimentos e acompanhe o mercado brasileiro em um só lugar.
                            </p>
                        </div>
                    </div>
                </aside>

                <div className={style.painel_direito}>
                    <div className={style.direito_conteudo}>
                        <div className={style.marca_mobile}>
                            <img src={logo} alt="Invex Money" className={style.logo} />
                            <span className={style.nome_marca}>
                                <span className={style.nome_invex}>INVEX</span>{" "}
                                <span className={style.nome_money}>MONEY</span>
                            </span>
                        </div>

                        <div className={style.cabecalho_formulario}>
                            <h1 className={style.titulo}>{titulo}</h1>
                            <p className={style.subtitulo}>{subtitulo}</p>
                        </div>

                        {children}
                    </div>
                </div>
            </section>
        </main>
    );
}
