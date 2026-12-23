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

Refazer as imagens do README:

```powershell
dotnet run --project ferramentas/Demo
```

## Publicar uma versão

1. Mude `Version` em `src/PowerKey/PowerKey.csproj`. O instalador usa o mesmo número.
2. Rode os testes, gere o `.exe` e o instalador.
3. Crie uma Release no GitHub com a tag `v<versão>` e anexe o instalador. Os `.exe` não entram no repositório.
