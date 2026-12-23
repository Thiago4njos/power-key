# Desenvolvimento

Precisa do SDK do .NET 10. Para o instalador, também do [Inno Setup 6](https://jrsoftware.org/isinfo.php). Para as animações, do ffmpeg. Rode tudo na raiz do projeto, no PowerShell.

Testes da lógica de segurar:

```powershell
dotnet run --project tests/PowerKey.Tests
```

Gerar `dist\PowerKey.exe` (feche o app antes, se ele estiver aberto a partir dessa pasta):

```powershell
dotnet publish src/PowerKey -c Release -r win-x64 -o dist
```

Gerar `dist\PowerKey-Instalador-<versão>.exe`:

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" instalador\PowerKey.iss
```

Refazer as imagens do README e do instalador (`instalador/imagens`):

```powershell
dotnet run --project ferramentas/Demo
```

## Publicar uma versão

1. Mude `Version` em `src/PowerKey/PowerKey.csproj`. O instalador usa o mesmo número.
2. Rode os testes, gere o `.exe` e o instalador.
3. Crie uma Release no GitHub com a tag `v<versão>` e anexe o instalador. Os `.exe` não entram no repositório.

## Microsoft Store

Precisa também do SDK do Windows (`makeappx.exe`). Os ícones e as imagens da página são refeitos com `dotnet run --project ferramentas/Demo docs/imagens loja`.

```powershell
.\loja\empacotar.ps1 -Nome "<Package/Identity/Name>" -Publisher "<Package/Identity/Publisher>" -Autor "<PublisherDisplayName>"
```

Os três valores estão no Partner Center, em Gerenciamento de produtos › Identidade do produto. O resultado é `dist\PowerKey-Loja-<versão>.msix`, sem assinatura: a Microsoft assina depois de aprovar. Cada envio precisa de uma `Version` maior.

Nessa versão, o início com o Windows usa a tarefa do pacote e o `config.json` fica na pasta do pacote (veja `StorePackage.cs`). Os textos da página estão em [loja/PAGINA.md](../loja/PAGINA.md) e a política de privacidade em [PRIVACIDADE.md](PRIVACIDADE.md).
