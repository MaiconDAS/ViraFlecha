# ViraFlecha

> **A versão 5.0 reinicia o progresso.** Na primeira abertura, Windows e Android apagam o perfil anterior do aplicativo, incluindo nome, preferências, estatísticas e checkpoints. Não há cópia automática desse perfil. Backups de versões anteriores são incompatíveis. As próximas aberturas mantêm as novas partidas.

**2.000 fases de campanha, 200 chefões e 4.500 mapas livres.** ViraFlecha é um jogo de lógica em Rust para Windows e Android. Encontre uma saída para cada seta, abra espaço para as próximas e escolha a hora certa de usar os poderes. A campanha funciona offline, sem limite de tempo, anúncios ou conta online. O nome do jogador e o progresso ficam no dispositivo.

| Plataforma | Download oficial | Instalação |
| --- | --- | --- |
| Windows x64 | [ViraFlecha.exe](https://github.com/MaiconDAS/ViraFlecha/releases/latest/download/ViraFlecha.exe) | Execute diretamente, sem instalador. |
| Android 8+ ARM64 | [ViraFlecha.apk](https://github.com/MaiconDAS/ViraFlecha/releases/latest/download/ViraFlecha.apk) | APK de teste. Para atualizar, instale sobre a versão anterior. |

[Notas da versão](https://github.com/MaiconDAS/ViraFlecha/releases/latest) · [Verificação SHA-256](https://github.com/MaiconDAS/ViraFlecha/releases/latest/download/SHA256SUMS.txt) · [Relatar falha](https://github.com/MaiconDAS/ViraFlecha/issues/new/choose)

![Fase 1.723 no tema escuro](docs/escuro.png)

## Atualizações pelo GitHub

**Instale uma vez a versão 4.3.0 ou posterior (APK 0.6-dev ou posterior).** Versões anteriores ainda exigem download manual. O jogo funciona offline. Ao chegar ao menu, ele consulta a última versão pública em segundo plano, com intervalo de 24 horas após uma consulta bem-sucedida. A conexão HTTPS com o GitHub não envia o nome, o progresso ou estatísticas do jogador.

- **Atualizar** baixa o pacote da plataforma e mostra o progresso. O jogo verifica a assinatura do manifesto, o tamanho e o SHA-256 antes de instalar.
- **Agora não** adia o aviso. **Ignorar esta versão** silencia aquela versão nas consultas automáticas. **Configurações → Verificar atualizações** consulta o GitHub imediatamente, inclusive para versões ignoradas.
- No Windows, mantenha o executável em uma pasta gravável. O jogo troca o EXE, abre a versão nova e deixa uma cópia da anterior com extensão `.previous`. Se a abertura falhar, o jogo tenta restaurar a cópia.
- No Android, autorize o ViraFlecha como fonte de instalação se o sistema pedir. Confirme a atualização no instalador. **Não desinstale o jogo para atualizar.** A versão da publicação é compartilhada entre as plataformas e pode diferir da versão interna do APK.

[Processo de publicação e verificação](docs/atualizacoes.md)

## Android em teste

Baixe **ViraFlecha.apk** no celular ou tablet ARM64 com Android 8 ou posterior. Abra o arquivo para instalar. Na primeira abertura, escolha entre Automático, Claro e Escuro. Automático acompanha o tema do dispositivo. [Veja os gestos e as prévias para celular e tablet](android/README.md).

Em **Configurações → Celular**, ajuste a vibração, a tela cheia e o lado dos controles. Toque em **+ 100%** para ampliar de acordo com o tamanho das células. Toque novamente para voltar à visão geral.

## Combo visual

A partir do terceiro acerto seguido, o rodapé mostra o combo. Cada toque válido conta uma vez, mesmo quando libera várias flechas. A barra abaixo do contador esvazia em 4 segundos e volta a encher a cada acerto. Uma colisão ou o fim do tempo encerra a sequência. As instruções de poderes e de rota têm prioridade. O efeito é visual e não altera a pontuação.

## Primeira partida no Windows

1. Baixe o arquivo **ViraFlecha.exe** em [Releases](https://github.com/MaiconDAS/ViraFlecha/releases/latest). Para jogar, basta o executável.
2. Abra o jogo em um PC com Windows x64 e suporte gráfico ao wgpu. O executável dispensa o .NET e não tem assinatura Authenticode.
3. Escolha um nome de até 24 caracteres ou restaure um backup existente. Clique em **Iniciar campanha** ou escolha **Modo livre**. Siga a direção da ponta até a borda. Se outra peça cruzar a trajetória, libere o caminho primeiro.

| Controle | Ação |
| --- | --- |
| Clique curto | Solta a seta sob o cursor no início do clique, mesmo se o mouse já estiver se movendo para a próxima |
| Segurar o botão esquerdo | Mostra a saída ou o primeiro obstáculo. Soltar encerra a consulta |
| Roda do mouse | Zoom de 50% a 500% em torno do cursor |
| Pressionar a roda e arrastar | Move o tabuleiro em qualquer zoom, mesmo a 50% |
| Tecla 0 | Centraliza o tabuleiro e restaura o zoom de 100% |
| G ou botão Grade | Alterna as linhas de referência |
| Esc ou Sair | Pede confirmação para voltar ao menu na campanha e no Modo livre. Esc cancela a confirmação |

## Personalização

Abra **Configurações** no menu. Em **Geral**, escolha o tema claro ou escuro e ajuste o som. Em **Flechas**, selecione uma das dez opções iniciais ou uma das cinco recompensas. O desenho não altera o alcance dos cliques. A aba **Idioma** permite trocar entre português, inglês, chinês simplificado, hindi, espanhol, árabe, francês, bengali, indonésio e urdu. As escolhas ficam salvas no perfil local.

### Rastros e efeitos

**Configurações → Rastros** agora oferece dez estilos com prévia nos temas claro e escuro, além da opção de jogar sem rastro. Orvalho vem ativo. As vitórias nos chefões 10, 60, 150, 350, 750, 1.250 e 1.800 liberam Pulso, Cometa, Brasa, Prisma, Órbita, Aurora e Eclipse. Supernova e Halo chegam nas fases 1.900 e 2.000.

Cada poder ganhou uma animação própria. As brancas liberadas pela laranja recebem uma marca temporária. Escudo, cura e multiplicador também aparecem no painel da partida. Nenhum efeito altera as regras ou exige esperar para jogar.

## Desempenho no Android

Em **Configurações → Celular**, escolha Econômico (30 FPS), Equilibrado (60 FPS, padrão) ou Fluidez máxima (taxa nativa solicitada à tela). As taxas são limites durante animações e dependem do aparelho. O jogo reduz o trabalho quando a tela está parada. Consulte os [perfis de desempenho](android/README.md#desempenho).

## Mais

- **Jogar** abre o Desafio diário e o Zen. O diário usa o mesmo mapa médio para todos a cada dia UTC, sem depender de rede ou dos desbloqueios. Zen sorteia um tabuleiro fácil sem limite de vidas ou jogadas. Ambos usam flechas comuns e guardam partidas separadas.
- **Recorde** reúne tempo, jogadas, erros, sequência, tentativas, estrelas e o histórico semanal. Retomar o checkpoint ou continuar uma partida não conta como nova tentativa.
- **Estilo** mostra títulos e paletas nas fases 10, 100, 500 e 1.400, flechas nas fases 1.600 e 2.000 e três conquistas secretas.
- **Configurações** permite reduzir movimentos, identificar poderes por números e ajustar três volumes relativos ao volume geral.

![Estilos de rastro e fases de desbloqueio](docs/rastros.png)

## Campanha

Cada capítulo traz nove fases comuns e um chefão. A fase 1 tem 90 setas em 40 × 22 casas. O limite de jogadas só começa a exigir economia depois da fase 200. A pressão cresce até a fase 600 e se intensifica a partir da 1.400. O último chefão tem 2.622 setas, 341 camadas de bloqueio e 2.314 jogadas. A dificuldade varia entre mapas do mesmo capítulo.

A tela de conclusão mostra tempo, erros, jogadas e o maior número de setas retiradas em uma jogada. O combo visual mede acertos consecutivos separadamente. Concluir vale uma estrela. Sem restaurar o checkpoint, são duas. Sem restauração e sem perder vidas, são três. O tempo começa após a apresentação e continua ao voltar ao checkpoint.

Vença 2, 10, 20, 100 e 200 chefões para liberar as flechas Rubi, Esmeralda, Dourada, Diamante e Lendária. O desbloqueio usa as vitórias registradas no perfil.

## Fases e perfil

No menu **★ Fases**, escolha o capítulo e selecione uma fase para consultar estrelas, melhor tempo e menor número de jogadas. **Buscar < 3 ★** seleciona a próxima fase concluída que ainda pode melhorar, inclusive em outro capítulo. A busca volta ao início após a última candidata. Toque em **Jogar novamente** aqui ou na tela de vitória. A repetição tem um espaço de salvamento próprio e preserva a campanha e seu checkpoint. Os melhores resultados são guardados separadamente.

A **média do capítulo** usa a melhor nota de cada fase concluída, incluindo o chefão. Com 3, 2 e 3 estrelas, a média parcial é 2,67 de 3 e o painel mostra 3/10 fases. Com dez vitórias perfeitas, a média chega a 3,00. Toque no capítulo para consultar as recompensas.

O **Perfil** registra o tempo ativo, a média por vitória, a precisão, as jogadas certas por minuto, a melhor sequência, as remoções, os chefões e o aproveitamento das laranjas. A previsão usa o ritmo nas vitórias da campanha e a quantidade de setas restantes. Compare os últimos sete dias com os sete anteriores.

[Fases no celular (simulação)](docs/fases-mobile.png) · [Fases no PC](docs/fases.png) · [Perfil de demonstração](docs/perfil.png)

## Laboratório no navegador

Abra [laboratorio.html](docs/laboratorio.html) no navegador após baixar o arquivo. O tabuleiro de treino funciona offline, com todos os poderes disponíveis e sem acesso ao progresso do Windows. Combine a dourada com a roxa para escolher seis brancas. Ative **Obstáculos duplos** para testar uma roxa bloqueada e a travessia dupla da prateada.

## Flechas especiais

As fases 1 a 9 começam apenas com brancas. Cada poder estreia em um chefão e permanece disponível nas fases seguintes. Ao começar uma fase de estreia, selecione **Entendi** ou pressione Enter. A contagem de tempo fica pausada durante o aviso. Passe o mouse sobre uma especial para rever seu efeito.

| Fase | Flecha | Efeito |
| --- | --- | --- |
| 10 | Laranja | Lança até seis brancas livres próximas. Com a dourada, até 12. |
| 20 | Verde | Recupera uma vida até o limite de seis. |
| 50 | Azul | Dá um escudo junto aos corações. Absorve uma falha sem perder vida nem deixar a flecha vermelha. Com a dourada, absorve duas. |
| 500 | Roxa | Precisa de saída livre. Escolha até três brancas destacadas, mesmo bloqueadas, sem gastar vidas nem jogadas. Com a dourada, escolha até seis. |
| 900 | Prateada | Atravessa uma seta sem removê-la, mesmo que cruze vários segmentos dela. |
| 1.400 | Dourada | Dobra o próximo poder usado com sucesso. Jogadas comuns preservam a carga. |

![Seleção da flecha roxa](docs/roxa.png)

## Modo livre

Novas partidas usam somente as flechas já liberadas pela progressão da campanha. Uma partida salva mantém o conjunto original até o fim da tentativa.

Escolha uma dificuldade para sortear um dos 1.500 mapas dela. Não há sequência ou aumento progressivo. **Sortear outro** mantém a dificuldade e evita repetir o último mapa daquela categoria na sessão. Uma nova tentativa após derrota mantém o tabuleiro. As vitórias entram no histórico local sem alterar a fase da campanha.

| Dificuldade | Grade | Características |
| --- | --- | --- |
| Fácil | 38 × 21 | Pode vencer sem bônus. |
| Médio | 78 × 37 | De 75 a 114 camadas de bloqueio, com limite de jogadas. |
| Difícil | 106 × 50 | Pelo menos 500 setas e 150 camadas de bloqueio. |

Uma camada reúne as setas que poderiam sair juntas depois que todas as camadas anteriores saíssem, sem usar o poder das laranjas.

## Como vencer

Cada mapa começa com duas ou três saídas em cantos distintos. Há uma solução verificada a partir de cada saída.

Cada retirada manual bem-sucedida usa uma jogada. Esvazie o tabuleiro antes de esgotar o limite. As retiradas automáticas economizam jogadas.

Quando restam menos jogadas do que setas, o número de **jogadas fica vermelho e em negrito**. Com 20 setas e 17 jogadas, por exemplo, uma laranja que leve três brancas junto deixa 16 setas e 16 jogadas. Nesse momento o alerta desaparece.

- **Brancas** seguem a direção da ponta. Uma saída livre pode abrir outras rotas.
- **Vermelhas** já custaram uma vida. Elas saem automaticamente assim que todos os obstáculos à frente desaparecem. Repetir a colisão na mesma seta não custa outra vida.
- **Laranjas** selecionam as seis brancas livres mais próximas pela distância entre as pontas no instante do clique. Se houver menos, saem só as disponíveis. Cada uma percorre a própria rota. Nenhuma bloqueada, vermelha ou especial entra no bônus. Passe o mouse para conferir os alvos.
- **Seis vidas por tentativa.** Ao atingir metade das retiradas, o jogo registra um checkpoint. Se as vidas acabarem, você pode voltar a esse ponto com seis vidas ou recomeçar. Ao voltar, escolha continuar, restaurar o checkpoint disponível ou recomeçar. Cada dificuldade guarda uma tentativa. Se as jogadas acabarem com setas restantes, o mapa recomeça do zero. Limpar a última seta na última jogada garante a vitória.

Na campanha, **Próximo** abre a próxima fase e **Sair** retorna ao menu. A fase desbloqueada fica salva. Depois da fase 2.000, a campanha volta à primeira.

<details>
<summary>Ver tema claro, grade e controles de áudio</summary>

![Fase 1.723 no tema claro com grade](docs/claro.png)
![Escolha do estilo das flechas](docs/configuracoes.png)

</details>

## Perfil e backup no Windows

O nome aparece no menu. Em **Perfil**, clique no lápis para alterá-lo sem perder as estatísticas. Há um perfil por usuário do Windows. A bandeirinha na metade da barra de progresso muda de cor quando o jogo grava o checkpoint.

1. Entre em **Configurações → Backup → Salvar backup na Área de Trabalho**. O arquivo `.vfsave` inclui nome, preferências, campanha, partidas, checkpoints, estatísticas e recordes.
2. Antes de formatar, copie o arquivo para outro dispositivo ou armazenamento externo. Guarde-o em local privado, pois o conteúdo inclui o nome e não é criptografado.
3. No outro PC, abra o jogo e selecione **Restaurar backup** na primeira tela ou em **Configurações → Backup**. Escolha o arquivo, confira o perfil e a fase e confirme.
4. A restauração substitui o perfil inteiro. Se houver dados no destino, o jogo salva primeiro um arquivo `ViraFlecha-auto-*.vfsave` na Área de Trabalho. Para desfazer, restaure esse arquivo.

## Dados locais

O jogo não envia estatísticas pela rede. No Android, o perfil fica no armazenamento interno do aplicativo. O APK não oferece exportação manual nem sincronização. Desinstalar o aplicativo ou limpar os dados pode apagar o progresso. Cada perfil do Windows tem seus próprios arquivos em %LOCALAPPDATA%. Os arquivos ViraFlecha5.0 a ViraFlecha5.14 contêm os dados do perfil. ViraFlecha5.initialized marca a limpeza inicial. ViraFlecha5.pending permite concluir uma gravação interrompida e é removido ao terminar.

O salvamento automático registra o tabuleiro, vidas, jogadas, poderes, tempo, zoom e posição após cada lance. Os arquivos com sufixo `.run3.*` guardam partidas, `.half2.*` guardam checkpoints, `.book3` guarda recordes e `.stats3` guarda o perfil. O sufixo `.name` guarda o nome. Para migrar entre PCs, use o menu de backup. Compartilhar só o executável não transfere seu histórico.

## Estudo da campanha

O estudo histórico usa a regra de laranjas da versão 3.1. Consulte a [análise das proporções de poderes](docs/equilibrio.md) e a [tabela dos 200 capítulos](docs/capitulos.csv). A distribuição proposta é experimental.

## Compilação e testes

Instale o Rust estável x64 no Windows com as ferramentas de compilação do Visual Studio e o Windows SDK. A primeira compilação baixa as dependências do Cargo.lock. Na raiz do repositório, execute no PowerShell

~~~powershell
.\Compilar.cmd test
~~~

O script executa os testes e gera **dist/ViraFlecha.exe**. Para compilar sem testes, use `.\Compilar.cmd`. Para executar apenas a suíte, use `cargo test --release --locked`.

O [projeto Android ARM64](android/README.md) é experimental e inclui prévias de celular e tablet, controles por toque e instruções de montagem. Após instalar o alvo com `rustup target add aarch64-linux-android`, use `cargo check --lib --locked --target aarch64-linux-android`. A verificação não gera um APK. A implementação usa Rust, uma atividade Java baseada em NativeActivity, JNI e áudio AAudio. Para gerar o APK, execute `pwsh -File android/Build-Test.ps1` com o ambiente descrito no guia Android.

| Pasta | Conteúdo |
| --- | --- |
| src | Rust, regras em engine.rs, interface egui, renderização wgpu, áudio e perfis |
| android | Interface nativa, manifesto, recursos e empacotamento ARM64 |
| assets | Campanha, efeitos e ícone incorporados ao executável |
| tests | Validação de rotas e dados de referência |
| docs | Capturas e [relatório por fase](docs/validacao.csv) |

O teste de poderes percorre uma solução por saída nas 33.500 combinações de tabuleiro e conjunto de flechas. Os testes de salvamento usam perfis temporários.

Para reproduzir os 2.000 mapas fixos, use `cargo run --release --locked --example campaign -- 2000`. O gerador testa cada saída e simula 32 ordens de retirada por fase. As [métricas](assets/Strategy.csv) são estimativas, não taxas de sucesso de pessoas. A suíte verifica a ocupação integral da campanha e percorre 83.786 rotas com os limites reais, somando 27.316.640 jogadas. Veja o [relatório](docs/validacao.csv).

## Licença e créditos

Consulte os avisos de terceiros para [Windows](THIRD_PARTY.txt) e [Android](android/THIRD_PARTY.txt).

O [código é distribuído sob a licença MIT](LICENSE). A campanha, as rotas, os sons, o ícone, o logotipo e as imagens têm [termos próprios](ASSETS.md). A licença do código não concede direitos sobre a marca ViraFlecha.

Projeto de [MaiconDAS](https://github.com/MaiconDAS), desenvolvido com assistência do Codex. Os efeitos combinam sons gerados com Sound e síntese em Rust. As flechas brancas compartilham um sopro contínuo que se prolonga em sequências rápidas. As fases são próprias e fixas. Nenhum arquivo de progresso pessoal é necessário para compilar ou testar.
