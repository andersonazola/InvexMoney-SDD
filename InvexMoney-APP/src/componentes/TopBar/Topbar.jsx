import { Link, NavLink } from "react-router-dom";
import { MdLogout } from "react-icons/md";
import { FaChartLine, FaBriefcase } from "react-icons/fa";
import { limparSessao, obterUsuario } from "../../Services/sessao";
import { iniciaisUsuario } from "../../Services/formatadores";
import logo from "../../assets/logo.png";
import style from "./TopBar.module.css";

function classeLink({ isActive }) {
    return isActive ? `${style.link_menu} ${style.link_menu_ativo}` : style.link_menu;
}

export function Topbar({ children }) {
    const usuario = obterUsuario();
    const iniciais = iniciaisUsuario(usuario?.nome);

    function deslogar() {
        limparSessao();
    }

    return (
        <div>
            <header className={style.topbar_conteudo}>
                <div className={style.area_esquerda}>
                    <Link to="/home" className={style.marca}>
                        <img src={logo} alt="InvexMoney" className={style.logo} />
                        <span className={style.nome_marca}>
                            <span className={style.nome_invex}>INVEX</span>{" "}
                            <span className={style.nome_money}>MONEY</span>
                        </span>
                    </Link>
                </div>

                <nav className={style.menu_topo} aria-label="Navegação principal">
                    <NavLink to="/home" className={classeLink}>
                        <FaChartLine aria-hidden="true" />
                        <span className={style.texto_link}>Mercado</span>
                    </NavLink>
                    <NavLink to="/portifolio" className={classeLink}>
                        <FaBriefcase aria-hidden="true" />
                        <span className={style.texto_link}>Portfólio</span>
                    </NavLink>
                </nav>

                <div className={style.area_usuario}>
                    <div className={style.info_usuario}>
                        <span className={style.nome_usuario}>{usuario?.nome || "Usuário"}</span>
                        <span className={style.subtitulo_usuario}>Investidor</span>
                    </div>
                    <span className={style.avatar_usuario} aria-hidden="true">
                        {iniciais}
                    </span>
                    <Link
                        to="/"
                        replace
                        className={style.botao_deslogar}
                        onClick={deslogar}
                        title="Sair"
                        aria-label="Sair da conta"
                    >
                        <MdLogout aria-hidden="true" />
                    </Link>
                </div>
            </header>

            <div className={style.pagina_conteudo}>
                {children}
            </div>
        </div>
    );
}
