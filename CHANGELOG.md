# Histórico

## 0.2.0 · 12 de dezembro de 2026 · Avaliação local

- Prévias ao vivo via DWM, escolha de janelas, paginação, alternativa textual e ajuste de atraso.
- Ampliação dos ícones e vizinhos, recolhimento opcional e detecção de tela cheia no monitor principal.
- Identidade por janela, sinalização de pedidos de atenção compatíveis e controles em português e inglês.
- Esquema v2 do dock com migração automática da v1. Reutilização de ícones e controles, atualização de título sem reconstruir toda a faixa e agrupamento das gravações do controle de atraso.
- Pacote portátil em arquivo único com compressão externa para reduzir a memória residente observada.
- Correção para manter o dock revelado enquanto o ponteiro fica parado no limite inferior da tela.

## 0.1.0 · 12 de dezembro de 2026 · Aprovada

- Novo dock WPF flutuante com ícones dos executáveis, indicadores, agrupamento básico e separação entre fixados e temporários.
- Ações para abrir, minimizar, restaurar e selecionar janelas, menu de contexto, botão do meio, fixação e reordenação por arraste.
- Preferências do dock em português e inglês, visibilidade por sessão, lista de fixados e controles de ordem.
- Armazenamento de dock independente com migração, backup, validação e escrita atômica. Novos testes do núcleo e integração WPF.
- Integração Win32 em projeto separado sem novos pacotes. A barra original continua visível.

## 0.0.1 · 12 de dezembro de 2026 · Validação local

- Adicionada a solução .NET 10 com WPF, MVVM, injeção de dependências, configuração por usuário e logs rotativos.
- Implementados temas claro e escuro, cores de destaque, prévia de vidro, idioma, restauração dos padrões e instância única por sessão.
- Criadas migração de esquema, escrita atômica, recuperação por backup e proteção de arquivos futuros.
- Adicionados testes xUnit, integração WPF, documentação e compilação portátil win-x64 para avaliação.
- Corrigidos o cancelamento nos testes, a renderização do fundo e o isolamento do teste WPF.

Sem instalação automática ou alterações na interface original do Windows. Fundação aprovada pelo titular.
