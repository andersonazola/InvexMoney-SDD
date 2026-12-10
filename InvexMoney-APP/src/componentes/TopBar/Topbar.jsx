import { Link, NavLink } from "react-router-dom";
import { MdLogout } from "react-icons/md";
import { FaChartLine, FaBriefcase } from "react-icons/fa";
import { limparSessao, obterUsuario } from "../../Services/sessao";
import logo from "../../assets/logo.png"; 
import style from "./Topbar.module.css";

function classeLink({ isActive }) {
    return isActive ? `${style.link_menu} ${style.link_menu_ativo}` : style.link_menu;
}

export function Topbar({ children }) {
    const usuario = obterUsuario();

    function deslogar() {
        limparSessao();
    }

    return (
        <div>
            <div className={style.topbar_conteudo}>
                <div className={style.area_esquerda}>
                    <Link to="/home" className={style.marca}>
                        <img src={logo} alt="InvexMoney" className={style.logo} />
                        <span className={style.nome_marca}>
                            <span className={style.nome_invex}>INVEX</span>{" "}
                            <span className={style.nome_money}>MONEY</span>
                        </span>
                    </Link>
                </div>

                <nav className={style.menu_topo}>
                    <NavLink to="/home" className={classeLink}>
                        <FaChartLine />
                        <span className={style.texto_link}>Mercado</span>
                    </NavLink>
                    <NavLink to="/portifolio" className={classeLink}>
                        <FaBriefcase />
                        <span className={style.texto_link}>Portfólio</span>
                    </NavLink>
                </nav>

                <div className={style.area_usuario}>
                    <span className={style.nome_usuario}>{usuario?.nome}</span>
                    <Link to="/" replace className={style.botao_deslogar} onClick={deslogar} title="Sair">
                        <MdLogout />
                    </Link>
                </div>
            </div>

            <div className={style.pagina_conteudo}>
                {children}
            </div>
        </div>
    );
}