import { useNavigate, Link } from "react-router-dom";
import { Form } from "react-bootstrap";
import { useState } from "react";
import { IoIosEye, IoIosEyeOff } from "react-icons/io";
import { FiMail, FiLock } from "react-icons/fi";
import { useAlert } from "../../componentes/Alert/AlertContext";
import LoginAPI from "../../Services/loginAPI";
import { AuthLayout } from "../../componentes/AuthLayout/AuthLayout";
import style from "../../componentes/AuthLayout/AuthLayout.module.css";
import { salvarSessao } from "../../Services/sessao";


export function Login() { //declarando o componente
    const { mostrarAlerta } = useAlert();

    const [email, setEmail] = useState('');
    const [senha, setSenha] = useState('');
    const [verSenha, setVerSenha] = useState('password');

    const navigate = useNavigate();

    const isFormValid = () => {
        return email.trim().length > 0 && senha.length >= 8;
    };


    function handleSenha() {
        setVerSenha(verSenha === "password" ? "text" : "password");
    }


    // É chamada quando o formulário é enviado
    //Valida, pergunta ao servidor e conforme a resposta, ou leva para a home ou avisa que deu errado 
    async function handleLogin(e) {
        e.preventDefault(); //Impede que a pagina seja recarregada ao enviar 

        if (!isFormValid()) {
            mostrarAlerta("Insira um e-mail válido e uma senha com no minimo 8 caracteres", "warning");
            return;
        }

        try {
            const response = await LoginAPI.loginAsync(email, senha);
            const { token, nome, email: emailUsuario } = response.data; 


            if (!token) {
                mostrarAlerta("Resposta inválida do servidor", "danger");
                return;
            }

            salvarSessao({ token, nome, email: emailUsuario });

            //Responsavel por guardar os dados do usuário no local storage, exibir o alerta de boas vindas e redirecionar para a rota home 
            if (response?.status === 200) {
                mostrarAlerta(`Bem-Vindo, ${response.data.nome}!`, "success", () => {
                    navigate("/home");
                });
            }
        } catch (error) {
            if (error.response?.status === 400) {
                mostrarAlerta("Login inválido", "danger");
                setEmail("");
                setSenha("");
            } else if (error.response?.status === 401) {
                mostrarAlerta("Senha incorreta, por favor tente novamente", "danger")
                setSenha("");
            }
            else {
                mostrarAlerta("Erro ao fazer login", "danger");
            }
        }
    }



    return (
        <AuthLayout
            titulo="Acesse sua carteira"
            subtitulo="Entre para acompanhar o que importa para você."
        >
            <Form onSubmit={handleLogin}>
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
                            placeholder="Digite sua senha"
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
                <button type="submit" className={style.botao_submit}>Entrar</button>

                <p className={style.texto_rodape}>
                    Não tem conta? {" "}
                    <Link to="/cadastro" className={style.link_rodape}>Cadastre-se</Link>
                </p>
            </Form>
        </AuthLayout>
    )

}