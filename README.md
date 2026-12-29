# ViraFlecha

**10.000 quebra-cabeças de lógica para Windows.** Encontre uma saída para cada seta, abra espaço para as próximas e escolha a hora certa de usar as laranjas. A campanha funciona offline, sem cronômetro, anúncios ou cadastro.

[Baixar para Windows](https://github.com/MaiconDAS/ViraFlecha/releases/latest/download/ViraFlecha.exe) · [Versões](https://github.com/MaiconDAS/ViraFlecha/releases) · [Relatar um problema](https://github.com/MaiconDAS/ViraFlecha/issues/new/choose)

![Fase 2 no tema escuro, com 195 setas e seis vidas](docs/escuro.png)

## Primeira partida

1. Baixe o arquivo **ViraFlecha.exe** em [Releases](https://github.com/MaiconDAS/ViraFlecha/releases/latest). Para jogar, basta o executável.
2. Abra o jogo em um PC com Windows de 64 bits e .NET Framework 4.8. A versão inicial não tem assinatura digital.
3. Clique em **Iniciar**. Siga a direção da ponta até a borda. Se outra peça cruzar a trajetória, libere o caminho primeiro.

| Controle | Ação |
| --- | --- |
| Clique curto | Solta a seta selecionada em qualquer ponto do traço |
| Segurar o botão esquerdo | Mostra a saída ou o primeiro obstáculo. Soltar encerra a consulta |
| Roda do mouse | Aproxima ou afasta a região sob o cursor |
| Arrastar com zoom | Move o tabuleiro |
| G ou botão Grade | Alterna as linhas de referência |

## Como vencer

Cada retirada manual bem-sucedida usa uma jogada. Esvazie o tabuleiro antes de esgotar o limite. As retiradas automáticas economizam jogadas.

- **Brancas** seguem a direção da ponta. Uma saída livre pode abrir outras rotas.
- **Vermelhas** já custaram uma vida. Elas saem automaticamente assim que todos os obstáculos à frente desaparecem. Repetir a colisão na mesma seta não custa outra vida.
- **Laranjas** removem de cinco a oito brancas pela distância entre as pontas, mesmo bloqueadas. Se restarem menos de cinco, levam todas as brancas. Passe o mouse sobre uma laranja livre para ver os alvos atuais.
- **Seis vidas por tentativa.** Ao atingir metade das retiradas, o jogo registra um checkpoint. Se as vidas acabarem, você pode voltar a esse ponto com seis vidas ou recomeçar. O checkpoint vale durante a sessão.

Ao vencer, **Próximo** abre a próxima fase e **Sair** retorna ao menu. A fase desbloqueada fica salva. Depois da fase 10.000, a campanha volta à primeira.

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

Ao fechar o jogo, o tabuleiro em andamento é descartado. Para migrar o progresso, feche o jogo e copie os dois arquivos para o perfil de destino. Compartilhar só o executável não transfere seu histórico.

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

A verificação completa executa **3.059.840 jogadas** com o bônus dinâmico. O relatório registra uma solução possível, sem afirmar que ela é a mais curta. As colunas Antes e Depois comparam pares de pontas que apontam na mesma direção e ficam a uma distância de até √5 casas, antes e depois da revisão dos mapas.

## Licença e créditos

O [código é distribuído sob a licença MIT](LICENSE). A campanha, as rotas, os sons, o ícone, o logotipo e as imagens têm [termos próprios](ASSETS.md). A licença do código não concede direitos sobre a marca ViraFlecha.

Projeto de [MaiconDAS](https://github.com/MaiconDAS), desenvolvido com assistência do Codex. Os efeitos foram gerados com Sound e editados para o jogo. As fases são próprias e fixas. Nenhum arquivo de progresso pessoal é necessário para compilar ou testar.
