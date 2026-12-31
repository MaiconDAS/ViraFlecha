# Equilíbrio dos poderes na campanha

> Estudo histórico da versão 3.1. Use o simulador da tag v3.1.0 para reproduzir estes dados. A versão 3.2 alterou o funcionamento das laranjas.

**Proposta para teste** — uma laranja por grupo completo de 68 flechas, até 14 laranjas. Uma unidade de cada outra cor liberada. Máximo de 19 especiais. A versão 3.1 mantém a densidade anterior para permitir comparação.

[Proposta para os 200 capítulos](capitulos.csv) · [Resultados das 2.000 fases](equilibrio.csv) · [Simulador](https://github.com/MaiconDAS/ViraFlecha/blob/v3.1.0/tests/Analyze.cs)

## Medidas

Foram simuladas 384.000 partidas. Cada fase recebeu três distribuições, cada uma com 32 percursos de calibração e outros 32 de validação. Metade dos percursos sorteia flechas livres. A outra metade evita jogar uma laranja enquanto houver alternativa. A roxa prioriza alvos que abrem mais rotas imediatamente. A simulação segue até esvaziar a grade para medir quantas jogadas seriam necessárias. Uma vitória exige terminar dentro do orçamento.

Os dados abaixo consideram as fases 10 a 2.000. Economia é a fração de flechas retiradas sem gastar jogada, ponderada pelo tamanho dos tabuleiros. Os percentuais de vitória representam essas estratégias simuladas, sem erros de colisão, e não a taxa esperada de jogadores humanos.

| Laranjas | Economia | Vitória com escolhas aleatórias | Vitória adiando laranjas | Vitória com limite antigo, ambas as estratégias |
| --- | ---: | ---: | ---: | ---: |
| 1 por 51, atual | 13,06% | 99,92% | 97,88% | 98,90% |
| 1 por 68, até 14 | 9,97% | 98,84% | 63,90% | 89,00% |
| 1 por 85, até 14 | 8,06% | 99,14% | 71,84% | 67,37% |

Entre as alternativas, 1 por 68 deu a maior diferença entre usar e adiar laranjas. A mudança depende também de ajustar os limites. Os cinco outros poderes ficam em uma unidade por fase após a estreia.

- **Laranja** responde por 93,37% das retiradas gratuitas na proposta, contando as amplificadas pela dourada.
- **Roxa** responde pelos outros 6,63%. Ela permite escolher bloqueios importantes. Cada alvo ainda exige um clique.
- **Prateada** atravessou um obstáculo em 66,55% dos percursos desde a fase 900. Ela antecipa uma saída sem eliminar o obstáculo.
- **Verde e azul** devolvem uma vida e absorvem uma colisão, respectivamente. Juntas podem compensar até duas falhas, antes da amplificação. A verde depende de haver vida faltando. A simulação não estima quantas vezes uma pessoa erraria.
- **Dourada** duplica um único efeito. Seu impacto já está atribuído ao poder usado. Não há uma segunda contagem de economia.

## Exemplos e ressalvas

Na fase 1.723, 414 flechas, o total de especiais cai de 13 para 11. A economia média cai de 60,53 para 46,41 jogadas. A meta proposta sobe de 37 para 45 retiradas gratuitas. Ao adiar laranjas, 14 das 16 rotas ainda venceram. O efeito varia por mapa.

Na fase 2.000, 1.808 flechas, o total cai de 40 para 19. A meta antiga de 221 é impossível com esse teto. A meta de 92 passou em 22 de 32 testes contra 13 de 32 na versão atual. Recomenda-se testar o chefão separadamente antes de adotar o teto, pois reduzir poderes e aliviar o limite pode facilitar a vitória.

## Reprodução

Compile tests/Analyze.cs com src/*.cs, os recursos de Compilar.cmd e a opção /main:Analyze. Execute o analisador com `--balance` na raiz para obter equilibrio.csv. Cada trio de linhas representa o tabuleiro atual e os dois candidatos. As alternativas preservam as posições das demais cores e selecionam uma fração distribuída das laranjas existentes pela ordem do mapa. A coluna meta guarda o mínimo de economias exigido. Nas alternativas usamos o 11º menor valor de economia da calibração, limitado ao menor resultado obtido ao percorrer uma solução por saída em ordem de índice. Essa verificação garante uma rota por saída, não a vitória de qualquer sequência. As colunas de somas e vitórias usam apenas a validação. A tabela de capítulos agrega cada grupo de dez fases da alternativa 68.
