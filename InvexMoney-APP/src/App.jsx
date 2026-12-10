import { BrowserRouter, Route, Routes } from 'react-router-dom';
import { Cadastro } from './paginas/Cadastro/Cadastro';
import {AlertProvider} from './componentes/Alert/AlertContext';
import { Login } from './paginas/Login/Login';
import { RotaProtegida } from './componentes/RotaProtegida/RotaProtegida';
import { Home } from './paginas/Home/Home';
import { Portifolio } from './paginas/Portifolio/Portifolio';


function App() {
  return (
    <AlertProvider>
      <BrowserRouter>
        <Routes>
          <Route path='/' element={<Login />} />
          <Route path='/cadastro' element={<Cadastro />} />
          <Route path='/home' element={<RotaProtegida><Home /></RotaProtegida>} />
          <Route path='/portifolio' element={<RotaProtegida><Portifolio /></RotaProtegida>} />
        </Routes>
      </BrowserRouter>
    </AlertProvider>
  );
}

export default App;