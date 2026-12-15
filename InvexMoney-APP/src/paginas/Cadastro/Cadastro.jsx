import { useNavigate, Link } from "react-router-dom";
import { Form } from "react-bootstrap";
import { useState } from "react";
import { IoIosEye, IoIosEyeOff } from "react-icons/io";
import { FiUser, FiMail, FiLock } from "react-icons/fi";
import { useAlert } from "../../componentes/Alert/AlertContext";
import UsuarioAPI from "../../Services/usuarioAPI";
import { AuthLayout } from "../../componentes/AuthLayout/AuthLayout";
import style from "../../componentes/AuthLayout/AuthLayout.module.css";

export function Cadastro() { // declarando o componente
    const { mostrarAlerta } = useAlert();

    const [nome, setNome] = useState('');
    const [email, setEmail] = useState('');
    const [senha, setSenha] = useState('');
    const [confirmarSenha, setConfirmarSenha] = useState('');
    const [verSenha, setVerSenha] = useState('password');

    const navigate = useNavigate();

    const isFormValid = () => {
        return nome.trim().length > 0 && email.trim().length > 0 && senha.length >= 8;
    };

    function handleSenha() {
        setVerSenha(verSenha === "password" ? "text" : "password");
    }


    async function handleCadastro(e) {
        e.preventDefault();

        if (!isFormValid()) {
            mostrarAlerta("Preencha todos os campos e use uma senha com no mínimo 8 caracteres", "warning");
            return;
        }

        if (senha !== confirmarSenha) {
            mostrarAlerta("As senhas não coincidem", "warning");
            return;
        }

        try {
            await UsuarioAPI.cadastrarAsync(nome, email, senha);

                mostrarAlerta(`Cadastro realizado com sucesso!`, "success", () => {
                    navigate("/");
                })
            }
         catch (error) {
            if (error.response?.status === 400) {
                mostrarAlerta("Dados inválidos, confira as informações e tente novamente", "danger");
            } else if (error.response?.status === 409) {
                mostrarAlerta("Este e-mail já está cadastrado", "danger");
            } else {
                mostrarAlerta("Erro ao realizar o cadastro", "danger");
            }
        }
    }


    return (
        <AuthLayout
            titulo="Crie sua conta"
            subtitulo="Preencha os dados abaixo para começar."
        >
            <Form onSubmit={handleCadastro}>
                <Form.Group controlId="formNome" className={style.grupo_campo}>
                    <Form.Label className={style.rotulo}>Nome completo</Form.Label>
                    <div className={style.campo_com_icone}>
                        <span className={style.icone_input} aria-hidden="true">
                            <FiUser />
                        </span>
                        <Form.Control
                            type="text"
                            placeholder="Digite seu nome completo"
                            name="nome"
                            value={nome}
                            onChange={(e) => setNome(e.target.value)}
                            maxLength={100}
                            required
                            className={`${style.campo_input} ${style.campo_input_com_icone}`}
                        />
                    </div>
                </Form.Group>

                <Form.Group controlId="formEmail" className={style.grupo_campo}>
                    <Form.Label className={style.rotulo}>E-mail</Form.Label>
                    <div className={style.campo_com_icone}>
                        <span className={style.icone_input} aria-hidden="true">
                            <FiMail />
                        </span>
                        <Form.Control
                            type="email"
                            placeholder="Digite seu e-mail"
                            name="email"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            maxLength={100}
                            required
                            className={`${style.campo_input} ${style.campo_input_com_icone}`}
                        />
                    </div>
                </Form.Group>

                <Form.Group controlId="formSenha" className={style.grupo_campo}>
                    <Form.Label className={style.rotulo}>Senha</Form.Label>
                    <div className={`${style.campo_senha} ${style.campo_com_icone}`}>
                        <span className={style.icone_input} aria-hidden="true">
                            <FiLock />
                        </span>
                        <Form.Control
                            type={verSenha}
                            placeholder="Crie uma senha forte"
                            name="senha"
                            value={senha}
                            onChange={(e) => setSenha(e.target.value)}
                            maxLength={50}
                            required
                            className={`${style.campo_input} ${style.campo_input_com_icone} ${style.campo_senha_input}`}
                        />
                        <button
                            type="button"
                            onClick={handleSenha}
                            className={style.botao_ver_senha}
                            aria-label={verSenha === "password" ? "Mostrar senha" : "Ocultar senha"}
                        >
                            {verSenha === 'password' ? <IoIosEyeOff aria-hidden="true" /> : <IoIosEye aria-hidden="true" />}
                        </button>
                    </div>
                </Form.Group>

                <Form.Group controlId="formConfirmarSenha" className={style.grupo_campo}>
                    <Form.Label className={style.rotulo}>Confirmar senha</Form.Label>
                    <div className={style.campo_com_icone}>
                        <span className={style.icone_input} aria-hidden="true">
                            <FiLock />
                        </span>
                        <Form.Control
                            type={verSenha}
                            placeholder="Confirme sua senha"
                            name="confirmarSenha"
                            value={confirmarSenha}
                            onChange={(e) => setConfirmarSenha(e.target.value)}
                            maxLength={50}
                            required
                            className={`${style.campo_input} ${style.campo_input_com_icone}`}
                        />
                    </div>
                </Form.Group>

                <button type="submit" className={style.botao_submit}>Criar conta</button>

                <p className={style.texto_rodape}>
                    Já tem conta?{" "}
                    <Link to="/" className={style.link_rodape}>Entre</Link>
                </p>
            </Form>
        </AuthLayout>
    );
}