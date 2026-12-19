# POWER KEY

Segure uma letra para ver os acentos, como no Mac. Funciona no Windows inteiro, sem administrador e sem mexer no layout do teclado.

## Instalar

1. Crie uma pasta fixa, por exemplo `Documentos\PowerKey`, e copie `dist\PowerKey.exe` para lá. O `.exe` não fica no repositório; veja [Compilar](#compilar) para gerá-lo.
2. Dê dois cliques no arquivo. Um ícone azul com **ã** aparece ao lado do relógio (talvez dentro da setinha `^`).
3. Clique com o botão direito no ícone e marque **Iniciar com o Windows**. Se mudar o arquivo de pasta depois, marque de novo.
4. Se você usa o PowerToys, deixe o **Quick Accent** desativado.

Para desinstalar: desmarque **Iniciar com o Windows**, clique em **Sair** e apague o `.exe` e a pasta `%APPDATA%\PowerKey`.

## Usar

| Ação | Resultado |
|---|---|
| Segurar a, e, i, o, u, c ou n | Abre as opções |
| 1 a 9 (também no numpad) | Escolhe |
| ← → e Enter, ou clique | Escolhe |
| Esc | Fecha sem mudar nada |
| Qualquer outra tecla | Fecha e é digitada |
| Shift ou Caps Lock | Opções em maiúsculas |

## Configurar

Clique com o botão direito no ícone e abra **Configurações**. Tudo fica em `%APPDATA%\PowerKey\config.json`, que você também pode editar à mão; a mudança vale na hora.

- `tamanhoPorcento`: tamanho do pop-up (40 a 150; 100 é o do Mac).
- `opacidadePorcento`: opacidade do vidro (0 a 100).
- `tempoParaSegurarMs`: tempo até abrir (150 a 1500).
- `variacoes`: opções de cada letra, na ordem do pop-up.
- `appsIgnorados`: executáveis em que o app não faz nada, como `jogo.exe`.
- `soComCursorDeTexto`: apps em que letras são atalhos. Neles, o pop-up só abre com um cursor de texto confirmado.

## Roteiro de teste

Em todos os apps:

- [ ] Digitar uma frase rápido: nada some, atrasa ou abre sozinho.
- [ ] Segurar `a` e apertar `2`: sai `ã`.
- [ ] `'` + `a` = `á`, `'` + `c` = `ç`, `~` + `a` = `ã`.
- [ ] Segurar `Shift` + `c` e apertar `1`: sai `Ç`.
- [ ] Segurar `e` e apertar `Esc`: fica só `e`.
- [ ] Abrir o pop-up e trocar de janela: ele fecha.

Por app:

- [ ] **Bloco de Notas**: o pop-up aparece logo acima da letra, nos dois monitores.
- [ ] **Chrome**: campo de uma página e barra de endereço. Segurar uma letra sem nenhum campo selecionado não abre nada.
- [ ] **WhatsApp**: caixa de mensagem. Com uma opção selecionada, `Enter` escolhe e não envia a mensagem.
- [ ] **Figma**: numa caixa de texto, o pop-up abre. No canvas, segurar uma letra não abre. Teste num arquivo sem importância.
- [ ] **Premiere, Photoshop e Illustrator**: nos painéis, segurar uma letra não abre. Na ferramenta de texto, veja se abre. Teste num projeto sem importância.
- [ ] **Canva**: numa caixa de texto, veja se abre e onde.

## Limites

- Não funciona em janelas abertas como administrador.
- Se o app não informa onde está o cursor, o pop-up abre perto do mouse. Nos apps de `soComCursorDeTexto`, ele não abre.
- Onde o texto é completado sozinho (barra de endereço do navegador), a troca pode deixar a letra original. Nesse caso, use a tecla morta.
- O vidro mostra o fundo do instante em que o pop-up abriu.

## Compilar

Precisa do SDK do .NET 10. O primeiro comando roda os testes; o segundo gera `dist\PowerKey.exe`.

```powershell
dotnet run --project tests/PowerKey.Tests
```

```powershell
dotnet publish src/PowerKey -c Release -r win-x64 -o dist
```
