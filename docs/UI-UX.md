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
