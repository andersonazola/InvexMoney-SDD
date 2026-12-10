import { Card, ListGroup } from "react-bootstrap";
import { moeda, percentual } from "../../Services/formatadores";

export function ListaDestaques({ titulo, ativos = [], onSelecionar }) {
    return (
        <Card className="h-100">
            <Card.Header>{titulo}</Card.Header>
            <ListGroup variant="flush">
                {ativos.map((a) => (
                    <ListGroup.Item
                        action
                        key={a.ticker}
                        onClick={() => onSelecionar(a)}
                        className="d-flex justify-content-between align-items-center"
                    >
                        <span>
                            <strong>{a.ticker}</strong>{" "}
                            <small className="text-muted">{a.nome}</small>
                        </span>
                        <span>
                            {moeda(a.preco)}{" "}
                            <span className={a.variacao >= 0 ? "text-success" : "text-danger"}>
                                {percentual(a.variacao)}
                            </span>
                        </span>
                    </ListGroup.Item>
                ))}
            </ListGroup>
        </Card>
    );
}