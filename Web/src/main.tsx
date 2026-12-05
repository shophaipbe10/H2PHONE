import ReactDOM from 'react-dom/client'
import '@ant-design/v5-patch-for-react-19'
import '@/index.css'
import App from './App'
import { Providers } from './Providers'

ReactDOM.createRoot(document.getElementById('root')!).render(
  // <React.StrictMode>
  <Providers>
    <App />
  </Providers>,
  // </React.StrictMode>,
)
