# Como contribuir

Abra uma issue com o número da fase e os passos para reproduzir a falha. Para propor uma mudança, descreva o efeito esperado na partida e a maneira de testá-la.

## Verificação antes do envio

- Execute `cargo fmt --check` e `cargo test --release --locked`. O teste opcional de compatibilidade precisa de arquivos externos e fica desativado por padrão.
- No Windows, `.\Compilar.cmd test` também gera o executável.
- Para Android, siga o [guia de compilação e testes](android/README.md). Teste a rotação no meio de uma fase, o gesto Voltar e o retorno do segundo plano.
- Preserve a separação entre o perfil local e o código do projeto. Use dados fictícios nas capturas.

O [modelo de CI](docs/campanha.yml) documenta as verificações de Windows e Android. O arquivo em `docs` não dispara execuções do GitHub Actions.

Para alterações visuais, confira os dois temas, a grade e o zoom. Para áudio, teste cliques rápidos, silêncio e ajuste de volume. Para o salvamento, use um perfil de testes.

Envie apenas arquivos relevantes. Exclua executáveis, APKs, backups, chaves de assinatura, configurações pessoais e material de terceiros sem permissão. As contribuições de código seguem a licença MIT. Consulte [os termos dos recursos](ASSETS.md) antes de alterar os arquivos do jogo.
