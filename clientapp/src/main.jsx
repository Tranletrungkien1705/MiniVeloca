import React from 'react';
import ReactDOM from 'react-dom/client';
import './vinacore-ui/styles/vinacore-responsive.css';
import '@fontsource/barlow-condensed/600.css';
import '@fontsource/barlow-condensed/700.css';
import './styles.css';
import App from './App.jsx';
import { VinaI18nProvider } from './vinacore-ui/index.js';

ReactDOM.createRoot(document.getElementById('root')).render(
  <React.StrictMode>
    <VinaI18nProvider>
      <App />
    </VinaI18nProvider>
  </React.StrictMode>
);
