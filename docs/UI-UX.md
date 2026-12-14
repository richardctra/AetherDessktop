# Interface e interação

A marca combina uma letra A geométrica e um triângulo interno. O ícone, a paisagem vetorial e o símbolo na navegação são originais. Segoe UI e Segoe MDL2 Assets vêm do Windows e permanecem instaladas pelo sistema.

| Elemento | Padrão |
| --- | --- |
| Janela | 936 × 646 DIPs, mínimo 776 × 450, rolagem vertical |
| Fundo escuro / claro | #11121B / #F5F6FB |
| Acento | #818CF8 |
| Alternativas | #60B5FF, #37D4B3, #FFB163, #F382AF, #B897FF |
| Cartão | Opacidade 55%, raio 21 DIPs, desfoque WPF recortado sobre arte local |
| Idioma | pt-BR em sistemas de língua portuguesa, en-US nos demais |

Aparência é a tela inicial. O relógio usa hora local e data do idioma escolhido. A cor selecionada recebe contorno e marca de confirmação. O controle de opacidade mostra um percentual numérico. O estado da gravação usa texto. A página Idioma muda os recursos imediatamente. Sobre explica o escopo e a localização dos arquivos. Restaurar padrões afeta todas as preferências atuais, inclusive o idioma.

![Tema claro e interface em inglês](images/appearance-en.png)

A janela pode ser movida pela faixa superior e redimensionada pelas bordas. Tab e Shift+Tab percorrem os controles. As setas ajustam seleções e o valor de opacidade. Verificar com leitores de tela, alto contraste e múltiplos DPIs antes da distribuição.

## Decisões para as próximas versões

Dock inferior centralizado com ícones originais de 34 DIPs, barra superior de 30 DIPs, animações de 200 ms e prévias após 500 ms. Manter personalização e alternativa legível para efeitos indisponíveis. Somente categorias funcionais devem aparecer na navegação.

## Dock 0.1.0

O botão da marca recupera a janela principal. O botão + abre o seletor de executáveis. Os ícones de 34 DIPs ficam em áreas de clique de 50 × 50 DIPs. Um ponto na cor de destaque sinaliza uma janela aberta e um contador mostra grupos maiores. Divisores distinguem a marca, os fixados e os temporários. Se faltar espaço, a faixa rola horizontalmente.

Durante o arraste, uma linha indica o novo ponto de inserção. A remoção exige ultrapassar a margem de 24 DIPs ao redor do dock. As setas e o botão Desafixar na página Dock fornecem uma alternativa. A visibilidade é temporária. A redefinição de aparência e idioma preserva as fixações.

![Dock no teste WPF](images/dock.png)

## Dock 0.2.0

As áreas de clique continuam medindo 50 × 50 DIPs. O ícone sob o ponteiro cresce para 134%, o primeiro vizinho para 115% e o segundo para 105%. O efeito dura 200 ms e respeita a opção de animação do Windows. O ponto inferior marca execução, o contador indica janelas e o ponto âmbar superior indica atenção.

As prévias usam de um a quatro cartões por página conforme a largura disponível. O atraso inicial é de 500 ms, configurável de 200 a 1500 ms. O cursor dispõe de 320 ms para atravessar o espaço até a prévia. Um clique no cartão seleciona a janela. Se estiver minimizada, o título e a indicação de estado substituem a miniatura.

O recolhimento automático vem desativado. Quando ligado, o atraso de saída é de 900 ms. A área de revelação abrange a largura do dock nos 8 DIPs inferiores da área útil e o espaço até o limite físico do monitor primário. A opção de ocultar durante tela cheia é independente e vem ligada.

![Controles do dock 0.2.0](images/dock-settings.png)

## Barra superior · 0.3.0

A faixa usa 32 DIPs e segue o tema e a cor de destaque. Cada tema usa a própria cor de fundo sobre uma janela transparente. O controle de transparência independente começa em 55%. A 100%, apenas o conteúdo e as áreas de interação dos botões permanecem. Os painéis mantêm o contraste original. A marca fica no dock inferior. A barra superior mantém apenas os indicadores à direita. O conjunto de indicadores reduz a escala se faltar espaço. Cada um abre um painel ancorado ao botão. O título da música é abreviado somente na faixa. Sair da área do ícone e do painel por 180 ms fecha o painel. Esse intervalo permite atravessar o espaço entre as duas áreas. A engrenagem abre a página de personalização. As setas sobem e descem itens na lista e a ordem horizontal acompanha imediatamente.

A indicação — representa uma amostra ainda ausente. Os detalhes distinguem o sensor desligado, indisponibilidade e ausência de bateria. No calendário, o contorno identifica hoje e o preenchimento marca a seleção local. A seleção não cria eventos nem altera o relógio do Windows.

A temperatura na faixa identifica a origem. Se a CPU estiver indisponível, o rótulo Zona identifica o maior valor das zonas térmicas fornecidas pelo firmware ao Windows. O painel separa cada zona e o estado de energia da GPU.

![Temperaturas](images/temperatures.png)

![Configuração](images/widget-settings.png)

![Seletor de data](images/calendar.png) ![Painel de RAM](images/ram.png)

## Aether Search · 0.4.0

A lupa fica no dock ao lado da marca. A janela de pesquisa aparece no terço superior da área útil, com foco no campo de texto. Os exemplos mostram categorias distintas. Com histórico habilitado, as últimas consultas usadas substituem os exemplos. Selecionar um exemplo ou item recente preenche o campo. Uma segunda ação escolhe um resultado. A faixa inferior indica o efeito de Enter. Esc e clique fora fecham a pesquisa.

As preferências de pesquisa incluem o atalho global, a abertura manual, o controle de histórico, a limpeza e uma referência de comandos. As mensagens de conflito oferecem alternativas. O painel de confirmação de energia exige uma resposta afirmativa e identifica a ação no título.

![Sugestões](images/search.png)

![Resultados de configurações](images/search-results.png)

![Preferências](images/search-settings.png)

## Launchpad · 0.5.0

O botão de quatro quadrados no dock abre uma grade sobre fundo translúcido na área útil principal. A grade adapta a quantidade de colunas e linhas ao espaço disponível. A busca recebe o foco ao abrir e inclui o conteúdo das pastas. Esc fecha o painel inteiro. Dentro de uma pasta, Backspace volta um nível com o campo vazio.

![Grade paginada com uma pasta e aplicativos do Windows](images/launchpad.png)

Para criar uma pasta, arraste um aplicativo até o centro de outro. Para mudar a ordem, solte junto à borda. Durante o arraste, manter o ponteiro sobre a seta lateral por 650 ms muda de página. Limpe a pesquisa para reorganizar a grade. Ctrl + setas move a seleção e Shift + F10 abre as ações. Ao abrir um aplicativo com sucesso, o painel fecha e libera o dock. As transições de opacidade de entrada e saída respeitam a preferência de animações do sistema.

![Preferências e atalho do Launchpad](images/launchpad-settings.png)

## Central de controle · 0.6.0

O ícone de dois controles deslizantes fica no canto direito da barra. O painel acompanha o tema, o idioma e a cor de destaque. O indicador superior informa a conectividade. Os cartões de Wi-Fi e Bluetooth mostram o estado quando o Windows permite a leitura. A seta abre as opções do Windows. **Configurar** indica que o próprio cartão também leva às opções.

![Central sem sessão de mídia](images/center.png)

Quando uma sessão está disponível, o cartão inferior mostra as informações que o player fornece e os comandos suportados. As capturas de documentação omitem o nome do dispositivo e os dados da mídia.

![Central com controles de mídia e metadados omitidos](images/center-transport.png)

Ao abrir pelo ícone, o ponteiro pode cruzar o espaço entre o ícone e o painel. A tolerância é de 180 ms e o arraste do controle mantém a janela aberta. Ao abrir por teclado, é possível usar Tab e as setas com o ponteiro em outro local. Esc, o X e a perda de foco fecham o painel. Durante uma solicitação de acesso a rádio, o painel aguarda a resposta.

![Preferências da Central de controle](images/center-settings.png)

## Segurança e recuperação · 0.7.0

A página Recuperação mostra o estado do auxiliar, o botão de restauração, a opção de ocultar a barra nesta sessão, o atalho de emergência e a opção de iniciar com o Windows. Um conflito preserva a última combinação válida. Durante a ocultação, o campo de atalho permanece bloqueado. Restaure a barra para alterá-lo.

![Proteção ativa e opções de recuperação](images/recovery.png)

O modo seguro usa a mesma seção de recuperação em uma janela independente. Omite a ocultação da barra e a edição de atalhos. Permite retirar o atalho de início automático e liberar a próxima inicialização após uma falha.

## Preferências · 0.8.0

A Visão geral abre as tarefas mais comuns. Os valores de CPU, memória e tempo em execução pertencem ao processo principal. A captura de teste reflete uma execução da bancada WPF. A página Atalhos leva ao controle responsável por cada combinação.

![Atalhos](images/shortcuts.png)

Em Perfis, salve o visual atual antes de experimentar outro. Excluir um perfil próprio requer confirmação e remove as associações dele. Para desfazer uma troca automática, feche o aplicativo associado ou remova a regra.

![Perfis](images/profiles.png)

Em Monitores, escolha o componente e a tela. Arraste o marcador ou ajuste os dois controles percentuais pelo teclado. A largura completa da barra elimina o deslocamento horizontal. Redefinir posição recupera a referência do componente.

![Posições relativas](images/displays.png)

Na página Papéis de parede, compare as cenas antes de aplicar. O fundo atual permanece em uso durante a escolha.

![Prévia da paisagem](images/wallpapers.png)

## Dock e modo gamer · 0.9.0

A seta após o botão de fixação abre uma grade de quatro colunas com nomes curtos e texto completo ao passar o ponteiro. Use Tab e as setas para navegar, Enter para a ação principal, Shift + F10 para o menu e Esc para sair. As teclas de ação dependem de o painel ter foco. Os botões e interruptores realçam o foco com um contorno. A captura da bandeja fica fora do repositório porque os itens pertencem à sessão local.

![Dock alinhado à base](images/dock.png)

Em Desempenho, o estado do modo gamer aparece no cabeçalho. Se a ativação manual e a automática estiverem ligadas, sair da tela cheia mantém o modo manual.

![Desempenho](images/performance.png)
