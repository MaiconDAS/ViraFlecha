# ViraFlecha

**2.000 fases de campanha e 4.500 mapas livres para Windows.** Encontre uma saída para cada seta, abra espaço para as próximas e escolha a hora certa de usar as laranjas. A campanha funciona offline, sem limite de tempo, anúncios ou cadastro.

[Baixar para Windows](https://github.com/MaiconDAS/ViraFlecha/releases/latest/download/ViraFlecha.exe) · [Versões](https://github.com/MaiconDAS/ViraFlecha/releases) · [Relatar um problema](https://github.com/MaiconDAS/ViraFlecha/issues/new/choose)

![Fase 2 no tema escuro](docs/escuro.png)

## Primeira partida

1. Baixe o arquivo **ViraFlecha.exe** em [Releases](https://github.com/MaiconDAS/ViraFlecha/releases/latest). Para jogar, basta o executável.
2. Abra o jogo em um PC com Windows de 64 bits e .NET Framework 4.8. A versão inicial não tem assinatura digital.
3. Clique em **Iniciar campanha** ou escolha **Modo livre**. Siga a direção da ponta até a borda. Se outra peça cruzar a trajetória, libere o caminho primeiro.

| Controle | Ação |
| --- | --- |
| Clique curto | Solta a seta selecionada em qualquer ponto do traço |
| Segurar o botão esquerdo | Mostra a saída ou o primeiro obstáculo. Soltar encerra a consulta |
| Roda do mouse | Zoom de 50% a 500% em torno do cursor |
| Pressionar a roda e arrastar | Move o tabuleiro em qualquer zoom, mesmo a 50% |
| Tecla 0 | Centraliza o tabuleiro e restaura o zoom de 100% |
| G ou botão Grade | Alterna as linhas de referência |
| Esc ou Sair | Pede confirmação para voltar ao menu na campanha e no Modo livre. Esc cancela a confirmação |

## Personalização

Abra **Configurações** no menu. Em **Geral**, escolha o tema claro ou escuro e ajuste o som. Em **Flechas**, selecione uma das dez opções iniciais ou uma das cinco recompensas. O desenho não altera o alcance dos cliques. A aba com o globo permite trocar entre português, inglês, chinês simplificado, hindi, espanhol, árabe, francês, bengali, indonésio e urdu. As escolhas ficam salvas neste perfil do Windows.

## Campanha

Cada um dos 200 capítulos tem nove fases comuns e um chefão. A quantidade de setas nas fases comuns cresce linearmente de 180 até 452, com arredondamento. O chefão multiplica a quantidade da fase anterior por 2, por 2,25 nas fases múltiplas de 50 ou por 2,5 nas múltiplas de 100. As fases 1.000 e 2.000 usam 3 e 4 vezes, respectivamente. Vale somente o maior multiplicador.

A tela de conclusão mostra tempo, erros, jogadas e maior combo. Vencer sem erros rende três estrelas, com um ou dois erros rende duas e com três ou mais rende uma. O tempo começa após a apresentação e continua ao voltar ao checkpoint.

Vença 2, 10, 20, 100 e 200 chefões para liberar as flechas Rubi, Esmeralda, Dourada, Diamante e Lendária. As vitórias contam a partir desta versão. Ao importar progresso antigo, o jogo mantém o número da fase até o limite de 2.000.

## Modo livre

Escolha uma dificuldade para sortear um dos 1.500 mapas dela. Não há sequência ou aumento progressivo. **Sortear outro** mantém a dificuldade e evita repetir o último mapa daquela categoria na sessão. Uma nova tentativa após derrota mantém o tabuleiro. As vitórias entram no histórico local sem alterar a fase da campanha.

| Dificuldade | Grade | Características |
| --- | --- | --- |
| Fácil | 38 × 21 | Pode vencer sem bônus. |
| Médio | 78 × 37 | De 75 a 114 camadas de bloqueio, com limite de jogadas. |
| Difícil | 106 × 50 | Pelo menos 500 setas e 150 camadas de bloqueio. |

Uma camada reúne as setas que poderiam sair juntas depois que todas as camadas anteriores saíssem, sem usar o poder das laranjas.

## Como vencer

Cada mapa começa com duas ou três saídas em cantos distintos. Cada uma permite remover pelo menos cinco setas sem abrir os outros cantos. Há uma solução verificada a partir de cada saída.

Cada retirada manual bem-sucedida usa uma jogada. Esvazie o tabuleiro antes de esgotar o limite. As retiradas automáticas economizam jogadas.

- **Brancas** seguem a direção da ponta. Uma saída livre pode abrir outras rotas.
- **Vermelhas** já custaram uma vida. Elas saem automaticamente assim que todos os obstáculos à frente desaparecem. Repetir a colisão na mesma seta não custa outra vida.
- **Laranjas** removem de cinco a oito brancas pela distância entre as pontas, mesmo bloqueadas. Se restarem menos de cinco, levam todas as brancas. Passe o mouse sobre uma laranja livre para ver os alvos atuais.
- **Seis vidas por tentativa.** Ao atingir metade das retiradas, o jogo registra um checkpoint. Se as vidas acabarem, você pode voltar a esse ponto com seis vidas ou recomeçar. Ao sair ou fechar o jogo, a próxima entrada na fase restaura o checkpoint com seis vidas e as jogadas disponíveis naquele ponto. Cada dificuldade do Modo livre guarda um mapa. Sortear outro só substitui esse registro ao atingir 50% no novo mapa. Se as jogadas acabarem com setas restantes, o mapa recomeça do zero. Limpar a última seta na última jogada garante a vitória.

Na campanha, **Próximo** abre a próxima fase e **Sair** retorna ao menu. A fase desbloqueada fica salva. Depois da fase 2.000, a campanha volta à primeira.

<details>
<summary>Ver tema claro, grade e controles de áudio</summary>

![Fase 1 no tema claro com grade](docs/claro.png)
![Configurações de tema, volume e silêncio](docs/configuracoes.png)

</details>

## Dados locais

O jogo não envia estatísticas pela rede. Cada perfil do Windows tem seus próprios arquivos em %LOCALAPPDATA%. Os nomes antigos foram mantidos para preservar o progresso entre versões.

| Arquivo | Conteúdo |
| --- | --- |
| Fluxo-campanha100.txt | Número da fase desbloqueada |
| Fluxo-campanha100.txt.viraflecha | Tema, histórico de vitórias, maior combo, volume, silêncio e grade |

Antes dos 50%, sair descarta a tentativa. Para migrar o progresso, feche o jogo e copie os dois arquivos e os checkpoints .half2.0 a .half2.3 existentes ao lado deles para o perfil de destino. Compartilhar só o executável não transfere seu histórico.

## Compilação e testes

Em Windows x64 com o compilador do .NET Framework instalado, abra o PowerShell na raiz do projeto.

~~~powershell
.\Compilar.cmd
.\Compilar.cmd test
~~~

A primeira chamada gera **dist/ViraFlecha.exe**. A segunda também percorre uma solução de cada fase. Os testes usam a lógica de colisão e bônus do jogo sem abrir a janela nem alterar o progresso. Não há pacotes NuGet para instalar.

| Pasta | Conteúdo |
| --- | --- |
| src | Código C#, Windows Forms, desenho em GDI+ e reprodução de efeitos com WinMM |
| assets | Campanha, efeitos e ícone incorporados ao executável |
| tests | Validação de rotas e dados de referência |
| docs | Capturas e [relatório por fase](docs/validacao.csv) |

A verificação da campanha executa **606.098 jogadas** com o bônus dinâmico. O relatório registra uma solução possível, sem afirmar que ela é a mais curta.

## Licença e créditos

O [código é distribuído sob a licença MIT](LICENSE). A campanha, as rotas, os sons, o ícone, o logotipo e as imagens têm [termos próprios](ASSETS.md). A licença do código não concede direitos sobre a marca ViraFlecha.

Projeto de [MaiconDAS](https://github.com/MaiconDAS), desenvolvido com assistência do Codex. Os efeitos foram gerados com Sound e editados para o jogo. As fases são próprias e fixas. Nenhum arquivo de progresso pessoal é necessário para compilar ou testar.
