import { Card } from "react-bootstrap";
import { Topbar } from "../../componentes/Topbar/Topbar";
import style from "./Portifolio.module.css";

export function Portifolio() {
    return (
        <div className={style.pagina_fundo} data-bs-theme="dark">
            <Topbar>
                <div className={style.pagina_conteudo}>
                    <h2 className={style.titulo_pagina}>Portfólio</h2>
                    <Card className={style.cartao}>
                        <Card.Body>
                            Em construção. Aqui ficarão os ativos carteira do usuário.
                        </Card.Body>
                    </Card>
                </div>
            </Topbar>
        </div>
    );
}