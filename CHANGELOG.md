# Histórico

## 0.9.0 · 13 de dezembro de 2026 · Avaliação local

- Dock encostado na borda inferior e painel Em segundo plano com acesso à bandeja do Windows.
- Modo gamer temporário ou automático em tela cheia. Pausa da animação e dos widgets com restauração dos ajustes.
- Leitura econômica de sensores, redução de alocações do monitor de GPU e menos trabalho enquanto as preferências ficam minimizadas.
- Foco de teclado mais visível, nomes acessíveis e navegação do painel em português e inglês.

## 0.8.0 · 13 de dezembro de 2026 · Avaliação local

- Preferências com 17 seções nos dois idiomas, visão geral, diagnóstico, ajustes de tamanho e movimento e atalho configurável para o dock.
- Quatro perfis iniciais, salvamento de perfis próprios, importação, exportação e alternância temporária por aplicativo.
- Ícones locais para os fixados, seleção de monitor e mapa de posicionamento por componente.
- Três paisagens animadas com prévia, velocidade, pausa e execução independente. A animação vem desativada.

## 0.7.0 · 13 de dezembro de 2026 · Publicada em v0.7.0

- Processo independente AetherDesktop.Recovery.exe com atalho de emergência configurável, supervisão da interface e restauração da barra em caso de desconexão ou travamento.
- Página de segurança e recuperação em português e inglês. A ocultação da barra original é opcional e restrita à sessão. O início automático exige ativação pelo usuário e tem proteção contra ciclos de falha.
- Modo seguro, restauração por linha de comando e preparação para remover a versão portátil.
- Bancada de duas janelas descartáveis para testar a recuperação entre processos sem interferir no Explorer.

## 0.6.0 · 13 de dezembro de 2026 · Aprovada

- Central de controle pelo ícone da barra superior, pelas preferências ou por Ctrl + Alt + C. Atalho personalizável com detecção de conflito e restauração.
- Volume, mudo, saída atual, brilho de telas compatíveis e comandos da sessão de mídia. A Central compartilha a sessão com a barra.
- Indicador de conexão, Wi-Fi e Bluetooth conforme disponibilidade. Acesso aos ajustes de som, tela, rede, pareamento e Assistente de foco do Windows.
- Interrupção das leituras ao fechar o painel. A versão preserva os arquivos de configuração existentes.

## 0.5.0 · 13 de dezembro de 2026 · Aprovada

- Launchpad com grade adaptável, pesquisa local imediata, páginas, navegação por teclado, fundo translúcido e animações que respeitam as preferências do Windows.
- Criação e edição de pastas, reordenação e fixação de aplicativos no dock. Organização persistida em launchpad.json, com validação e backup.
- Lançamento pelo dock, pelas preferências ou com Ctrl + Alt + L. Atalho personalizável com detecção de conflitos.
- Catálogo compartilhado com Aether Search e dock, ícones do Windows carregados por página e suporte a fixações por identidade do catálogo.

## 0.4.0 · 13 de dezembro de 2026 · Aprovada

- Aether Search com acesso pela lupa do dock, preferências ou atalho global configurável. Detecção de conflitos e navegação por teclado.
- Catálogo do Windows, busca de arquivos e pastas no índice com alternativa local limitada, configurações, calculadora e histórico opcional com limpeza.
- Consultas assíncronas canceláveis, comandos em português e inglês, pesquisa web explícita e confirmação para desligar, reiniciar ou suspender.
- Inclui a barra superior sem o botão da marca e com fechamento automático dos painéis.

## 0.3.0 · 13 de dezembro de 2026 · Aprovada

- Correção na avaliação local com transparência real do fundo entre 0% e 100%, leitura de zonas térmicas do Windows e detecção da GPU NVIDIA em repouso.
- Barra superior com reserva temporária de espaço e oito widgets configuráveis. Removido o botão da marca no topo e incluído o fechamento automático ao sair do indicador e do painel.
- Painéis para CPU, GPU, RAM, sensores compatíveis, tráfego, bateria, mídia e calendário mensal.
- Comandos de mídia por sessão do Windows, coleta cancelável e avisos de indisponibilidade em português e inglês.
- Preferências dos widgets com backup e tratamento de formatos futuros. Novos testes de armazenamento, cálculo de taxas e integração gráfica.

## 0.2.0 · 12 de dezembro de 2026 · Aprovada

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
